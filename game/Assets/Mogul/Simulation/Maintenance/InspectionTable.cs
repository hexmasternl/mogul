using System;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>
    /// The tunable inspection numbers (game-play-lift-inspections design §4, §7), next to <see cref="LiftWearTable"/>:
    /// the base pass chance per condition band, the deductions for age, missing service and breakdowns, and the fee per
    /// lift kind. All game time is calendar time.
    /// </summary>
    public static class InspectionTable
    {
        /// <summary>Points off per full year since the lift was built.</summary>
        public const int AgePointsPerYear = 2;

        /// <summary>The most the age can take off.</summary>
        public const int AgePointsMax = 20;

        /// <summary>No service or repair finished in this many game days costs <see cref="NoServicePoints"/>.</summary>
        public const int NoServiceDays = 60;

        public const int NoServicePoints = 10;

        /// <summary>Points off per breakdown in the last <see cref="BreakdownWindowDays"/>.</summary>
        public const int BreakdownPointsEach = 3;

        public const int BreakdownPointsMax = 15;

        public const int BreakdownWindowDays = 90;

        /// <summary>A breakdown with riders on the line this long is a major incident (game hours).</summary>
        public const int IncidentHours = 4;

        /// <summary>A re-inspection is booked for the first 07:00 at least this many game seconds after the trigger.</summary>
        public const long BookingDelaySeconds = 3600;

        /// <summary>The hour of day (local) inspections run.</summary>
        public const int InspectionHour = 7;

        /// <summary>The first and last day of October the yearly inspections are spread over (1 + id mod 20).</summary>
        public const int YearlyDays = 20;

        /// <summary>The reputation points a major incident takes (resort-reputation spec).</summary>
        public const double IncidentReputationPenalty = 3.0;

        /// <summary>The base pass chance in percent of a condition band; 0 for Critical (the lift fails without a roll).</summary>
        public static int BaseChance(ConditionBand band) => band switch
        {
            ConditionBand.Good => 98,
            ConditionBand.Worn => 85,
            ConditionBand.Poor => 55,
            _ => 0,
        };

        /// <summary>The inspection fee in Taler by lift kind, from the balance file (<c>inspections</c>); the acceptance inspection is free.</summary>
        public static long Fee(LiftKind kind) =>
            Enum.IsDefined(typeof(LiftKind), kind)
            && Mogul.Simulation.Economy.BalanceCatalogue.Shipped.InspectionFeeTaler.TryGetValue(Mogul.Simulation.Economy.BalanceFile.KeyOf(kind.ToString()), out var fee)
                ? fee
                : throw new ArgumentOutOfRangeException(nameof(kind), kind, "No inspection fee in the balance file.");

        /// <summary>The player-facing name of a certificate state.</summary>
        public static string NameOf(CertificateState state) => state.ToString();

        /// <summary>The player-facing name of an inspection kind.</summary>
        public static string NameOf(InspectionKind kind) => kind == InspectionKind.Reinspection ? "Re-inspection" : kind.ToString();

        /// <summary>The player-facing name of a required work item.</summary>
        public static string NameOf(RequiredWork work) => work == RequiredWork.FullService ? "Full service" : work.ToString();
    }
}
