using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// The finance records (format 24, game-play-finance-panel design §6): period totals, structure totals, closing
    /// balances, monthly results and history, today's rides per lift and the running-cost remainders per part. Older saves
    /// migrate to none: empty records on the save's season year (see <see cref="FinanceSaving"/>).
    /// </summary>
    public sealed class FinanceSnapshot
    {
        /// <summary>The game date the records are on, yyyy-MM-dd; empty: the date of the loaded calendar.</summary>
        public string Date = "";

        public FinancePeriodSnapshot Today = new FinancePeriodSnapshot();
        public FinancePeriodSnapshot ThisMonth = new FinancePeriodSnapshot();
        public FinancePeriodSnapshot Season = new FinancePeriodSnapshot();

        /// <summary>Income and expenses of each month of the season year, November first.</summary>
        public long[] MonthIncome = new long[12];
        public long[] MonthExpenses = new long[12];

        /// <summary>The closing balance of each day of the season year; <see cref="FinanceRecords.NoBalance"/> where not recorded.</summary>
        public long[] ClosingBalances = new long[0];

        public List<SeasonHistorySnapshot> History = new List<SeasonHistorySnapshot>();

        /// <summary>The rides each lift gave today.</summary>
        public List<LiftRidesSnapshot> RidesToday = new List<LiftRidesSnapshot>();

        /// <summary>The accrued running-cost remainder of every part (structure and category).</summary>
        public List<RunningCostRemainderSnapshot> RunningCostRemainders = new List<RunningCostRemainderSnapshot>();
    }

    public sealed class FinancePeriodSnapshot
    {
        /// <summary>Per finance category, in enum order.</summary>
        public long[] ByCategory = new long[0];

        public List<StructureTotalsSnapshot> Structures = new List<StructureTotalsSnapshot>();
    }

    public sealed class StructureTotalsSnapshot
    {
        public int Kind;
        public int Id;
        public long Income;
        public long RunningCosts;
        public long BuildCost;
    }

    public sealed class SeasonHistorySnapshot
    {
        public int StartYear;
        public long[] Income = new long[12];
        public long[] Expenses = new long[12];
    }

    public sealed class LiftRidesSnapshot
    {
        public int LiftId;
        public int Rides;
    }

    public sealed class RunningCostRemainderSnapshot
    {
        /// <summary>The structure kind, or -1 for a resort-wide part.</summary>
        public int Kind = -1;
        public int Id;
        public int Category;
        public double Taler;
    }

    /// <summary>Takes and restores the finance records and the running-cost remainders as a <see cref="FinanceSnapshot"/>.</summary>
    public static class FinanceSaving
    {
        public static FinanceSnapshot Capture(FinanceRecords records, RunningCosts runningCosts)
        {
            var s = new FinanceSnapshot
            {
                Date = records.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Today = Capture(records.Today),
                ThisMonth = Capture(records.ThisMonth),
                Season = Capture(records.Season),
                MonthIncome = (long[])records.MonthIncome.Clone(),
                MonthExpenses = (long[])records.MonthExpenses.Clone(),
                ClosingBalances = (long[])records.ClosingBalances.Clone(),
            };
            foreach (var h in records.History)
            {
                s.History.Add(new SeasonHistorySnapshot { StartYear = h.StartYear, Income = (long[])h.Income.Clone(), Expenses = (long[])h.Expenses.Clone() });
            }

            foreach (var r in records.RidesToday)
            {
                s.RidesToday.Add(new LiftRidesSnapshot { LiftId = r.Key, Rides = r.Value });
            }

            foreach (var r in runningCosts.Remainders())
            {
                s.RunningCostRemainders.Add(new RunningCostRemainderSnapshot
                {
                    Kind = r.Structure.HasValue ? (int)r.Structure.Value.Kind : -1,
                    Id = r.Structure?.Id ?? 0,
                    Category = (int)r.Category,
                    Taler = r.AccruedTaler,
                });
            }

            return s;
        }

        /// <summary>Restores the records; a null snapshot (a save from before format 24) leaves empty records on the loaded calendar's date.</summary>
        public static void Restore(FinanceRecords records, FinanceSnapshot s, DateTime calendarDate)
        {
            records.Clear();
            if (s == null)
            {
                records.SetDate(calendarDate);
                return;
            }

            records.SetDate(DateTime.TryParseExact(s.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : calendarDate);
            Restore(records.Today, s.Today);
            Restore(records.ThisMonth, s.ThisMonth);
            Restore(records.Season, s.Season);
            Copy(s.MonthIncome, records.MonthIncome);
            Copy(s.MonthExpenses, records.MonthExpenses);
            Copy(s.ClosingBalances, records.ClosingBalances);
            foreach (var h in s.History)
            {
                var item = new SeasonHistory { StartYear = h.StartYear };
                Copy(h.Income, item.Income);
                Copy(h.Expenses, item.Expenses);
                records.History.Add(item);
            }

            foreach (var r in s.RidesToday)
            {
                records.RidesToday[r.LiftId] = r.Rides;
            }
        }

        private static FinancePeriodSnapshot Capture(PeriodTotals p)
        {
            var s = new FinancePeriodSnapshot { ByCategory = (long[])p.ByCategory.Clone() };
            foreach (var pair in p.Structures)
            {
                s.Structures.Add(new StructureTotalsSnapshot
                {
                    Kind = (int)pair.Key.Kind,
                    Id = pair.Key.Id,
                    Income = pair.Value.Income,
                    RunningCosts = pair.Value.RunningCosts,
                    BuildCost = pair.Value.BuildCost,
                });
            }

            return s;
        }

        private static void Restore(PeriodTotals p, FinancePeriodSnapshot s)
        {
            if (s == null)
            {
                return;
            }

            Copy(s.ByCategory, p.ByCategory);
            foreach (var t in s.Structures)
            {
                var totals = p.TotalsOf(new StructureRef((StructureKind)t.Kind, t.Id));
                totals.Income = t.Income;
                totals.RunningCosts = t.RunningCosts;
                totals.BuildCost = t.BuildCost;
            }
        }

        private static void Copy(long[] from, long[] to)
        {
            if (from != null)
            {
                Array.Copy(from, to, Math.Min(from.Length, to.Length));
            }
        }

        /// <summary>The remainders of a snapshot as <see cref="RunningCostRemainder"/>s, or null when it has none (an older save).</summary>
        public static List<RunningCostRemainder> RemaindersOf(FinanceSnapshot s)
        {
            if (s == null)
            {
                return null;
            }

            var list = new List<RunningCostRemainder>(s.RunningCostRemainders.Count);
            foreach (var r in s.RunningCostRemainders)
            {
                list.Add(new RunningCostRemainder(r.Kind < 0 ? (StructureRef?)null : new StructureRef((StructureKind)r.Kind, r.Id), (FinanceCategory)r.Category, r.Taler));
            }

            return list;
        }
    }
}
