using System;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>The four lift kinds maintenance tells apart (game-play-lift-maintenance design §1); picks the wear table row.</summary>
    public enum LiftKind
    {
        ButtonLift,
        TBar,
        FixedGripChair,
        Detachable,

        /// <summary>Gondolas (game-play-gondola-lift).</summary>
        Gondola,

        /// <summary>Cable cars (game-play-cable-car).</summary>
        CableCar,
    }

    /// <summary>A lift's condition band (lift-condition spec "Condition bands").</summary>
    public enum ConditionBand
    {
        Good,
        Worn,
        Poor,
        Critical,
    }

    /// <summary>What a lift is doing as far as maintenance is concerned (design §1).</summary>
    public enum LiftStatus
    {
        Running,
        BrokenDown,
        ClosedForSafety,
    }

    /// <summary>
    /// The tunable maintenance numbers (design §2): wear per running game hour, service and repair minutes per lift
    /// kind, and the breakdown chance per running game hour per band. All game time is calendar time.
    /// </summary>
    public static class LiftWearTable
    {
        /// <summary>Lower edge of Good (inclusive), %.</summary>
        public const double GoodFrom = 80.0;

        /// <summary>Lower edge of Worn (inclusive), %.</summary>
        public const double WornFrom = 50.0;

        /// <summary>Lower edge of Poor (inclusive), %; below it a lift is Critical and closes.</summary>
        public const double PoorFrom = 25.0;

        /// <summary>A lift below this % is worth a visit by a mechanic who is out anyway (design §3 chaining).</summary>
        public const double ChainBelow = 90.0;

        /// <summary>Extra minutes a repair takes over a service.</summary>
        public const int RepairExtraMinutes = 30;

        /// <summary>Condition lost per running game hour, %.</summary>
        public static double WearPerHour(LiftKind kind) => kind switch
        {
            LiftKind.ButtonLift => 0.4,
            LiftKind.TBar => 0.5,
            LiftKind.FixedGripChair => 0.8,
            LiftKind.Detachable => 1.2,
            LiftKind.Gondola => 1.4,
            LiftKind.CableCar => 1.0,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        /// <summary>Game minutes a service takes at the top station.</summary>
        public static int ServiceMinutes(LiftKind kind) => kind switch
        {
            LiftKind.ButtonLift => 30,
            LiftKind.TBar => 45,
            LiftKind.FixedGripChair => 90,
            LiftKind.Detachable => 150,
            LiftKind.Gondola => 180,
            LiftKind.CableCar => 180,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
        };

        /// <summary>Game minutes a repair takes: the service plus <see cref="RepairExtraMinutes"/>.</summary>
        public static int RepairMinutes(LiftKind kind) => ServiceMinutes(kind) + RepairExtraMinutes;

        /// <summary>Chance of a breakdown per running game hour; 0 for Critical (the lift is closed).</summary>
        public static double BreakdownChancePerHour(ConditionBand band) => band switch
        {
            ConditionBand.Good => 0.005,
            ConditionBand.Worn => 0.03,
            ConditionBand.Poor => 0.10,
            _ => 0.0,
        };

        /// <summary>The band of a condition: Good 80–100, Worn 50–&lt;80, Poor 25–&lt;50, Critical &lt;25.</summary>
        public static ConditionBand BandOf(double percent) =>
            percent >= GoodFrom ? ConditionBand.Good
            : percent >= WornFrom ? ConditionBand.Worn
            : percent >= PoorFrom ? ConditionBand.Poor
            : ConditionBand.Critical;

        /// <summary>The player-facing name of a band.</summary>
        public static string NameOf(ConditionBand band) => band.ToString();

        /// <summary>The player-facing name of a status.</summary>
        public static string NameOf(LiftStatus status) => status switch
        {
            LiftStatus.Running => "Running",
            LiftStatus.BrokenDown => "Broken down",
            LiftStatus.ClosedForSafety => "Closed for safety",
            _ => status.ToString(),
        };
    }
}
