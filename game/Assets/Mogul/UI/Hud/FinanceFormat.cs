using System;
using System.Globalization;
using Mogul.Simulation.Economy.Finance;

namespace Mogul.UI.Hud
{
    /// <summary>Texts of the Finance panel (game-play-finance-panel design §5): pure functions, invariant culture.</summary>
    public static class FinanceFormat
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public static readonly string[] MonthNames = { "Nov", "Dec", "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct" };

        public static readonly string[] MonthInitials = { "N", "D", "J", "F", "M", "A", "M", "J", "J", "A", "S", "O" };

        /// <summary>Axis labels: <c>Tl 1.2 M</c>, <c>Tl 842 k</c>, <c>−Tl 30 k</c>, <c>Tl 0</c>.</summary>
        public static string ShortTaler(long taler)
        {
            var abs = Math.Abs((decimal)taler);
            string figure;
            if (abs >= 1_000_000m)
            {
                figure = Math.Round(abs / 1_000_000m, 1, MidpointRounding.AwayFromZero).ToString("0.#", Invariant) + " M";
            }
            else if (abs >= 1_000m)
            {
                figure = Math.Round(abs / 1_000m, 1, MidpointRounding.AwayFromZero).ToString("0.#", Invariant) + " k";
            }
            else
            {
                figure = abs.ToString("0", Invariant);
            }

            return (taler < 0 ? HudFormat.Minus : string.Empty) + "Tl " + figure;
        }

        /// <summary>The result with its sign and the word, so it never depends on colour: <c>Profit +Tl 8,140</c>, <c>Loss −Tl 3,200</c>.</summary>
        public static string Result(long result)
        {
            if (result > 0)
            {
                return "Profit +" + HudFormat.Taler(result);
            }

            return result < 0 ? "Loss " + HudFormat.Taler(result) : "Even " + HudFormat.Taler(0);
        }

        /// <summary>Balance chart caption: <c>12 Jan · Tl 842,300</c>.</summary>
        public static string BalanceCaption(DateTime date, long balance) =>
            date.ToString("d MMM", Invariant) + " · " + HudFormat.Taler(balance);

        /// <summary>Result chart caption: <c>Nov · Loss −Tl 31,200</c>.</summary>
        public static string MonthCaption(int monthIndex, long result) => MonthNames[monthIndex] + " · " + Result(result);

        /// <summary>The display name of a period tab.</summary>
        public static string PeriodName(FinancePeriod period) => period switch
        {
            FinancePeriod.Today => "Today",
            FinancePeriod.ThisMonth => "This month",
            _ => "Season",
        };
    }
}
