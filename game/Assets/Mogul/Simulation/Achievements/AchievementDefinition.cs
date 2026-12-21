using System;

namespace Mogul.Simulation.Achievements
{
    /// <summary>What an achievement measures (game-play-achievements design §2). Values are compared as "measure ≥ target".</summary>
    public enum AchievementMetric
    {
        /// <summary>Built lifts, optionally of one <see cref="AchievementLiftKind"/>.</summary>
        Lifts = 0,

        /// <summary>1 when a built lift's top station stands in the map's summit band, else 0.</summary>
        TopStationInSummitBand = 1,

        /// <summary>Built slopes of every colour.</summary>
        Slopes = 2,

        /// <summary>Built black slopes.</summary>
        BlackSlopes = 3,

        /// <summary>Distinct visitors in the resort during the game day that just ended (the milestone metric).</summary>
        DailyVisitors = 4,

        /// <summary>Visitor arrivals in the current season year (from 1 November).</summary>
        SeasonVisitors = 5,

        /// <summary>The resort value's current star rating.</summary>
        ResortValueStars = 6,

        /// <summary>The current reputation (0–100, rounded down).</summary>
        Reputation = 7,

        /// <summary>The current balance in Taler.</summary>
        Balance = 8,

        /// <summary>Bank loans fully repaid in this game.</summary>
        LoansRepaid = 9,

        /// <summary>1 when every area of the map is unlocked, else 0.</summary>
        AllAreasUnlocked = 10,

        /// <summary>1 when every research project is completed, else 0.</summary>
        AllResearchCompleted = 11,

        /// <summary>Season ends reached in this game.</summary>
        SeasonsCompleted = 12,

        /// <summary>Built hotels.</summary>
        Hotels = 13,

        /// <summary>Injured visitors treated by the ski patrol in this game.</summary>
        Rescues = 14,

        /// <summary>Season-end check: at least 3 lifts operated during the ended season and none broke down.</summary>
        SeasonNoBreakdowns = 15,

        /// <summary>Season-end check: the ended season's profit is above 0.</summary>
        SeasonProfitable = 16,

        /// <summary>Season-end check: a profitable season after a season with a loss.</summary>
        SeasonComeback = 17,
    }

    /// <summary>The lift kinds a <see cref="AchievementMetric.Lifts"/> achievement can be limited to.</summary>
    public enum AchievementLiftKind
    {
        /// <summary>No limit: every lift counts.</summary>
        Any = 0,

        TowLift = 1,

        FixedGripChairlift = 2,

        DetachableChairlift = 3,

        Gondola = 4,

        CableCar = 5,
    }

    /// <summary>
    /// One catalogue row (game-play-achievements design §1): a stable id (the future platform API name), player-facing
    /// text, a badge icon, a condition (a metric and a target) and a hidden flag. A target above 1 makes it counted.
    /// </summary>
    public sealed class AchievementDefinition
    {
        public AchievementDefinition(string id, string name, string description, AchievementMetric metric, long target,
            bool hidden = false, AchievementLiftKind liftKind = AchievementLiftKind.Any, string iconId = null)
        {
            Id = string.IsNullOrEmpty(id) ? throw new ArgumentException("An achievement needs an id.", nameof(id)) : id;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Description = description ?? throw new ArgumentNullException(nameof(description));
            Metric = metric;
            Target = target;
            Hidden = hidden;
            LiftKind = liftKind;
            IconId = string.IsNullOrEmpty(iconId) ? id : iconId;
        }

        /// <summary>Stable kebab-case id; never reused or renamed once shipped.</summary>
        public string Id { get; }

        public string Name { get; }

        public string Description { get; }

        /// <summary>The name of the badge icon (an SVG under Content/UI/Icons/Achievements).</summary>
        public string IconId { get; }

        public AchievementMetric Metric { get; }

        /// <summary>The whole-number value the metric must reach (at least 1).</summary>
        public long Target { get; }

        /// <summary>Name and description are masked until unlocked.</summary>
        public bool Hidden { get; }

        /// <summary>Only for <see cref="AchievementMetric.Lifts"/>: the lift kind it is limited to.</summary>
        public AchievementLiftKind LiftKind { get; }

        /// <summary>Whether the panel shows progress ("4,120 / 10,000"): a target above 1.</summary>
        public bool IsCounted => Target > 1;

        /// <summary>Whether it is checked only at the season end, on the season that just ended.</summary>
        public bool IsSeasonEnd => IsSeasonEndMetric(Metric);

        public static bool IsSeasonEndMetric(AchievementMetric metric) =>
            metric == AchievementMetric.SeasonNoBreakdowns || metric == AchievementMetric.SeasonProfitable || metric == AchievementMetric.SeasonComeback;
    }
}
