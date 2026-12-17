using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Detachable;

namespace Mogul.Editor.Balance
{
    /// <summary>One profit target of the starter resort: its name, the required value, the measured figure and whether it is met.</summary>
    public sealed class StarterResortTargetResult
    {
        public StarterResortTargetResult(string name, string required, string measured, bool met)
        {
            Name = name;
            Required = required;
            Measured = measured;
            Met = met;
        }

        public string Name { get; }

        public string Required { get; }

        public string Measured { get; }

        public bool Met { get; }

        public override string ToString() => $"{Name}: required {Required}, measured {Measured}, {(Met ? "met" : "not met")}";
    }

    /// <summary>
    /// The starter resort's profit targets in one place (starter-resort-economy "Targets in one place", design D5): the
    /// season test and the report both read them, so tightening a target after a playtest is a one-line change.
    /// </summary>
    public static class StarterResortTargets
    {
        /// <summary>Season income at least this many times the season's running costs and wages (construction excluded).</summary>
        public const double MinIncomeToCostRatio = 1.5;

        /// <summary>At least this share of the high-season days ends with a positive result.</summary>
        public const double MinPositiveDayShare = 0.75;

        /// <summary>The high-season window, first day.</summary>
        public static readonly DateTime HighSeasonFrom = new DateTime(2026, 12, 15);

        /// <summary>The high-season window, last day.</summary>
        public static readonly DateTime HighSeasonTo = new DateTime(2027, 3, 15);

        /// <summary>The length of the Detachable Quad whose price caps the season result (m; game-economy-lift-build-prices D3).</summary>
        public const float CapDetachableQuadLengthM = 1_500f;

        public const string IncomeRatioName = "Season income ÷ (running costs + wages)";
        public const string PositiveDaysName = "Positive days 15 Dec – 15 Mar";
        public const string NotACashMachineName = "Season result below a 1,500 m Detachable Quad";

        /// <summary>The price of a 1,500 m Detachable Quad from <paramref name="balance"/>, as players pay it.</summary>
        public static long DetachableQuadPriceTaler(BalanceParameters balance) =>
            new CostCalculator(balance.Prices).QuoteLine(DetachableLiftCatalogue.QuadId, CapDetachableQuadLengthM, 0).TotalTaler;

        /// <summary>The season income divided by the season's operating costs (every expense but construction).</summary>
        public static double IncomeToCostRatio(IReadOnlyList<StarterResortDay> days)
        {
            var costs = days.Sum(d => d.OperatingCosts);
            return costs > 0 ? days.Sum(d => (double)d.Income) / costs : double.PositiveInfinity;
        }

        /// <summary>The share of the high-season days in <paramref name="days"/> with a positive result; 0 when none is in the window.</summary>
        public static double PositiveDayShare(IReadOnlyList<StarterResortDay> days)
        {
            var window = days.Where(d => d.Date >= HighSeasonFrom && d.Date <= HighSeasonTo).ToList();
            return window.Count > 0 ? window.Count(d => d.Result > 0) / (double)window.Count : 0.0;
        }

        /// <summary>The season result, construction excluded.</summary>
        public static long SeasonResult(IReadOnlyList<StarterResortDay> days) => days.Sum(d => d.Result);

        /// <summary>Every target against <paramref name="days"/>, in the report's order.</summary>
        public static IReadOnlyList<StarterResortTargetResult> Evaluate(IReadOnlyList<StarterResortDay> days, BalanceParameters balance)
        {
            var ratio = IncomeToCostRatio(days);
            var share = PositiveDayShare(days);
            var result = SeasonResult(days);
            var cap = DetachableQuadPriceTaler(balance);
            var c = CultureInfo.InvariantCulture;
            return new[]
            {
                new StarterResortTargetResult(IncomeRatioName, "≥ " + MinIncomeToCostRatio.ToString("0.00", c), ratio.ToString("0.00", c), ratio >= MinIncomeToCostRatio),
                new StarterResortTargetResult(PositiveDaysName, "≥ " + MinPositiveDayShare.ToString("0%", c), share.ToString("0.0%", c), share >= MinPositiveDayShare),
                new StarterResortTargetResult(NotACashMachineName, "< Tl " + cap.ToString("N0", c), "Tl " + result.ToString("N0", c), result < cap),
            };
        }
    }
}
