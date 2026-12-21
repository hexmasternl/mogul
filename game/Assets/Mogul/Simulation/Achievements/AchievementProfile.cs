using System;
using System.Collections.Generic;
using System.Linq;

namespace Mogul.Simulation.Achievements
{
    /// <summary>
    /// The local player's achievements (game-play-achievements design §5): the loaded <c>achievements.json</c>, shared by
    /// the main menu and every game of the run (an <c>AppRoot</c> service, like the settings). An unlock happens once
    /// and is kept for good; best progress only rises and is capped at the target. Every change is written at once, or
    /// once at the end of a <see cref="Batch"/> (one write per evaluation). A failing write is logged and never stops
    /// the game: the change still holds for this run.
    /// </summary>
    public sealed class AchievementProfile
    {
        private readonly AchievementStore _store;
        private readonly AchievementProfileData _data;
        private readonly Dictionary<string, AchievementDefinition> _byId;
        private int _batchDepth;
        private bool _dirty;

        /// <param name="store">Where the profile is read from and written to; null: in memory only (tests).</param>
        /// <param name="catalogue">The achievements; the shipped catalogue when null.</param>
        /// <param name="platform">The store's achievement service; <see cref="LocalAchievementPlatform"/> when null.</param>
        /// <param name="log">Where problems are reported; the Unity log when null.</param>
        public AchievementProfile(AchievementStore store, IReadOnlyList<AchievementDefinition> catalogue = null, IAchievementPlatform platform = null,
            Action<string> log = null)
        {
            _store = store;
            Catalogue = catalogue ?? AchievementCatalogue.All;
            Platform = platform ?? new LocalAchievementPlatform();
            if (log != null)
            {
                Log = log;
            }

            _byId = Catalogue.GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.First());
            _data = store != null ? store.Load() : new AchievementProfileData();
            PushAllToPlatform();
        }

        /// <summary>The platform every unlock and progress change is passed to.</summary>
        public IAchievementPlatform Platform { get; }

        /// <summary>
        /// Passes the whole profile to the platform (design §8): an unlock call for every unlocked catalogue id and a
        /// progress call for every counted achievement, in catalogue order. Runs at startup, so a platform added later
        /// catches up.
        /// </summary>
        public void PushAllToPlatform()
        {
            foreach (var a in Catalogue)
            {
                if (IsUnlocked(a.Id))
                {
                    CallPlatform(p => p.Unlock(a.Id), a.Id);
                }
            }

            foreach (var a in Catalogue.Where(a => a.IsCounted))
            {
                var best = BestProgress(a.Id);
                CallPlatform(p => p.SetProgress(a.Id, Clamp(best), Clamp(a.Target)), a.Id);
            }
        }

        private static int Clamp(long value) => (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, value));

        /// <summary>A platform call that never throws into the game: a failure is logged.</summary>
        private void CallPlatform(Action<IAchievementPlatform> call, string id)
        {
            try
            {
                call(Platform);
            }
            catch (Exception e)
            {
                Log?.Invoke($"Mogul: the achievement platform failed for {id}: {e.Message}");
            }
        }

        /// <summary>The achievements in catalogue (panel) order.</summary>
        public IReadOnlyList<AchievementDefinition> Catalogue { get; }

        /// <summary>Where problems are reported (a failed write); the Unity log by default.</summary>
        public Action<string> Log { get; set; } = message => UnityEngine.Debug.LogWarning(message);

        /// <summary>Raised after an unlock or a progress rise (after the write, or at the end of a batch).</summary>
        public event Action Changed;

        /// <summary>Writes of the store so far (for tests).</summary>
        public int Writes { get; private set; }

        public bool IsUnlocked(string id) => id != null && _data.Records.TryGetValue(id, out var r) && r.UnlockedUtc.HasValue;

        /// <summary>When <paramref name="id"/> was unlocked (UTC); null while locked.</summary>
        public DateTime? UnlockedUtc(string id) => id != null && _data.Records.TryGetValue(id, out var r) ? r.UnlockedUtc : null;

        /// <summary>The best progress reached in any eligible game (0 when none).</summary>
        public long BestProgress(string id) => id != null && _data.Records.TryGetValue(id, out var r) ? r.BestProgress : 0L;

        /// <summary>Unlocked catalogue achievements (unknown ids in the file do not count).</summary>
        public int UnlockedCount => Catalogue.Count(a => IsUnlocked(a.Id));

        /// <summary>The ids in the file, the catalogue's and unknown ones (ordinal order), with a copy of their records.</summary>
        public IReadOnlyList<KeyValuePair<string, AchievementRecord>> Records =>
            _data.Records.Select(p => new KeyValuePair<string, AchievementRecord>(p.Key, p.Value.Copy())).ToList();

        /// <summary>
        /// Unlocks <paramref name="id"/> at <paramref name="utc"/> when it is not unlocked yet; returns whether it was
        /// newly unlocked. An unlock is kept for good: a second call changes nothing.
        /// </summary>
        public bool Unlock(string id, DateTime utc)
        {
            if (string.IsNullOrEmpty(id) || IsUnlocked(id))
            {
                return false;
            }

            _data.For(id).UnlockedUtc = utc.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(utc, DateTimeKind.Utc) : utc.ToUniversalTime();
            OnUnlocked(id);
            Touch();
            return true;
        }

        /// <summary>
        /// Offers <paramref name="value"/> as progress of <paramref name="id"/>: the best progress becomes the higher of
        /// the two, capped at the achievement's target. Returns whether it rose.
        /// </summary>
        public bool OfferProgress(string id, long value)
        {
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }

            if (_byId.TryGetValue(id, out var definition))
            {
                value = Math.Min(value, definition.Target);
            }

            if (value <= BestProgress(id))
            {
                return false;
            }

            _data.For(id).BestProgress = value;
            OnProgress(id, value, definition?.Target ?? value);
            Touch();
            return true;
        }

        /// <summary>Defers the writes until the returned scope is disposed: one write for the whole evaluation.</summary>
        public IDisposable Batch()
        {
            _batchDepth++;
            return new BatchScope(this);
        }

        private void EndBatch()
        {
            _batchDepth = Math.Max(0, _batchDepth - 1);
            if (_batchDepth == 0 && _dirty)
            {
                Flush();
            }
        }

        private void Touch()
        {
            _dirty = true;
            if (_batchDepth == 0)
            {
                Flush();
            }
        }

        private void Flush()
        {
            _dirty = false;
            if (_store != null)
            {
                try
                {
                    _store.Save(_data);
                    Writes++;
                }
                catch (Exception e)
                {
                    // A write must never stop the game; the unlock still holds for this run.
                    Log?.Invoke($"Mogul: could not save achievements to {_store.FilePath}: {e.Message}");
                }
            }

            Changed?.Invoke();
        }

        private void OnUnlocked(string id) => CallPlatform(p => p.Unlock(id), id);

        private void OnProgress(string id, long value, long target) => CallPlatform(p => p.SetProgress(id, Clamp(value), Clamp(target)), id);

        private sealed class BatchScope : IDisposable
        {
            private AchievementProfile _profile;

            public BatchScope(AchievementProfile profile) => _profile = profile;

            public void Dispose()
            {
                _profile?.EndBatch();
                _profile = null;
            }
        }
    }
}
