using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Statistics;

namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// The statistics history (format 38, game-play-statistics-panel design §7): today's entry so far, the day entries of
    /// the current season year and the weeks and per-structure totals of the kept earlier season years. Complaint kinds
    /// are saved by name through <see cref="ComplaintKinds"/>; per-structure figures as packed int arrays so a large
    /// resort stays well under 1 MB. Null in older saves: empty history, today starting at the load moment.
    /// </summary>
    public sealed class StatisticsSnapshot
    {
        /// <summary>The complaint kind names the entries' complaint indices refer to.</summary>
        public List<string> ComplaintKinds = new List<string>();

        public StatEntrySnapshot Today = new StatEntrySnapshot();
        public List<StatEntrySnapshot> Days = new List<StatEntrySnapshot>();
        public List<StatSeasonSnapshot> Seasons = new List<StatSeasonSnapshot>();
    }

    /// <summary>One day, week or season total.</summary>
    public sealed class StatEntrySnapshot
    {
        /// <summary>The first day, yyyy-MM-dd.</summary>
        public string Date = "";

        /// <summary>Day count, stay and day arrivals, arrivals per skill (5), peak in resort, rated visitors, rides, runs.</summary>
        public int[] Counts = new int[0];

        public double Reputation;
        public double ResortValue;
        public double DayRatingSum;

        /// <summary>Per lift, 7 values: id, rides, boardings, wait seconds, peak wait seconds, operating and carrying minutes.</summary>
        public int[] Lifts = new int[0];

        /// <summary>Per slope, 2 values: id, runs.</summary>
        public int[] Slopes = new int[0];

        /// <summary>Per complaint, 4 values: index into <see cref="StatisticsSnapshot.ComplaintKinds"/>, place kind, place id, count.</summary>
        public int[] Complaints = new int[0];
    }

    /// <summary>An earlier season year: its weeks and its totals.</summary>
    public sealed class StatSeasonSnapshot
    {
        public int StartYear;
        public List<StatEntrySnapshot> Weeks = new List<StatEntrySnapshot>();
        public StatEntrySnapshot Totals = new StatEntrySnapshot();
    }

    /// <summary>Converts <see cref="ResortStatistics"/> to and from its snapshot.</summary>
    public static class StatisticsSaving
    {
        private const int CountFields = 3 + PeriodFigures.SkillCount + 4;
        private const int LiftFields = 7;

        public static StatisticsSnapshot Capture(ResortStatistics stats)
        {
            var s = new StatisticsSnapshot();
            foreach (ComplaintKind kind in Enum.GetValues(typeof(ComplaintKind)))
            {
                s.ComplaintKinds.Add(kind.ToString());
            }

            s.Today = CaptureEntry(stats.Today);
            foreach (var d in stats.Days)
            {
                s.Days.Add(CaptureEntry(d));
            }

            foreach (var season in stats.Seasons)
            {
                var ss = new StatSeasonSnapshot { StartYear = season.StartYear, Totals = CaptureEntry(season.Totals) };
                foreach (var w in season.Weeks)
                {
                    ss.Weeks.Add(CaptureEntry(w));
                }

                s.Seasons.Add(ss);
            }

            return s;
        }

        /// <summary>Puts the saved history back; a null snapshot (an older save) gives empty history with today at <paramref name="loadDate"/>.</summary>
        public static void Restore(ResortStatistics stats, StatisticsSnapshot snapshot, DateTime loadDate)
        {
            if (snapshot == null)
            {
                stats.Restore(new DayEntry { Date = loadDate.Date }, null, null);
                return;
            }

            var kinds = new List<ComplaintKind?>();
            foreach (var name in snapshot.ComplaintKinds ?? new List<string>())
            {
                kinds.Add(Enum.TryParse<ComplaintKind>(name, out var k) ? k : (ComplaintKind?)null);
            }

            var today = snapshot.Today != null ? RestoreEntry<DayEntry>(snapshot.Today, kinds) : new DayEntry { Date = loadDate.Date };
            var days = new List<DayEntry>();
            foreach (var d in snapshot.Days ?? new List<StatEntrySnapshot>())
            {
                days.Add(RestoreEntry<DayEntry>(d, kinds));
            }

            var seasons = new List<SeasonYear>();
            foreach (var ss in snapshot.Seasons ?? new List<StatSeasonSnapshot>())
            {
                var season = new SeasonYear { StartYear = ss.StartYear };
                if (ss.Totals != null)
                {
                    season.Totals = RestoreEntry<SeasonTotals>(ss.Totals, kinds);
                }

                foreach (var w in ss.Weeks ?? new List<StatEntrySnapshot>())
                {
                    season.Weeks.Add(RestoreEntry<WeekEntry>(w, kinds));
                }

                seasons.Add(season);
            }

            stats.Restore(today, days, seasons);
        }

        private static StatEntrySnapshot CaptureEntry(PeriodFigures f)
        {
            var e = new StatEntrySnapshot
            {
                Date = f.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Reputation = f.Reputation,
                ResortValue = f.ResortValue,
                DayRatingSum = f.DayRatingSum,
            };
            var counts = new int[CountFields];
            counts[0] = f.DayCount;
            counts[1] = f.StayArrivals;
            counts[2] = f.DayArrivals;
            for (var i = 0; i < PeriodFigures.SkillCount; i++)
            {
                counts[3 + i] = f.ArrivalsBySkill[i];
            }

            counts[3 + PeriodFigures.SkillCount] = f.PeakInResort;
            counts[4 + PeriodFigures.SkillCount] = f.RatedVisitors;
            counts[5 + PeriodFigures.SkillCount] = f.Rides;
            counts[6 + PeriodFigures.SkillCount] = f.Runs;
            e.Counts = counts;

            e.Lifts = new int[f.Lifts.Count * LiftFields];
            for (var i = 0; i < f.Lifts.Count; i++)
            {
                var l = f.Lifts[i];
                var o = i * LiftFields;
                e.Lifts[o] = l.LiftId;
                e.Lifts[o + 1] = l.Rides;
                e.Lifts[o + 2] = l.Boardings;
                e.Lifts[o + 3] = (int)Math.Min(int.MaxValue, l.WaitSeconds);
                e.Lifts[o + 4] = l.PeakWaitSeconds;
                e.Lifts[o + 5] = l.OperatingMinutes;
                e.Lifts[o + 6] = l.CarryingMinutes;
            }

            e.Slopes = new int[f.Slopes.Count * 2];
            for (var i = 0; i < f.Slopes.Count; i++)
            {
                e.Slopes[i * 2] = f.Slopes[i].SlopeId;
                e.Slopes[i * 2 + 1] = f.Slopes[i].Runs;
            }

            e.Complaints = new int[f.Complaints.Count * 4];
            for (var i = 0; i < f.Complaints.Count; i++)
            {
                var c = f.Complaints[i];
                e.Complaints[i * 4] = (int)c.Kind;
                e.Complaints[i * 4 + 1] = (int)c.Place.Kind;
                e.Complaints[i * 4 + 2] = c.Place.Id;
                e.Complaints[i * 4 + 3] = c.Count;
            }

            return e;
        }

        private static T RestoreEntry<T>(StatEntrySnapshot e, List<ComplaintKind?> kinds) where T : PeriodFigures, new()
        {
            var f = new T
            {
                Date = DateTime.TryParseExact(e.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : default,
                Reputation = e.Reputation,
                ResortValue = e.ResortValue,
                DayRatingSum = e.DayRatingSum,
            };
            var c = e.Counts ?? new int[0];
            int At(int i) => i < c.Length ? c[i] : 0;
            f.DayCount = c.Length > 0 ? c[0] : 1;
            f.StayArrivals = At(1);
            f.DayArrivals = At(2);
            for (var i = 0; i < PeriodFigures.SkillCount; i++)
            {
                f.ArrivalsBySkill[i] = At(3 + i);
            }

            f.PeakInResort = At(3 + PeriodFigures.SkillCount);
            f.RatedVisitors = At(4 + PeriodFigures.SkillCount);
            f.Rides = At(5 + PeriodFigures.SkillCount);
            f.Runs = At(6 + PeriodFigures.SkillCount);

            var lifts = e.Lifts ?? new int[0];
            for (var o = 0; o + LiftFields <= lifts.Length; o += LiftFields)
            {
                var l = f.LiftFor(lifts[o]);
                l.Rides = lifts[o + 1];
                l.Boardings = lifts[o + 2];
                l.WaitSeconds = lifts[o + 3];
                l.PeakWaitSeconds = lifts[o + 4];
                l.OperatingMinutes = lifts[o + 5];
                l.CarryingMinutes = lifts[o + 6];
            }

            var slopes = e.Slopes ?? new int[0];
            for (var o = 0; o + 2 <= slopes.Length; o += 2)
            {
                f.SlopeFor(slopes[o]).Runs = slopes[o + 1];
            }

            var complaints = e.Complaints ?? new int[0];
            for (var o = 0; o + 4 <= complaints.Length; o += 4)
            {
                var index = complaints[o];
                var kind = index >= 0 && index < kinds.Count ? kinds[index] : null;
                if (kind != null)
                {
                    f.AddComplaints(kind.Value, new StatPlace((StatPlaceKind)complaints[o + 1], complaints[o + 2]), complaints[o + 3]);
                }
            }

            return f;
        }
    }
}
