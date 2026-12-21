using System;

namespace Mogul.Simulation.Milestones
{
    /// <summary>What a milestone measures (resort-milestones "Milestone definitions"; game-play-milestones design §2).</summary>
    public enum MilestoneMetric
    {
        /// <summary>Distinct visitors in the resort during the game day that just ended.</summary>
        DailyVisitors = 0,

        /// <summary>Built lifts of every kind.</summary>
        Lifts = 1,

        /// <summary>Built slopes.</summary>
        Slopes = 2,

        /// <summary>The highest top-station altitude (m, rounded down) of a built lift, optionally of one <see cref="MilestoneLiftKind"/>.</summary>
        HighestTopStation = 3,

        /// <summary>The resort value's current star rating.</summary>
        ResortValueStars = 4,

        /// <summary>The ledger balance (Taler; negative in debt). A scenario goal metric (game-scenarios "Goal metrics").</summary>
        Balance = 5,

        /// <summary>The reputation (0 to 100, rounded down). A scenario goal metric (game-scenarios "Goal metrics").</summary>
        Reputation = 6,
    }

    /// <summary>The lift kinds a <see cref="MilestoneMetric.HighestTopStation"/> milestone can be limited to.</summary>
    public enum MilestoneLiftKind
    {
        /// <summary>No limit: every lift counts.</summary>
        Any = 0,

        TowLift = 1,

        /// <summary>Fixed-grip and detachable chairlifts.</summary>
        Chairlift = 2,

        /// <summary>Gondolas and cable cars (counted only by <see cref="Any"/> in the starting set).</summary>
        Other = 3,
    }

    /// <summary>What claiming a milestone gives (design §4): Taler booked as income, or reputation points capped at 100.</summary>
    public abstract class MilestoneReward
    {
        /// <summary>The reward as text, e.g. "Tl 25,000" or "Reputation +3".</summary>
        public abstract string Text { get; }
    }

    /// <summary>A Taler grant, booked through <c>Ledger.Receive</c> as other income.</summary>
    public sealed class TalerGrant : MilestoneReward
    {
        public TalerGrant(long taler) => Taler = taler > 0 ? taler : throw new ArgumentOutOfRangeException(nameof(taler));

        public long Taler { get; }

        public override string Text => "Tl " + Taler.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Reputation points added at once (capped at 100); later nights move the reputation as usual.</summary>
    public sealed class ReputationBoost : MilestoneReward
    {
        public ReputationBoost(int points) => Points = points > 0 ? points : throw new ArgumentOutOfRangeException(nameof(points));

        public int Points { get; }

        public override string Text => "Reputation +" + Points;
    }

    /// <summary>One catalogue row (design §1).</summary>
    public sealed class MilestoneDefinition
    {
        public MilestoneDefinition(string id, string title, MilestoneMetric metric, long target, MilestoneReward reward,
            string prerequisiteId = null, MilestoneLiftKind liftKind = MilestoneLiftKind.Any)
        {
            Id = string.IsNullOrEmpty(id) ? throw new ArgumentException("A milestone needs an id.", nameof(id)) : id;
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Metric = metric;
            Target = target > 0 ? target : throw new ArgumentOutOfRangeException(nameof(target));
            Reward = reward ?? throw new ArgumentNullException(nameof(reward));
            PrerequisiteId = string.IsNullOrEmpty(prerequisiteId) ? null : prerequisiteId;
            LiftKind = liftKind;
        }

        public string Id { get; }

        public string Title { get; }

        public MilestoneMetric Metric { get; }

        /// <summary>The value the metric must reach (whole number).</summary>
        public long Target { get; }

        public MilestoneReward Reward { get; }

        /// <summary>The milestone that must be completed first; null when none.</summary>
        public string PrerequisiteId { get; }

        /// <summary>Only for <see cref="MilestoneMetric.HighestTopStation"/>: the lift kind it is limited to.</summary>
        public MilestoneLiftKind LiftKind { get; }
    }
}
