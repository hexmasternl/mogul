using System;
using System.Collections.Generic;
using System.Diagnostics;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using Mogul.Simulation.Visitors;

namespace Mogul.Editor.Balance
{
    /// <summary>One day of the starter resort run (starter-resort-economy "Daily money report").</summary>
    public sealed class StarterResortDay
    {
        public StarterResortDay(DateTime date) => Date = date.Date;

        public DateTime Date { get; }

        /// <summary>The day's amount per finance category, as the finance panel shows it (income and expenses positive).</summary>
        public long[] ByCategory { get; } = new long[FinanceCategories.Count];

        public long Of(FinanceCategory category) => ByCategory[(int)category];

        public long Income
        {
            get
            {
                long sum = 0;
                for (var i = 0; i < ByCategory.Length; i++)
                {
                    if (FinanceCategories.IsIncome((FinanceCategory)i))
                    {
                        sum += ByCategory[i];
                    }
                }

                return sum;
            }
        }

        /// <summary>The day's expenses without construction (running costs, wages and every other expense).</summary>
        public long OperatingCosts
        {
            get
            {
                long sum = 0;
                for (var i = 0; i < ByCategory.Length; i++)
                {
                    var category = (FinanceCategory)i;
                    if (FinanceCategories.KindOf(category) == FinanceCategoryKind.Expense && category != FinanceCategory.Construction)
                    {
                        sum += ByCategory[i];
                    }
                }

                return sum;
            }
        }

        /// <summary>Income minus expenses, construction excluded.</summary>
        public long Result => Income - OperatingCosts;

        /// <summary>The balance when the day closed.</summary>
        public long Balance { get; set; }

        /// <summary>Day visitors who arrived (members of the day groups that came).</summary>
        public int DayVisitors { get; set; }

        /// <summary>Stay guests who arrived.</summary>
        public int StayGuests { get; set; }

        /// <summary>Day visitors turned away because no lot had room.</summary>
        public int TurnedAway { get; set; }

        /// <summary>The reputation when the day closed (after the night's update of the evening before).</summary>
        public double Reputation { get; set; }
    }

    /// <summary>
    /// The starter resort's first season (starter-resort-economy "Simulated first season", design D3): a new game on the
    /// shipped map with a fixed weather seed, the reference starter resort built through the normal rules, opened to the
    /// public, then stepped with the same fixed steps as play (the calendar's night fast-forward included) without any
    /// player action, collecting one row per calendar day from the ledger's bookings, the visitor arrivals and the
    /// reputation. Everything in the session is seeded, so the same balance and tuning give the same rows.
    /// </summary>
    public sealed class StarterResortRun
    {
        /// <summary>The first day of the season: the new game's first day.</summary>
        public static readonly DateTime SeasonStart = new DateTime(2026, 11, 1);

        /// <summary>The last day of the season.</summary>
        public static readonly DateTime SeasonEnd = new DateTime(2027, 4, 30);

        /// <summary>
        /// The fixed step of the run (s): five times play's 0.1 s, so a season fits a test run. Calendar time, running
        /// costs and visitor arrivals follow the calendar at any step; lifts and skiers move the same distance per game
        /// second in coarser steps. The step is fixed, so the run stays deterministic.
        /// </summary>
        public const float StepSeconds = 0.5f;

        private readonly Dictionary<DateTime, StarterResortDay> _days = new Dictionary<DateTime, StarterResortDay>();
        private readonly List<StarterResortDay> _ordered = new List<StarterResortDay>();
        private GameSession _session;
        private long _turnedAwayDay = -1;
        private int _turnedAway;
        private DateTime _firstDay = SeasonStart;
        private readonly SortedDictionary<string, long> _costs = new SortedDictionary<string, long>();

        /// <summary>The run's expenses without construction per structure ("Lift 2") or category and structure, for the biggest drains.</summary>
        public IReadOnlyDictionary<string, long> CostsByStructure => _costs;

        private StarterResortRun()
        {
        }

        public GameSession Session => _session;

        public StarterResortBuild Build { get; private set; }

        /// <summary>The rows, one per calendar day from the first to the last day run, in date order.</summary>
        public IReadOnlyList<StarterResortDay> Days => _ordered;

        /// <summary>Real time the run took (building and stepping).</summary>
        public TimeSpan Elapsed { get; private set; }

        /// <summary>Fixed simulation steps made.</summary>
        public long Steps { get; private set; }

        /// <summary>The whole first season, 1 November 2026 to 30 April 2027.</summary>
        public static StarterResortRun Season(StarterResort resort = null) => Run(SeasonStart, SeasonEnd, resort);

        /// <summary>
        /// A new game with <paramref name="resort"/> (the reference one when null) built and opened at 08:00 on
        /// <paramref name="firstDay"/> (1 November for the real first season; a later day starts a slice there) and run to
        /// the end of <paramref name="lastDay"/>.
        /// </summary>
        public static StarterResortRun Run(DateTime firstDay, DateTime lastDay, StarterResort resort = null, float stepSeconds = StepSeconds)
        {
            var run = new StarterResortRun { _firstDay = firstDay.Date };
            var watch = Stopwatch.StartNew();
            run._session = StarterResortBuilder.NewGame();
            run._session.UseStepSeconds(stepSeconds);
            if (firstDay.Date > SeasonStart)
            {
                run._session.Calendar.Set(VisitorSystem.At((long)(firstDay.Date - SeasonStart).TotalDays, GameClockSettings.DayStartHour));
            }
            var session = run._session;
            session.Ledger.Booked += run.OnBooked;
            session.Finance.DayChanged += run.OnDayClosed;
            session.Visitors.GroupArrived += run.OnArrived;
            run.Build = StarterResortBuilder.Build(session, resort ?? StarterResort.Reference);
            session.SetOpenToPublic(true);

            var end = lastDay.Date.AddDays(1);
            while (session.Calendar.LocalDateTime < end)
            {
                session.Step();
                run.Steps++;
                var visitors = session.Visitors;
                if (visitors.TurnedAwayDay >= 0)
                {
                    run._turnedAwayDay = visitors.TurnedAwayDay;
                    run._turnedAway = visitors.TurnedAwayToday;
                }
            }

            // The step that crossed midnight after the last day may have booked into the next day: not part of the run.
            while (run._ordered.Count > 0 && run._ordered[run._ordered.Count - 1].Date > lastDay.Date)
            {
                run._days.Remove(run._ordered[run._ordered.Count - 1].Date);
                run._ordered.RemoveAt(run._ordered.Count - 1);
            }

            session.Ledger.Booked -= run.OnBooked;
            session.Finance.DayChanged -= run.OnDayClosed;
            session.Visitors.GroupArrived -= run.OnArrived;
            watch.Stop();
            run.Elapsed = watch.Elapsed;
            return run;
        }

        private StarterResortDay Day(DateTime date)
        {
            date = date.Date;
            if (!_days.TryGetValue(date, out var day))
            {
                // Rows for every date, even one without a booking.
                var next = _ordered.Count > 0 ? _ordered[_ordered.Count - 1].Date.AddDays(1) : _firstDay;
                for (; next <= date; next = next.AddDays(1))
                {
                    var row = new StarterResortDay(next) { Balance = _session.Ledger.BalanceTaler };
                    _days[next] = row;
                    _ordered.Add(row);
                }

                day = _days[date];
            }

            return day;
        }

        private StarterResortDay Today => Day(_session.Calendar.LocalDateTime);

        private void OnBooked(FinanceBooking booking)
        {
            Today.ByCategory[(int)booking.Category] += booking.CategoryAmount;
            if (FinanceCategories.IsExpense(booking.Category) && booking.Category != FinanceCategory.Construction)
            {
                var key = booking.Structure.HasValue ? booking.Structure.Value.Kind + " " + booking.Structure.Value.Id : "Resort-wide (parking lot, road)";
                key = booking.Category == FinanceCategory.RunningCosts ? key : FinanceCategories.DisplayName(booking.Category) + ": " + key;
                _costs.TryGetValue(key, out var sum);
                _costs[key] = sum + booking.CategoryAmount;
            }
        }

        private void OnArrived(VisitorGroup group)
        {
            if (group.Kind == VisitorKind.StayGuest)
            {
                Today.StayGuests += group.Members.Count;
            }
            else
            {
                Today.DayVisitors += group.Members.Count;
            }
        }

        /// <summary>Raised by the finance records as the calendar day changes, before anything is booked into the new day.</summary>
        private void OnDayClosed()
        {
            var closed = Day(_session.Calendar.LocalDateTime.Date.AddDays(-1));
            closed.Balance = _session.Ledger.BalanceTaler;
            closed.Reputation = _session.ResortValue.Reputation.Value;
            var closedVisitorDay = VisitorSystem.DayOf(_session.Calendar.GameSeconds) - 1;
            if (_turnedAwayDay == closedVisitorDay)
            {
                closed.TurnedAway = _turnedAway;
            }
        }

        /// <summary>The date of the day <paramref name="gameSeconds"/> falls in (local calendar).</summary>
        public static DateTime DateAt(long gameSeconds) => GameCalendar.LocalDateTimeAt(gameSeconds).Date;
    }
}
