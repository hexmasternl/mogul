using System;
using System.Globalization;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The HUD's number formats (game-player-hud design §4, spec game-hud): invariant culture, comma thousands
    /// separators, U+2212 for the minus sign, a regular space before units, rounding to nearest with midpoints away
    /// from zero, and never a "−0". Pure functions; localisation would replace this one class.
    /// </summary>
    public static class HudFormat
    {
        /// <summary>The minus sign (U+2212). Barlow draws it (checked in game-player-hud task 1.3).</summary>
        public const string Minus = "\u2212";

        /// <summary>Balances of this many Taler or more are shortened to one decimal and "M".</summary>
        public const long ShortenFromTaler = 100_000_000;

        // Width templates (game-ui-hud-stable-widths design §2): the widest expected text of each HUD figure, with 0 for
        // every digit; ReservedWidth measures them with the widest digit of the label's font.

        /// <summary>The money figure's template: an eight-digit overdraft.</summary>
        public const string TalerTemplate = Minus + "Tl 00,000,000";

        /// <summary>The temperature's template.</summary>
        public const string TemperatureTemplate = Minus + "00 °C";

        /// <summary>The wind's template.</summary>
        public const string WindTemplate = "000 km/h";

        /// <summary>Each snow depth's template.</summary>
        public const string SnowDepthTemplate = "000 cm";

        /// <summary>Each visitor count's template.</summary>
        public const string CountTemplate = "00,000";

        /// <summary>The Goals badge's template.</summary>
        public const string BadgeTemplate = "00";

        /// <summary>The lift wait badge's template.</summary>
        public const string WaitTemplate = "00 min";

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        /// <summary><c>Tl 1,000,000</c>, <c>−Tl 3,200</c>, <c>Tl 123.5 M</c>.</summary>
        public static string Taler(long balance)
        {
            var negative = balance < 0;

            // long.MinValue has no positive counterpart; work in decimal so every value is safe.
            var magnitude = Math.Abs((decimal)balance);
            string figure;
            if (magnitude >= ShortenFromTaler)
            {
                var millions = Math.Round(magnitude / 1_000_000m, 1, MidpointRounding.AwayFromZero);
                figure = millions.ToString("#,0.0", Invariant) + " M";
            }
            else
            {
                figure = magnitude.ToString("#,0", Invariant);
            }

            return (negative ? Minus : string.Empty) + "Tl " + figure;
        }

        /// <summary>Whole degrees: <c>−4 °C</c>, <c>0 °C</c>, <c>12 °C</c>.</summary>
        public static string Temperature(float celsius) => Signed(Round(celsius)) + " °C";

        /// <summary>Whole centimetres, never below zero: <c>114 cm</c>.</summary>
        public static string SnowDepth(float centimetres) => Signed(Math.Max(0L, Round(centimetres))) + " cm";

        /// <summary>Whole km/h, never below zero: <c>33 km/h</c> (game-play-weather design §7).</summary>
        public static string Wind(float kmh) => Signed(Math.Max(0L, Round(kmh))) + " km/h";

        /// <summary>A whole count with separators: <c>1,240</c>.</summary>
        public static string Count(int count) => Signed(count);

        /// <summary>
        /// A game time in game seconds since the session started (day 1, 00:00) as <c>Day 3, 14:05</c>. Until the
        /// calendar exists this stands in for the game date.
        /// </summary>
        public static string GameTime(double gameSeconds)
        {
            var total = (long)Math.Floor(Math.Max(0d, gameSeconds) / 60d); // whole minutes
            var day = total / (24 * 60) + 1;
            var minuteOfDay = total % (24 * 60);
            return string.Format(Invariant, "Day {0:#,0}, {1:00}:{2:00}", day, minuteOfDay / 60, minuteOfDay % 60);
        }

        private static readonly string[] WeekdayNames = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

        private static readonly string[] MonthNames =
            { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

        /// <summary>
        /// The game date and time for the time pill (game-hud-time-of-day design §7): <c>Sun 1 Nov · 08:00</c>, with
        /// invariant English abbreviations and a 24-hour clock.
        /// </summary>
        public static string DateTime(DayOfWeek weekday, int day, int month, int hour, int minute) =>
            string.Format(Invariant, "{0} {1} {2} · {3:00}:{4:00}", WeekdayNames[(int)weekday], day, MonthNames[month - 1], hour, minute);

        /// <summary>Nearest whole number, midpoints away from zero (−4.5 → −5).</summary>
        public static long Round(double value)
        {
            if (double.IsNaN(value))
            {
                return 0;
            }

            return (long)Math.Round(value, MidpointRounding.AwayFromZero);
        }

        private static string Signed(long value) =>
            value < 0 ? Minus + Math.Abs((decimal)value).ToString("#,0", Invariant) : value.ToString("#,0", Invariant);
    }
}
