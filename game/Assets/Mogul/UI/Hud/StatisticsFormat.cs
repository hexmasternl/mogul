using System;
using System.Globalization;
using Mogul.Simulation.Statistics;

namespace Mogul.UI.Hud
{
    /// <summary>Texts of the Statistics panel (game-play-statistics-panel): chart captions, table cells, complaints.</summary>
    public static class StatisticsFormat
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        /// <summary>"No data", for an uptime or wait without any figure.</summary>
        public const string NoData = "—";

        public static string Count(long n) => n.ToString("N0", Invariant);

        /// <summary>A day as "Tue 14 Jan".</summary>
        public static string Day(DateTime date) => date.ToString("ddd d MMM", Invariant);

        /// <summary>A point's date: the day, or "Week of Mon 6 Jan" for a week of several days.</summary>
        public static string Point(PeriodFigures p) => p.DayCount > 1 ? "Week of " + Day(p.Date) : Day(p.Date);

        /// <summary>"Tue 14 Jan · 312 arrivals (198 stay, 114 day)".</summary>
        public static string ArrivalsCaption(DateTime date, int stay, int day) =>
            Day(date) + " · " + Count(stay + day) + " arrivals (" + Count(stay) + " stay, " + Count(day) + " day)";

        /// <summary>Minutes with one decimal ("2.5 min"), or <see cref="NoData"/>.</summary>
        public static string Minutes(double? minutes) => minutes.HasValue ? minutes.Value.ToString("0.0", Invariant) + " min" : NoData;

        /// <summary>A share 0–1 as a whole percentage ("75 %"), or <see cref="NoData"/>.</summary>
        public static string Percent(double? share) => share.HasValue ? Math.Round(share.Value * 100.0).ToString("0", Invariant) + " %" : NoData;

        /// <summary>What a complaint kind says, with the place: "Waited over 15 min at Dorfbahn".</summary>
        public static string Complaint(ComplaintKind kind, string place, double longWaitMinutes = ResortStatistics.DefaultLongWaitMinutes) => kind switch
        {
            ComplaintKind.LongWait => "Waited over " + longWaitMinutes.ToString("0", Invariant) + " min at " + place,
            ComplaintKind.LiftStopped => "Stuck when " + place + " stopped",
            _ => kind + " at " + place,
        };
    }
}
