using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Views;

namespace Mogul.Simulation.Achievements
{
    /// <summary>
    /// The achievements of a running game (game-play-achievements design §4): evaluated every night after the
    /// milestones, straight after a lift, slope or building is built, and with the season-end checks at each season end.
    /// It walks the catalogue in its fixed order, offers counted values to the player profile as progress and unlocks
    /// what the profile does not have yet. Nothing is evaluated while a save is restored, without a profile, or in a
    /// game that is not eligible.
    /// </summary>
    public sealed class AchievementSystem : INotificationFeed
    {
        [Mogul.Simulation.Saving.NotSaved("The catalogue is a rule of the game.")]
        private readonly IReadOnlyList<AchievementDefinition> _catalogue;

        [Mogul.Simulation.Saving.NotSaved("Reads the session; rebuilt with it.")]
        private readonly AchievementContext _context;

        [Mogul.Simulation.Saving.NotSaved("The real clock for unlock dates; unlocks are stored in the player profile, not the save.")]
        private readonly Func<DateTime> _utcNow;

        [Mogul.Simulation.Saving.NotSaved("The session's clock.")]
        private readonly Func<long> _gameNow;

        /// <param name="utcNow">The real-world clock for unlock dates; <see cref="DateTime.UtcNow"/> when null.</param>
        /// <param name="gameNow">The game time notifications are raised at; 0 when null.</param>
        public AchievementSystem(IReadOnlyList<AchievementDefinition> catalogue, AchievementContext context, Func<DateTime> utcNow = null,
            Func<long> gameNow = null)
        {
            _catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
            _gameNow = gameNow ?? (() => 0L);
        }

        /// <summary>The achievements in evaluation order.</summary>
        public IReadOnlyList<AchievementDefinition> Catalogue => _catalogue;

        /// <summary>The player profile unlocks go to; null until the scene attaches one (then nothing is evaluated).</summary>
        [Mogul.Simulation.Saving.NotSaved("The player profile is an app-wide service, attached by the scene.")]
        public AchievementProfile Profile { get; private set; }

        /// <summary>
        /// Whether achievements can unlock in this game (design §6): true by default, false for a sandbox game and after the
        /// first debug cheat. Once false it never becomes true again for this game; an ineligible game unlocks nothing and
        /// raises no progress. Saved (format 48).
        /// </summary>
        public bool Enabled { get; private set; } = true;

        /// <summary>Makes this game ineligible for good (sandbox mode at the start, or a debug cheat).</summary>
        public void Disable() => Enabled = false;

        /// <summary>Puts back the saved eligibility (a restore only; an older save is eligible).</summary>
        public void RestoreEnabled(bool enabled) => Enabled = enabled;

        /// <summary>While true, <see cref="Evaluate"/> does nothing (a save being restored rebuilds its lifts through the build path).</summary>
        [Mogul.Simulation.Saving.NotSaved("Only set while a save is restored.")]
        public bool Suspended { get; set; }

        /// <summary>Evaluations that ran (for tests: none while restoring, one after).</summary>
        [Mogul.Simulation.Saving.NotSaved("A test counter.")]
        public int Evaluations { get; private set; }

        /// <summary>Raised with the achievements one evaluation unlocked, in catalogue order (never empty).</summary>
        public event Action<IReadOnlyList<AchievementDefinition>> Unlocked;

        /// <summary>
        /// Attaches the player profile and evaluates once, so a game restored before the scene attached it (or a new
        /// game) unlocks what it already meets. Attaching the same profile again changes nothing.
        /// </summary>
        public void Attach(AchievementProfile profile)
        {
            if (profile == Profile)
            {
                return;
            }

            Profile = profile;
            Evaluate();
        }

        /// <summary>
        /// Evaluates every achievement once in catalogue order; the season-end checks only with
        /// <paramref name="endedSeason"/> (the facts of the season that just ended). Counted values are offered as
        /// progress; met conditions the profile does not have yet are unlocked now, with one profile write. Returns the
        /// newly unlocked achievements in catalogue order.
        /// </summary>
        public IReadOnlyList<AchievementDefinition> Evaluate(SeasonEndFacts? endedSeason = null)
        {
            var profile = Profile;
            if (Suspended || profile == null || !Enabled)
            {
                return Array.Empty<AchievementDefinition>();
            }

            Evaluations++;
            var unlocked = new List<AchievementDefinition>();
            var now = _utcNow();
            using (profile.Batch())
            {
                foreach (var a in _catalogue)
                {
                    if (a.IsSeasonEnd && !endedSeason.HasValue)
                    {
                        continue;
                    }

                    var measure = AchievementMetrics.Measure(a, _context, endedSeason);
                    if (a.IsCounted)
                    {
                        profile.OfferProgress(a.Id, measure);
                    }

                    if (measure >= a.Target && profile.Unlock(a.Id, now))
                    {
                        unlocked.Add(a);
                    }
                }
            }

            if (unlocked.Count > 0)
            {
                Notify(unlocked);
                Unlocked?.Invoke(unlocked);
            }

            return unlocked;
        }
   
        /// <summary>The first id of achievement notifications (maintenance 1 million, others 2–5 million).</summary>
        public const long FirstNotificationId = 6_000_000;

        /// <summary>More unlocks than this in one evaluation raise one combined notification.</summary>
        public const int MaxSingleNotifications = 3;

        [Mogul.Simulation.Saving.NotSaved("Notification ids only need to be unique within the run's notification history, which is not saved.")]
        private long _nextNotificationId = FirstNotificationId;

        /// <summary>"Achievement unlocked: …" and "&lt;N&gt; achievements unlocked" (achievements "Unlock notification").</summary>
        /// <remarks>Notifications raised while nobody listens wait and go to the first listener.</remarks>
        public event Action<Notification> Raised
        {
            add
            {
                _raised += value;
                if (_raised != null && _waiting.Count > 0)
                {
                    var waiting = _waiting.ToArray();
                    _waiting.Clear();
                    foreach (var n in waiting)
                    {
                        _raised.Invoke(n);
                    }
                }
            }
            remove => _raised -= value;
        }

        private Action<Notification> _raised;

        [Mogul.Simulation.Saving.NotSaved("Notifications raised before the HUD listens; delivered when it connects.")]
        private readonly List<Notification> _waiting = new List<Notification>();

        public static string UnlockedTitle(AchievementDefinition a) => "Achievement unlocked: " + a.Name;

        public static string ManyUnlockedTitle(int count) => count + " achievements unlocked";

        /// <summary>One Info notification per unlock (title and description, no action), or one listing the names for more than 3.</summary>
        private void Notify(IReadOnlyList<AchievementDefinition> unlocked)
        {
            var now = _gameNow();
            if (unlocked.Count <= MaxSingleNotifications)
            {
                foreach (var a in unlocked)
                {
                    Raise(new Notification(_nextNotificationId++, NotificationSeverity.Info, UnlockedTitle(a), a.Description, now));
                }

                return;
            }

            var names = string.Join("\n", unlocked.Select(a => "• " + a.Name));
            Raise(new Notification(_nextNotificationId++, NotificationSeverity.Info, ManyUnlockedTitle(unlocked.Count), names, now));
        }

        private void Raise(Notification notification)
        {
            if (_raised != null)
            {
                _raised.Invoke(notification);
            }
            else
            {
                _waiting.Add(notification);
            }
        }
    }
}