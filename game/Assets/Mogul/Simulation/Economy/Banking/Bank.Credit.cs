using System.Collections.Generic;
using Mogul.Simulation.Economy.Finance;

namespace Mogul.Simulation.Economy.Banking
{
    public sealed partial class Bank
    {
        /// <summary>The most complete months the profit term of the credit limit averages.</summary>
        public const int ProfitMonths = 3;

        /// <summary>The credit limit now: what a voluntary loan may be at most. Recomputed on every call.</summary>
        public long CreditLimitTaler => CreditLimit.Compute(Collateral.TotalTaler, LastMonthlyResults(), OwedTaler, Tuning);

        /// <summary>The bank ceiling: the most principal owed a rescue loan may lead to.</summary>
        public long CeilingTaler => CreditLimit.Ceiling(Collateral.TotalTaler, Tuning);

        /// <summary>
        /// The results (income − expenses) of up to the last <see cref="ProfitMonths"/> complete months, newest first,
        /// from the finance records' monthly results; only months the game has run through (<see cref="CompleteMonths"/>).
        /// </summary>
        public List<long> LastMonthlyResults()
        {
            var results = new List<long>();
            var month = FinanceRecords.MonthIndexOf(_records.Date);
            var wanted = System.Math.Min(ProfitMonths, CompleteMonths);
            for (var k = 1; k <= wanted; k++)
            {
                var i = month - k;
                if (i >= 0)
                {
                    results.Add(_records.MonthIncome[i] - _records.MonthExpenses[i]);
                }
                else if (_records.History.Count > 0)
                {
                    var last = _records.History[_records.History.Count - 1];
                    results.Add(last.Income[12 + i] - last.Expenses[12 + i]);
                }
            }

            return results;
        }
    }
}
