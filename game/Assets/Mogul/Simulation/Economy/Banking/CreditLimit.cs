using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Economy.Banking
{
    /// <summary>The credit limit and the bank ceiling (bank-loans "Credit limit", design §6). Pure functions.</summary>
    public static class CreditLimit
    {
        /// <summary>The credit limit is rounded down to this.</summary>
        public const long RoundingTaler = 10_000;

        /// <summary>
        /// Starter credit + collateral share × collateral + profit multiple × the average of
        /// <paramref name="monthlyResults"/> when above zero, minus <paramref name="owedTaler"/>; rounded down to
        /// Tl 10,000 and never below zero.
        /// </summary>
        /// <param name="monthlyResults">The results of up to the last 3 complete months; empty when there is none.</param>
        public static long Compute(long collateralTaler, IReadOnlyList<long> monthlyResults, long owedTaler, BankTuning tuning)
        {
            if (tuning == null)
            {
                throw new ArgumentNullException(nameof(tuning));
            }

            decimal profit = 0;
            if (monthlyResults != null && monthlyResults.Count > 0)
            {
                decimal sum = 0;
                foreach (var r in monthlyResults)
                {
                    sum += r;
                }

                var average = sum / monthlyResults.Count;
                if (average > 0)
                {
                    profit = (decimal)tuning.ProfitMultiple * average;
                }
            }

            var raw = tuning.StarterCreditTaler + (decimal)tuning.CollateralShare * collateralTaler + profit - owedTaler;
            return raw <= 0 ? 0 : (long)Math.Floor(raw / RoundingTaler) * RoundingTaler;
        }

        /// <summary>The bank ceiling for rescue loans: starter credit plus collateral (no profit term, no owed term).</summary>
        public static long Ceiling(long collateralTaler, BankTuning tuning) =>
            (tuning ?? throw new ArgumentNullException(nameof(tuning))).StarterCreditTaler + collateralTaler;
    }
}
