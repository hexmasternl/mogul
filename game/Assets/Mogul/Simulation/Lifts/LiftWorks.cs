using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Lifts
{
    /// <summary>What a lift's works do when they finish (game-play-lift-upgrades design §3).</summary>
    public enum LiftWorksKind
    {
        /// <summary>Fit one upgrade.</summary>
        Upgrade = 0,

        /// <summary>Replace the lift by another type on the same line.</summary>
        Replacement = 1,

        /// <summary>Demolish the lift: empty it, then take it out of the game (game-play-demolish-move-structures design §5).</summary>
        Demolition = 2,
    }

    /// <summary>Where a lift's works are (game-play-lift-upgrades design §3).</summary>
    public enum LiftWorksPhase
    {
        /// <summary>The queue is closed and the lift runs until its last riders are off, then stops.</summary>
        Emptying = 0,

        /// <summary>The lift is stopped and the work time counts down in game time.</summary>
        Working = 1,

        /// <summary>The work is done outside opening hours: the lift opens at its next opening time.</summary>
        Reopening = 2,
    }

    /// <summary>One lift's works: an upgrade or a replacement (lift-works spec).</summary>
    public sealed class LiftWorksJob
    {
        /// <summary>Game seconds in one work day: work time counts in calendar time, day and night.</summary>
        public const long SecondsPerDay = 24 * 3600;

        public LiftWorksJob(int liftId, LiftWorksKind kind, string upgradeId, long totalSeconds)
        {
            LiftId = liftId;
            Kind = kind;
            UpgradeId = upgradeId;
            TotalSeconds = Math.Max(0L, totalSeconds);
            SecondsLeft = TotalSeconds;
        }

        public int LiftId { get; }

        public LiftWorksKind Kind { get; }

        /// <summary>The upgrade fitted when <see cref="Kind"/> is <see cref="LiftWorksKind.Upgrade"/>; else null.</summary>
        public string UpgradeId { get; }

        /// <summary>The replacement built when <see cref="Kind"/> is <see cref="LiftWorksKind.Replacement"/>; else null.</summary>
        public LiftReplacePlan Replacement { get; internal set; }

        public LiftWorksPhase Phase { get; internal set; }

        /// <summary>The whole work time (game seconds), counted from when the lift has stopped.</summary>
        public long TotalSeconds { get; }

        /// <summary>The work time still to go (game seconds).</summary>
        public long SecondsLeft { get; internal set; }

        /// <summary>The work days still to go, rounded up to whole days (lift-works "Works status"); 0 once done.</summary>
        public int DaysLeft => SecondsLeft <= 0 ? 0 : (int)((SecondsLeft + SecondsPerDay - 1) / SecondsPerDay);

        /// <summary>Whether the lift is still closed for the works (emptying or working), not waiting to open.</summary>
        public bool IsUnderWorks => Phase != LiftWorksPhase.Reopening;
    }

    /// <summary>The works of every lift, at most one per lift, by lift id (game-play-lift-upgrades design §3).</summary>
    public sealed class LiftWorks
    {
        private readonly SortedDictionary<int, LiftWorksJob> _jobs = new SortedDictionary<int, LiftWorksJob>();

        /// <summary>Raised when a job starts, changes phase or ends.</summary>
        public event Action Changed;

        /// <summary>Every job in ascending lift id.</summary>
        public IEnumerable<LiftWorksJob> All => _jobs.Values;

        public int Count => _jobs.Count;

        /// <summary>Lift <paramref name="liftId"/>'s job; null when it has none.</summary>
        public LiftWorksJob Find(int liftId) => _jobs.TryGetValue(liftId, out var job) ? job : null;

        /// <summary>Whether lift <paramref name="liftId"/> has works of any phase (it neither costs nor wears).</summary>
        public bool HasWorks(int liftId) => _jobs.ContainsKey(liftId);

        /// <summary>Whether lift <paramref name="liftId"/> is closed for works: emptying its line or being worked on.</summary>
        public bool IsUnderWorks(int liftId) => _jobs.TryGetValue(liftId, out var job) && job.IsUnderWorks;

        internal bool Add(LiftWorksJob job)
        {
            if (job == null || _jobs.ContainsKey(job.LiftId))
            {
                return false;
            }

            _jobs.Add(job.LiftId, job);
            Changed?.Invoke();
            return true;
        }

        internal bool Remove(int liftId)
        {
            if (!_jobs.Remove(liftId))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        internal void Clear()
        {
            if (_jobs.Count > 0)
            {
                _jobs.Clear();
                Changed?.Invoke();
            }
        }

        internal void RaiseChanged() => Changed?.Invoke();
    }
}
