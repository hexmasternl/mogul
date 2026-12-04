using System;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// The season phase demand of a date (seasons.md §6), as a share of the peak before reputation: 0 in the
    /// preparation phase (1 November to the opening day, the first Saturday of December), 0.3 early season, 1.0 at
    /// Christmas and New Year, 0.5 in January, 0.9 in the February holidays, 0.6 in spring, 0.8 around Easter, 0.25 in
    /// the last two weeks of April, and 0 from 1 May until the next opening day.
    /// </summary>
    public static class SeasonDemand
    {
        public static float On(DateTime date, VisitorTuning tuning = null)
        {
            var d = date.Date;
            return On(d, OpeningDay(SeasonYearOf(d), tuning?.OpeningEarliestDecemberDay ?? 1), tuning);
        }

        /// <summary>
        /// The demand of <paramref name="date"/> for a season that opened on <paramref name="openingDay"/>
        /// (game-play-resort-opening): 0 before it and outside the season, the early-season 0.3 from it to 19 December,
        /// and the table above after that.
        /// </summary>
        public static float On(DateTime date, DateTime openingDay, VisitorTuning tuning = null)
        {
            var d = date.Date;
            var opening = openingDay.Date;
            if (d.Month >= 5 && d.Month <= 10)
            {
                return 0f;
            }

            if (d < opening)
            {
                return 0f;
            }

            if (d.Month == 11 || (d.Month == 12 && d.Day < 20))
            {
                return 0.3f; // November only after an early opening
            }

            if ((d.Month == 12 && d.Day >= 20) || (d.Month == 1 && d.Day <= 6))
            {
                return 1f;
            }

            if (d.Month == 1)
            {
                return 0.5f;
            }

            if (d.Month == 2 || (d.Month == 3 && d.Day <= 10))
            {
                return 0.9f;
            }

            var easter = EasterSunday(d.Year);
            if (d >= easter.AddDays(-9) && d <= easter.AddDays(8))
            {
                return 0.8f; // Good Friday to Easter Monday, plus the week around it
            }

            if (d.Month == 4 && d.Day >= 17)
            {
                return 0.25f; // closing: the last two weeks of April
            }

            return 0.6f;
        }

        /// <summary>The season a date belongs to, by the year its November falls in (May–October count with the season before).</summary>
        public static int SeasonYearOf(DateTime date) => date.Month >= 11 ? date.Year : date.Year - 1;

        /// <summary>The first Saturday of December of <paramref name="year"/> on or after <paramref name="earliestDay"/>.</summary>
        public static DateTime OpeningDay(int year, int earliestDay = 1)
        {
            var day = new DateTime(year, 12, Math.Max(1, Math.Min(28, earliestDay)));
            while (day.DayOfWeek != DayOfWeek.Saturday)
            {
                day = day.AddDays(1);
            }

            return day;
        }

        /// <summary>Easter Sunday (anonymous Gregorian algorithm).</summary>
        public static DateTime EasterSunday(int year)
        {
            var a = year % 19;
            var b = year / 100;
            var c = year % 100;
            var d = b / 4;
            var e = b % 4;
            var f = (b + 8) / 25;
            var g = (b - f + 1) / 3;
            var h = (19 * a + b - d - g + 15) % 30;
            var i = c / 4;
            var k = c % 4;
            var l = (32 + 2 * e + 2 * i - h - k) % 7;
            var m = (a + 11 * h + 22 * l) / 451;
            var month = (h + l - 7 * m + 114) / 31;
            var day = (h + l - 7 * m + 114) % 31 + 1;
            return new DateTime(year, month, day);
        }
    }
}
