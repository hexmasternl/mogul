namespace Mogul.Simulation.Grooming
{
    /// <summary>
    /// The reason and fix texts of a skipped slope (grooming-run-report, game-ui-grooming-run-report design D5), shared by
    /// the first-failure notification and the garage panel's Last grooming run section so both always say the same.
    /// </summary>
    public static class GroomingRunTexts
    {
        public const string NoGarageReason = "No maintenance garage";
        public const string NeedsWinchReason = "Needs a winch groomer";
        public const string NoDriverReason = "No mechanic to drive";
        public const string NoTimeLeftReason = "No groomer had time left";

        public const string NoGarageFix = "Build a maintenance garage.";
        public const string NeedsWinchFix = "Research the winch groomer, then make a groomer a winch groomer at a maintenance garage.";
        public const string NeedsWinchInventedFix = "Make a groomer a winch groomer at a maintenance garage.";
        public const string NoDriverFix = "Hire more mechanics in the Staff panel.";
        public const string NoTimeLeftFix = "Build another maintenance garage for more groomers.";

        /// <summary>Why a slope was skipped, e.g. "No mechanic to drive"; null for a result that is not a skip.</summary>
        public static string Reason(GroomingNightResult result) => result switch
        {
            GroomingNightResult.NoGarage => NoGarageReason,
            GroomingNightResult.NeedsWinch => NeedsWinchReason,
            GroomingNightResult.NoDriver => NoDriverReason,
            GroomingNightResult.NoTimeLeft => NoTimeLeftReason,
            _ => null,
        };

        /// <summary>The suggested fix for a skip reason; the winch advice drops the research once it is invented.</summary>
        public static string Fix(GroomingNightResult result, bool winchInvented) => result switch
        {
            GroomingNightResult.NoGarage => NoGarageFix,
            GroomingNightResult.NeedsWinch => winchInvented ? NeedsWinchInventedFix : NeedsWinchFix,
            GroomingNightResult.NoDriver => NoDriverFix,
            GroomingNightResult.NoTimeLeft => NoTimeLeftFix,
            _ => null,
        };
    }
}
