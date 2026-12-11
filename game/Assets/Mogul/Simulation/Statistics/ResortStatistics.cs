using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Statistics
{
    /// <summary>
    /// What a complaint is about (resort-statistics spec, game-play-statistics-panel design §3). Only ever appended to:
    /// saved by name, so a later system can add kinds without changing saved data of the existing ones.
    /// </summary>
    public enum ComplaintKind
    {
        /// <summary>A visitor boarded a lift after more than <see cref="ResortStatistics.LongWaitMinutes"/> in its queue.</summary>
        LongWait,

        /// <summary>A visitor was queueing at or riding a lift when it broke down or closed for safety.</summary>
        LiftStopped,
    }

    /// <summary>The kind of place a figure belongs to.</summary>
    public enum StatPlaceKind
    {
        Lift,
        Slope,
    }

    /// <summary>A lift or a slope, by id (lift ids are shared by every lift kind; slopes by their network id).</summary>
    public readonly struct StatPlace : IEquatable<StatPlace>, IComparable<StatPlace>
    {
        public StatPlace(StatPlaceKind kind, int id)
        {
            Kind = kind;
            Id = id;
        }

        public StatPlaceKind Kind { get; }

        public int Id { get; }

        public static StatPlace Lift(int id) => new StatPlace(StatPlaceKind.Lift, id);

        public static StatPlace Slope(int id) => new StatPlace(StatPlaceKind.Slope, id);

        public bool Equals(StatPlace other) => Kind == other.Kind && Id == other.Id;

        public override bool Equals(object obj) => obj is StatPlace other && Equals(other);

        public override int GetHashCode() => ((int)Kind * 397) ^ Id;

        public int CompareTo(StatPlace other) => Kind != other.Kind ? Kind.CompareTo(other.Kind) : Id.CompareTo(other.Id);

        public override string ToString() => Kind + " " + Id;
    }

    /// <summary>One lift's figures over a period (a day, a week or a season year).</summary>
    public sealed class LiftFigures
    {
        public int LiftId;
        public int Rides;
        public int Boardings;

        /// <summary>Seconds waited in the queue by the period's boardings, summed (each boarding rounded to a whole second).</summary>
        public long WaitSeconds;

        /// <summary>The longest wait of one boarding, in seconds.</summary>
        public int PeakWaitSeconds;

        /// <summary>Game minutes in which the lifts were open (design §4).</summary>
        public int OperatingMinutes;

        /// <summary>The operating minutes in which this lift could carry visitors (its wait not Stopped).</summary>
        public int CarryingMinutes;

        /// <summary>Average wait per boarding in minutes; null with no boardings.</summary>
        public double? AverageWaitMinutes => Boardings > 0 ? WaitSeconds / (double)Boardings / 60.0 : (double?)null;

        /// <summary>Carrying ÷ operating minutes (0–1); null with no operating minutes ("no data").</summary>
        public double? Uptime => OperatingMinutes > 0 ? CarryingMinutes / (double)OperatingMinutes : (double?)null;

        public void Add(LiftFigures other)
        {
            Rides += other.Rides;
            Boardings += other.Boardings;
            WaitSeconds += other.WaitSeconds;
            PeakWaitSeconds = Math.Max(PeakWaitSeconds, other.PeakWaitSeconds);
            OperatingMinutes += other.OperatingMinutes;
            CarryingMinutes += other.CarryingMinutes;
        }
    }

    /// <summary>One slope's figures over a period.</summary>
    public sealed class SlopeFigures
    {
        public int SlopeId;
        public int Runs;
    }

    /// <summary>Complaints of one kind at one place over a period.</summary>
    public sealed class ComplaintCount
    {
        public ComplaintKind Kind;
        public StatPlace Place;
        public int Count;
    }

    /// <summary>
    /// The figures of a period: a day, a week or a season year (design §1). Per-structure figures are kept in small
    /// lists sorted by id, so a lift with no activity stores nothing.
    /// </summary>
    public class PeriodFigures
    {
        public const int SkillCount = 5;

        /// <summary>The first day of the period (local date).</summary>
        public DateTime Date;

        /// <summary>The number of days summed into the period (1 for a day entry; up to 7 for a week).</summary>
        public int DayCount = 1;

        public int StayArrivals;
        public int DayArrivals;

        /// <summary>Arrivals per <c>VisitorSkill</c> (Beginner to Expert).</summary>
        public readonly int[] ArrivalsBySkill = new int[SkillCount];

        /// <summary>The most visitors present in the resort at once.</summary>
        public int PeakInResort;

        /// <summary>The reputation after the period's (last) nightly update.</summary>
        public double Reputation;

        /// <summary>The resort value after the period's (last) nightly update.</summary>
        public double ResortValue;

        public double DayRatingSum;
        public int RatedVisitors;
        public int Rides;
        public int Runs;

        public readonly List<LiftFigures> Lifts = new List<LiftFigures>();
        public readonly List<SlopeFigures> Slopes = new List<SlopeFigures>();
        public readonly List<ComplaintCount> Complaints = new List<ComplaintCount>();

        public int Arrivals => StayArrivals + DayArrivals;

        /// <summary>The average day rating (sum ÷ count); null ("no ratings") when no rating was recorded.</summary>
        public double? AverageDayRating => RatedVisitors > 0 ? DayRatingSum / RatedVisitors : (double?)null;

        public int ComplaintTotal
        {
            get
            {
                var n = 0;
                for (var i = 0; i < Complaints.Count; i++)
                {
                    n += Complaints[i].Count;
                }

                return n;
            }
        }

        /// <summary>The lift's figures, or null when it had none in the period.</summary>
        public LiftFigures LiftOf(int liftId)
        {
            var i = IndexOfLift(liftId);
            return i >= 0 ? Lifts[i] : null;
        }

        /// <summary>The slope's runs in the period (0 when none).</summary>
        public int RunsOf(int slopeId)
        {
            var i = IndexOfSlope(slopeId);
            return i >= 0 ? Slopes[i].Runs : 0;
        }

        /// <summary>The complaints of <paramref name="kind"/> at <paramref name="place"/> (0 when none).</summary>
        public int ComplaintsOf(ComplaintKind kind, StatPlace place)
        {
            for (var i = 0; i < Complaints.Count; i++)
            {
                var c = Complaints[i];
                if (c.Kind == kind && c.Place.Equals(place))
                {
                    return c.Count;
                }
            }

            return 0;
        }

        /// <summary>Every complaint at <paramref name="place"/>, of any kind.</summary>
        public int ComplaintsAt(StatPlace place)
        {
            var n = 0;
            for (var i = 0; i < Complaints.Count; i++)
            {
                if (Complaints[i].Place.Equals(place))
                {
                    n += Complaints[i].Count;
                }
            }

            return n;
        }

        /// <summary>The lift's figures, added (in id order) when missing.</summary>
        public LiftFigures LiftFor(int liftId)
        {
            var i = IndexOfLift(liftId);
            if (i >= 0)
            {
                return Lifts[i];
            }

            var f = new LiftFigures { LiftId = liftId };
            Lifts.Insert(~i, f);
            return f;
        }

        /// <summary>The slope's figures, added (in id order) when missing.</summary>
        public SlopeFigures SlopeFor(int slopeId)
        {
            var i = IndexOfSlope(slopeId);
            if (i >= 0)
            {
                return Slopes[i];
            }

            var f = new SlopeFigures { SlopeId = slopeId };
            Slopes.Insert(~i, f);
            return f;
        }

        /// <summary>Adds <paramref name="count"/> complaints of a kind at a place.</summary>
        public void AddComplaints(ComplaintKind kind, StatPlace place, int count)
        {
            if (count <= 0)
            {
                return;
            }

            for (var i = 0; i < Complaints.Count; i++)
            {
                var c = Complaints[i];
                if (c.Kind == kind && c.Place.Equals(place))
                {
                    c.Count += count;
                    return;
                }
            }

            Complaints.Add(new ComplaintCount { Kind = kind, Place = place, Count = count });
        }

        /// <summary>
        /// Adds a later period: counts are summed, the peak is the maximum, reputation and value become the later
        /// period's; per-structure figures and complaints only when <paramref name="structures"/>.
        /// </summary>
        public void Add(PeriodFigures other, bool structures = true)
        {
            DayCount += other.DayCount;
            StayArrivals += other.StayArrivals;
            DayArrivals += other.DayArrivals;
            for (var i = 0; i < SkillCount; i++)
            {
                ArrivalsBySkill[i] += other.ArrivalsBySkill[i];
            }

            PeakInResort = Math.Max(PeakInResort, other.PeakInResort);
            Reputation = other.Reputation;
            ResortValue = other.ResortValue;
            DayRatingSum += other.DayRatingSum;
            RatedVisitors += other.RatedVisitors;
            Rides += other.Rides;
            Runs += other.Runs;
            if (!structures)
            {
                return;
            }

            foreach (var l in other.Lifts)
            {
                LiftFor(l.LiftId).Add(l);
            }

            foreach (var s in other.Slopes)
            {
                SlopeFor(s.SlopeId).Runs += s.Runs;
            }

            foreach (var c in other.Complaints)
            {
                AddComplaints(c.Kind, c.Place, c.Count);
            }
        }

        /// <summary>A copy of <paramref name="first"/> as the start of a sum (date, figures and, when asked, structures).</summary>
        public static T StartFrom<T>(PeriodFigures first, bool structures) where T : PeriodFigures, new()
        {
            var sum = new T { Date = first.Date, DayCount = 0 };
            sum.Add(first, structures);
            return sum;
        }

        private int IndexOfLift(int liftId)
        {
            int lo = 0, hi = Lifts.Count - 1;
            while (lo <= hi)
            {
                var mid = (lo + hi) >> 1;
                var id = Lifts[mid].LiftId;
                if (id == liftId)
                {
                    return mid;
                }

                if (id < liftId)
                {
                    lo = mid + 1;
                }
                else
                {
                    hi = mid - 1;
                }
            }

            return ~lo;
        }

        private int IndexOfSlope(int slopeId)
        {
            int lo = 0, hi = Slopes.Count - 1;
            while (lo <= hi)
            {
                var mid = (lo + hi) >> 1;
                var id = Slopes[mid].SlopeId;
                if (id == slopeId)
                {
                    return mid;
                }

                if (id < slopeId)
                {
                    lo = mid + 1;
                }
                else
                {
                    hi = mid - 1;
                }
            }

            return ~lo;
        }
    }

    /// <summary>One game day's figures (design §1).</summary>
    public sealed class DayEntry : PeriodFigures
    {
    }

    /// <summary>
    /// A Monday–Sunday week of an earlier season year (the first and last week may be short): summed counts, the
    /// week's peak and the reputation and value of its last day. Per-structure figures of earlier season years are in
    /// <see cref="SeasonYear.Totals"/>.
    /// </summary>
    public sealed class WeekEntry : PeriodFigures
    {
    }

    /// <summary>Per-structure and resort totals of a whole season year.</summary>
    public sealed class SeasonTotals : PeriodFigures
    {
    }

    /// <summary>An earlier season year: its weeks and its totals.</summary>
    public sealed class SeasonYear
    {
        /// <summary>The calendar year the season year starts in (1 November).</summary>
        public int StartYear;

        public readonly List<WeekEntry> Weeks = new List<WeekEntry>();

        public SeasonTotals Totals = new SeasonTotals { DayCount = 0 };
    }

    /// <summary>The ranges the statistics panel shows (design §5).</summary>
    public enum StatRange
    {
        ThisWeek,
        ThisSeason,
        AllSeasons,
    }

    /// <summary>
    /// The resort's statistics history (resort-statistics spec, game-play-statistics-panel design §1–§5): today's entry
    /// being filled, the closed days of the current season year, and weekly entries plus per-structure totals of at
    /// most <see cref="MaxEarlierSeasons"/> earlier season years. Recording never changes the simulation and, once a
    /// structure has figures today, allocates nothing.
    /// </summary>
    public sealed class ResortStatistics
    {
        /// <summary>The number of earlier season years kept (the oldest is dropped first).</summary>
        public const int MaxEarlierSeasons = 10;

        /// <summary>The default long-wait threshold in game minutes (design §3, tuning).</summary>
        public const double DefaultLongWaitMinutes = 15.0;

        private readonly List<DayEntry> _days = new List<DayEntry>();
        private readonly List<SeasonYear> _seasons = new List<SeasonYear>();

        public ResortStatistics(DateTime today)
        {
            Today = new DayEntry { Date = today.Date };
        }

        /// <summary>A boarding after more than this many game minutes in the queue is a long-wait complaint.</summary>
        public double LongWaitMinutes { get; set; } = DefaultLongWaitMinutes;

        /// <summary>
        /// Whether a place still exists; places that do not are dropped from the season totals at the season-year change
        /// (their figures stay in the resort totals). Null: every place is kept.
        /// </summary>
        public Func<StatPlace, bool> Exists { get; set; }

        /// <summary>Today's entry, being filled.</summary>
        public DayEntry Today { get; private set; }

        /// <summary>The closed days of the current season year, in date order.</summary>
        public IReadOnlyList<DayEntry> Days => _days;

        /// <summary>The kept earlier season years, oldest first.</summary>
        public IReadOnlyList<SeasonYear> Seasons => _seasons;

        /// <summary>Raised after a day was closed (and a season year rolled over, if it ended).</summary>
        public event Action DayClosed;

        /// <summary>The season year (its starting calendar year) a date belongs to.</summary>
        public static int SeasonYearOf(DateTime date) => date.Month >= 11 ? date.Year : date.Year - 1;

        /// <summary>The Monday of the week <paramref name="date"/> is in.</summary>
        public static DateTime WeekStartOf(DateTime date) => date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

        // --- recording -------------------------------------------------------------------------------------------

        /// <summary>A visitor arrived: a stay guest or a day visitor, of skill level <paramref name="skill"/> (0–4).</summary>
        public void RecordArrival(bool stayGuest, int skill)
        {
            if (stayGuest)
            {
                Today.StayArrivals++;
            }
            else
            {
                Today.DayArrivals++;
            }

            if (skill >= 0 && skill < PeriodFigures.SkillCount)
            {
                Today.ArrivalsBySkill[skill]++;
            }
        }

        /// <summary>The number of visitors present now (sampled every step); today's peak follows the maximum.</summary>
        public void SamplePresent(int count)
        {
            if (count > Today.PeakInResort)
            {
                Today.PeakInResort = count;
            }
        }

        /// <summary>A visitor day rating (0–100) recorded today.</summary>
        public void RecordDayRating(double rating)
        {
            Today.DayRatingSum += rating;
            Today.RatedVisitors++;
        }

        /// <summary>A ride on lift <paramref name="liftId"/> (counted when the visitor boards).</summary>
        public void RecordRide(int liftId)
        {
            Today.Rides++;
            Today.LiftFor(liftId).Rides++;
        }

        /// <summary>
        /// A visitor boarded lift <paramref name="liftId"/> after <paramref name="waitedSeconds"/> in its queue; a wait
        /// over <see cref="LongWaitMinutes"/> is a long-wait complaint at the lift.
        /// </summary>
        public void RecordBoarding(int liftId, double waitedSeconds)
        {
            var wait = waitedSeconds > 0 ? (int)Math.Round(waitedSeconds) : 0;
            var lift = Today.LiftFor(liftId);
            lift.Boardings++;
            lift.WaitSeconds += wait;
            if (wait > lift.PeakWaitSeconds)
            {
                lift.PeakWaitSeconds = wait;
            }

            if (waitedSeconds > LongWaitMinutes * 60.0)
            {
                Complain(ComplaintKind.LongWait, StatPlace.Lift(liftId));
            }
        }

        /// <summary>A visitor reached the end of slope <paramref name="slopeId"/> while skiing it.</summary>
        public void RecordRun(int slopeId)
        {
            Today.Runs++;
            Today.SlopeFor(slopeId).Runs++;
        }

        /// <summary>
        /// <paramref name="minutes"/> game minutes in which the lifts were open passed for lift
        /// <paramref name="liftId"/>; <paramref name="carrying"/> when it could carry visitors in them (design §4).
        /// </summary>
        public void CountLiftMinutes(int liftId, int minutes, bool carrying)
        {
            if (minutes <= 0)
            {
                return;
            }

            var lift = Today.LiftFor(liftId);
            lift.OperatingMinutes += minutes;
            if (carrying)
            {
                lift.CarryingMinutes += minutes;
            }
        }

        /// <summary>Adds <paramref name="count"/> complaints of <paramref name="kind"/> at <paramref name="place"/> today.</summary>
        public void Complain(ComplaintKind kind, StatPlace place, int count = 1) => Today.AddComplaints(kind, place, count);

        // --- the night (design §2) ---------------------------------------------------------------------------------

        /// <summary>
        /// Closes today's entry for <paramref name="date"/> with the reputation and resort value after that night's
        /// update, appends it to <see cref="Days"/> and starts the next day. When the closed day is the last of its
        /// season year (31 October), the season year rolls over into weeks and totals.
        /// </summary>
        public void OnNight(DateTime date, double reputation, double resortValue)
        {
            var closed = Today;
            closed.Date = date.Date;
            closed.DayCount = 1;
            closed.Reputation = reputation;
            closed.ResortValue = resortValue;
            _days.Add(closed);
            var next = date.Date.AddDays(1);
            Today = new DayEntry { Date = next };
            if (SeasonYearOf(next) != SeasonYearOf(closed.Date))
            {
                RollOver();
            }

            DayClosed?.Invoke();
        }

        /// <summary>
        /// Sums the closed days into Monday–Sunday weeks per season year, totals the per-structure figures (dropping
        /// places that no longer exist), and keeps at most <see cref="MaxEarlierSeasons"/> earlier season years.
        /// </summary>
        private void RollOver()
        {
            var current = SeasonYearOf(Today.Date);
            SeasonYear season = null;
            WeekEntry week = null;
            foreach (var day in _days)
            {
                var year = SeasonYearOf(day.Date);
                if (year >= current)
                {
                    continue;
                }

                if (season == null || season.StartYear != year)
                {
                    season = SeasonFor(year);
                    week = null;
                }

                var start = WeekStartOf(day.Date);
                if (week == null || WeekStartOf(week.Date) != start)
                {
                    week = new WeekEntry { Date = day.Date, DayCount = 0 };
                    season.Weeks.Add(week);
                }

                week.Add(day, false);
                if (season.Totals.DayCount == 0)
                {
                    season.Totals.Date = day.Date;
                }

                season.Totals.Add(day);
            }

            _days.RemoveAll(d => SeasonYearOf(d.Date) < current);
            foreach (var s in _seasons)
            {
                DropRemoved(s.Totals);
            }

            while (_seasons.Count > MaxEarlierSeasons)
            {
                _seasons.RemoveAt(0);
            }
        }

        private SeasonYear SeasonFor(int startYear)
        {
            foreach (var s in _seasons)
            {
                if (s.StartYear == startYear)
                {
                    return s;
                }
            }

            var added = new SeasonYear { StartYear = startYear };
            var i = 0;
            while (i < _seasons.Count && _seasons[i].StartYear < startYear)
            {
                i++;
            }

            _seasons.Insert(i, added);
            return added;
        }

        private void DropRemoved(PeriodFigures totals)
        {
            if (Exists == null)
            {
                return;
            }

            totals.Lifts.RemoveAll(l => !Exists(StatPlace.Lift(l.LiftId)));
            totals.Slopes.RemoveAll(s => !Exists(StatPlace.Slope(s.SlopeId)));
            totals.Complaints.RemoveAll(c => !Exists(c.Place));
        }

        // --- ranges (design §5) -------------------------------------------------------------------------------------

        /// <summary>The number of points This week shows at most (the last 7 days, today so far included).</summary>
        public const int WeekPoints = 7;

        /// <summary>
        /// The chart points of a range, oldest first: This week, the last days of the current season year with today so
        /// far as the last point (fewer than 7 at the start of a season year); This season, one per day from 1 November
        /// to today; All seasons, one per week over every kept season year and the current one. Allocates (UI only).
        /// </summary>
        public List<PeriodFigures> Range(StatRange range)
        {
            var points = new List<PeriodFigures>();
            switch (range)
            {
                case StatRange.ThisWeek:
                    for (var i = Math.Max(0, _days.Count - (WeekPoints - 1)); i < _days.Count; i++)
                    {
                        points.Add(_days[i]);
                    }

                    points.Add(Today);
                    break;
                case StatRange.ThisSeason:
                    points.AddRange(_days);
                    points.Add(Today);
                    break;
                default:
                    foreach (var s in _seasons)
                    {
                        points.AddRange(s.Weeks);
                    }

                    WeekEntry week = null;
                    for (var i = 0; i <= _days.Count; i++)
                    {
                        var day = i < _days.Count ? (PeriodFigures)_days[i] : Today;
                        if (week == null || WeekStartOf(week.Date) != WeekStartOf(day.Date))
                        {
                            week = new WeekEntry { Date = day.Date, DayCount = 0 };
                            points.Add(week);
                        }

                        week.Add(day, false);
                    }

                    break;
            }

            return points;
        }

        /// <summary>
        /// The figures of a whole range, per structure and complaints included: the sum of its days for This week and
        /// This season; for All seasons the kept season totals plus the current season year's days and today.
        /// </summary>
        public PeriodFigures Sum(StatRange range)
        {
            var sum = new PeriodFigures { DayCount = 0 };
            if (range == StatRange.AllSeasons)
            {
                foreach (var s in _seasons)
                {
                    sum.Add(s.Totals);
                }

                foreach (var d in _days)
                {
                    sum.Add(d);
                }

                sum.Add(Today);
            }
            else
            {
                foreach (var p in Range(range))
                {
                    sum.Add(p);
                }
            }

            return sum;
        }

        /// <summary>The range's complaints summed by kind and place, highest count first (ties: kind, then place), at most <paramref name="max"/>.</summary>
        public List<ComplaintCount> TopComplaints(StatRange range, int max = 5)
        {
            var all = Sum(range).Complaints;
            all.Sort((a, b) => a.Count != b.Count ? b.Count.CompareTo(a.Count)
                : a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : a.Place.CompareTo(b.Place));
            if (all.Count > max)
            {
                all.RemoveRange(max, all.Count - max);
            }

            return all;
        }

        // --- restore ---------------------------------------------------------------------------------------------

        /// <summary>Puts back saved history (format 38); an older save passes none and starts with empty history.</summary>
        public void Restore(DayEntry today, IEnumerable<DayEntry> days, IEnumerable<SeasonYear> seasons)
        {
            _days.Clear();
            _seasons.Clear();
            if (today != null)
            {
                Today = today;
            }

            if (days != null)
            {
                _days.AddRange(days);
                _days.Sort((a, b) => a.Date.CompareTo(b.Date));
            }

            if (seasons != null)
            {
                _seasons.AddRange(seasons);
                _seasons.Sort((a, b) => a.StartYear.CompareTo(b.StartYear));
            }
        }
    }
}
