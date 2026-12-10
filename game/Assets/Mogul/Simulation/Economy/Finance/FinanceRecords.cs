using System;
using System.Collections.Generic;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Economy.Finance
{
    /// <summary>The periods the records keep totals for.</summary>
    public enum FinancePeriod
    {
        Today,
        ThisMonth,

        /// <summary>The season year, 1 November to 31 October.</summary>
        Season,
    }

    /// <summary>What one structure earned and cost in a period; its <see cref="Profit"/> is income minus running costs.</summary>
    public sealed class StructureTotals
    {
        public long Income;
        public long RunningCosts;
        public long BuildCost;

        /// <summary>Operating profit: the build cost is shown separately and not subtracted.</summary>
        public long Profit => Income - RunningCosts;
    }

    /// <summary>The totals of one period: per category and per structure.</summary>
    public sealed class PeriodTotals
    {
        /// <summary>Per category: income for income categories, the amount spent (refunds subtracted) for expense categories.</summary>
        public readonly long[] ByCategory = new long[FinanceCategories.Count];

        /// <summary>Per structure, in a stable order.</summary>
        public readonly SortedDictionary<StructureRef, StructureTotals> Structures = new SortedDictionary<StructureRef, StructureTotals>();

        public long Of(FinanceCategory category) => ByCategory[(int)category];

        public long Income => Sum(FinanceCategoryKind.Income);

        public long Expenses => Sum(FinanceCategoryKind.Expense);

        /// <summary>Income minus expenses; financing (loan principal) never counts (game-play-bank-loans).</summary>
        public long Result => Income - Expenses;

        /// <summary>Loan received minus Loan repaid: the net financing movement of the period.</summary>
        public long NetFinancing => Of(FinanceCategory.LoanReceived) - Of(FinanceCategory.LoanRepaid);

        private long Sum(FinanceCategoryKind kind)
        {
            long sum = 0;
            for (var i = 0; i < ByCategory.Length; i++)
            {
                if (FinanceCategories.KindOf((FinanceCategory)i) == kind)
                {
                    sum += ByCategory[i];
                }
            }

            return sum;
        }

        internal void Add(FinanceCategory category, long amount, StructureRef? structure)
        {
            ByCategory[(int)category] += amount;
            if (!structure.HasValue || FinanceCategories.IsFinancing(category))
            {
                return;
            }

            var t = TotalsOf(structure.Value);
            if (FinanceCategories.IsIncome(category))
            {
                t.Income += amount;
            }
            else if (category == FinanceCategory.Construction)
            {
                t.BuildCost += amount;
            }
            else
            {
                t.RunningCosts += amount;
            }
        }

        internal StructureTotals TotalsOf(StructureRef structure)
        {
            if (!Structures.TryGetValue(structure, out var t))
            {
                t = new StructureTotals();
                Structures[structure] = t;
            }

            return t;
        }

        public void Clear()
        {
            Array.Clear(ByCategory, 0, ByCategory.Length);
            Structures.Clear();
        }
    }

    /// <summary>The income and expenses of each month of one finished season year, November first.</summary>
    public sealed class SeasonHistory
    {
        public int StartYear;
        public readonly long[] Income = new long[12];
        public readonly long[] Expenses = new long[12];
    }

    /// <summary>
    /// The finance records (game-play-finance-panel design §2): totals per category and structure for today, this month
    /// and the season year, the closing balance of each day of the season year, and monthly results (current season
    /// year and earlier ones). Listens to <see cref="Ledger.Booked"/>; <see cref="OnDayChanged"/> rolls the periods.
    /// Dates come from simulated game time only, never from the frame rate or game speed.
    /// </summary>
    public sealed class FinanceRecords
    {
        /// <summary>The most days a season year has.</summary>
        public const int MaxDays = 366;

        /// <summary>Marks a day with no recorded closing balance.</summary>
        public const long NoBalance = long.MinValue;

        private readonly Ledger _ledger;
        private readonly Func<DateTime> _now;
        private DateTime? _date;

        public FinanceRecords(Ledger ledger, Func<DateTime> now)
        {
            _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            _now = now ?? throw new ArgumentNullException(nameof(now));
            _ledger.Booked += OnBooked;
            Array.Fill(ClosingBalances, NoBalance);
        }

        /// <summary>Raised after the periods rolled at a day change (the finance panel refreshes).</summary>
        public event Action DayChanged;

        public PeriodTotals Today { get; } = new PeriodTotals();

        public PeriodTotals ThisMonth { get; } = new PeriodTotals();

        public PeriodTotals Season { get; } = new PeriodTotals();

        /// <summary>Income of each month of the current season year (index 0 = November).</summary>
        public long[] MonthIncome { get; } = new long[12];

        /// <summary>Expenses of each month of the current season year (index 0 = November).</summary>
        public long[] MonthExpenses { get; } = new long[12];

        /// <summary>The closing balance of each day of the current season year (index 0 = 1 November), <see cref="NoBalance"/> when not recorded.</summary>
        public long[] ClosingBalances { get; } = new long[MaxDays];

        /// <summary>The monthly results of the earlier season years, oldest first.</summary>
        public List<SeasonHistory> History { get; } = new List<SeasonHistory>();

        /// <summary>The rides each lift gave today (lift id → rides), for the lift-pass share.</summary>
        public SortedDictionary<int, int> RidesToday { get; } = new SortedDictionary<int, int>();

        /// <summary>The shares of the lift-pass income worked out at the last day change (lift id → Taler); for inspection and tests.</summary>
        public SortedDictionary<int, long> LastShares { get; } = new SortedDictionary<int, long>();

        /// <summary>The game date the records are on.</summary>
        public DateTime Date
        {
            get
            {
                _date ??= _now().Date;
                return _date.Value;
            }
        }

        /// <summary>The year of the 1 November the current season year started on.</summary>
        public int SeasonStartYear => SeasonStartYearOf(Date);

        /// <summary>The day of the current season year (0 = 1 November).</summary>
        public int DayOfSeason => DayOfSeasonOf(Date);

        public PeriodTotals Totals(FinancePeriod period) =>
            period == FinancePeriod.Today ? Today : period == FinancePeriod.ThisMonth ? ThisMonth : Season;

        public static int SeasonStartYearOf(DateTime date) => date.Month >= 11 ? date.Year : date.Year - 1;

        /// <summary>The month index in the season year: 0 = November … 11 = October.</summary>
        public static int MonthIndexOf(DateTime date) => (date.Month + 1) % 12;

        public static int DayOfSeasonOf(DateTime date) => (int)(date.Date - new DateTime(SeasonStartYearOf(date), 11, 1)).TotalDays;

        /// <summary>Counts a ride on lift <paramref name="liftId"/> today.</summary>
        public void RecordRide(int liftId)
        {
            RidesToday.TryGetValue(liftId, out var n);
            RidesToday[liftId] = n + 1;
        }

        /// <summary>Moves a build cost booked resort-wide onto the structure that was built (the id exists only after the build).</summary>
        public void AssignBuildCost(StructureRef structure, long amount)
        {
            if (amount == 0)
            {
                return;
            }

            Today.TotalsOf(structure).BuildCost += amount;
            ThisMonth.TotalsOf(structure).BuildCost += amount;
            Season.TotalsOf(structure).BuildCost += amount;
        }

        /// <summary>
        /// Runs at the game day change, before anything else books on the new day: shares the day's lift-pass income
        /// over the lifts, stores yesterday's closing balance, rolls today, the month on the 1st and the season year on
        /// 1 November (keeping its months as history).
        /// </summary>
        /// <param name="newDate">The new game date.</param>
        /// <param name="closingBalance">The balance at the end of the ended day.</param>
        /// <param name="riseOfLift">The vertical rise of a lift in whole metres.</param>
        public void OnDayChanged(DateTime newDate, long closingBalance, Func<int, int> riseOfLift)
        {
            newDate = newDate.Date;
            var old = Date;
            ShareLiftPasses(riseOfLift);

            var day = DayOfSeasonOf(old);
            if (day >= 0 && day < MaxDays)
            {
                ClosingBalances[day] = closingBalance;
            }

            Today.Clear();
            RidesToday.Clear();

            if (SeasonStartYearOf(newDate) != SeasonStartYearOf(old))
            {
                RollSeason(SeasonStartYearOf(old));
            }

            if (newDate.Month != old.Month || newDate.Year != old.Year)
            {
                ThisMonth.Clear();
            }

            _date = newDate;
            DayChanged?.Invoke();
        }

        private void RollSeason(int endedStartYear)
        {
            var ended = new SeasonHistory { StartYear = endedStartYear };
            Array.Copy(MonthIncome, ended.Income, 12);
            Array.Copy(MonthExpenses, ended.Expenses, 12);
            History.Add(ended);
            Season.Clear();
            Array.Clear(MonthIncome, 0, 12);
            Array.Clear(MonthExpenses, 0, 12);
            Array.Fill(ClosingBalances, NoBalance);
        }

        /// <summary>Shares today's Lift passes income over the lifts by rides × rise; the sum is exact (design §4).</summary>
        private void ShareLiftPasses(Func<int, int> riseOfLift)
        {
            LastShares.Clear();
            var income = Today.Of(FinanceCategory.LiftPasses);
            if (income <= 0 || RidesToday.Count == 0)
            {
                return;
            }

            long totalWeight = 0;
            var weights = new SortedDictionary<int, long>();
            foreach (var pair in RidesToday)
            {
                var rise = Math.Max(0, riseOfLift?.Invoke(pair.Key) ?? 0);
                var w = (long)pair.Value * rise;
                if (w > 0)
                {
                    weights[pair.Key] = w;
                    totalWeight += w;
                }
            }

            if (totalWeight == 0)
            {
                return;
            }

            long given = 0;
            var best = -1;
            long bestWeight = -1;
            foreach (var pair in weights)
            {
                var share = (long)((decimal)income * pair.Value / totalWeight);
                LastShares[pair.Key] = share;
                given += share;
                if (pair.Value > bestWeight)
                {
                    bestWeight = pair.Value;
                    best = pair.Key;
                }
            }

            LastShares[best] += income - given;
            foreach (var pair in LastShares)
            {
                var structure = new StructureRef(StructureKind.Lift, pair.Key);
                Today.TotalsOf(structure).Income += pair.Value;
                ThisMonth.TotalsOf(structure).Income += pair.Value;
                Season.TotalsOf(structure).Income += pair.Value;
            }
        }

        private void OnBooked(FinanceBooking booking)
        {
            var amount = booking.CategoryAmount;
            Today.Add(booking.Category, amount, booking.Structure);
            ThisMonth.Add(booking.Category, amount, booking.Structure);
            Season.Add(booking.Category, amount, booking.Structure);
            var month = MonthIndexOf(Date);
            if (FinanceCategories.IsFinancing(booking.Category))
            {
                return;
            }

            if (FinanceCategories.IsIncome(booking.Category))
            {
                MonthIncome[month] += amount;
            }
            else
            {
                MonthExpenses[month] += amount;
            }
        }

        /// <summary>Forgets everything and starts on the current game date (a new game, a load without records).</summary>
        public void Clear()
        {
            Today.Clear();
            ThisMonth.Clear();
            Season.Clear();
            Array.Clear(MonthIncome, 0, 12);
            Array.Clear(MonthExpenses, 0, 12);
            Array.Fill(ClosingBalances, NoBalance);
            History.Clear();
            RidesToday.Clear();
            LastShares.Clear();
            _date = null;
        }

        /// <summary>Sets the game date the records are on (a restored save).</summary>
        internal void SetDate(DateTime date) => _date = date.Date;
    }
}
