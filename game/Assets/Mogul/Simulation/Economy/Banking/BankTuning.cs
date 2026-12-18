using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Economy.Banking
{
    /// <summary>
    /// The bank numbers of the balance file (<c>bank</c>, game-play-bank-loans design §8): credit limit, loan terms and
    /// rates, overdraft, rescue and administration loans and the debt-rule day counts. Rates are basis points (500 = 5 %).
    /// </summary>
    public sealed class BankTuning
    {
        public BankTuning(long starterCreditTaler, double collateralShare, double profitMultiple, long amountStepTaler, int maxVoluntaryLoans,
            IDictionary<int, int> termRatesBp, int earlyRepaymentFeeBp, int overdraftRateBp, int rescueExtraBp, int rescueTermSeasons,
            long rescueTopUpTaler, int administrationRateBp, int administrationTermSeasons, int forcedLoanDay, int secondWarningDay,
            int bankruptcyWarningDays, int finalWarningDaysLeft, long creditRoundingTaler)
        {
            StarterCreditTaler = starterCreditTaler;
            CollateralShare = collateralShare;
            ProfitMultiple = profitMultiple;
            AmountStepTaler = amountStepTaler;
            MaxVoluntaryLoans = maxVoluntaryLoans;
            TermRatesBp = new SortedDictionary<int, int>(termRatesBp ?? throw new ArgumentNullException(nameof(termRatesBp)));
            EarlyRepaymentFeeBp = earlyRepaymentFeeBp;
            OverdraftRateBp = overdraftRateBp;
            RescueExtraBp = rescueExtraBp;
            RescueTermSeasons = rescueTermSeasons;
            RescueTopUpTaler = rescueTopUpTaler;
            AdministrationRateBp = administrationRateBp;
            AdministrationTermSeasons = administrationTermSeasons;
            ForcedLoanDay = forcedLoanDay;
            SecondWarningDay = secondWarningDay;
            BankruptcyWarningDays = bankruptcyWarningDays;
            FinalWarningDaysLeft = finalWarningDaysLeft;
            CreditRoundingTaler = creditRoundingTaler;
        }

        /// <summary>The design defaults (tests, and a session made without a balance file).</summary>
        public static BankTuning Default { get; } = new BankTuning(500_000, 0.5, 6, 50_000, 3,
            new Dictionary<int, int> { [1] = 500, [2] = 550, [3] = 600, [5] = 700 }, 0, 1800, 600, 2, 100_000, 1500, 5, 30, 20, 30, 10, 10_000);

        public long StarterCreditTaler { get; }

        public double CollateralShare { get; }

        public double ProfitMultiple { get; }

        /// <summary>Loan amounts are multiples of this, from one step up.</summary>
        public long AmountStepTaler { get; }

        public int MaxVoluntaryLoans { get; }

        /// <summary>The yearly rate in basis points per term in seasons (12 monthly payments each), shortest term first.</summary>
        public SortedDictionary<int, int> TermRatesBp { get; }

        public int EarlyRepaymentFeeBp { get; }

        public int OverdraftRateBp { get; }

        public int RescueExtraBp { get; }

        public int RescueTermSeasons { get; }

        public long RescueTopUpTaler { get; }

        public int AdministrationRateBp { get; }

        public int AdministrationTermSeasons { get; }

        /// <summary>The count of days below zero at which the bank forces a rescue loan.</summary>
        public int ForcedLoanDay { get; }

        /// <summary>The count at which the second debt warning comes.</summary>
        public int SecondWarningDay { get; }

        public int BankruptcyWarningDays { get; }

        /// <summary>The days left of a bankruptcy warning at which the final warning comes.</summary>
        public int FinalWarningDaysLeft { get; }

        /// <summary>The credit limit is rounded down, and a rescue loan up, to a multiple of this.</summary>
        public long CreditRoundingTaler { get; }

        /// <summary>The yearly rate of a term; false when the term is not offered.</summary>
        public bool TryGetRate(int termSeasons, out int rateBp) => TermRatesBp.TryGetValue(termSeasons, out rateBp);

        /// <summary>The rescue loan's yearly rate: its term's rate plus the extra points.</summary>
        public int RescueRateBp => (TermRatesBp.TryGetValue(RescueTermSeasons, out var r) ? r : 0) + RescueExtraBp;

        /// <summary>The problems of these numbers for the balance-file check; empty when valid.</summary>
        public IEnumerable<string> Problems()
        {
            if (StarterCreditTaler < 0) yield return "bank.starterCreditTaler must not be negative.";
            if (CollateralShare < 0 || CollateralShare > 1) yield return "bank.collateralShare must lie from 0 to 1.";
            if (ProfitMultiple < 0) yield return "bank.profitMultiple must not be negative.";
            if (AmountStepTaler <= 0) yield return "bank.amountStepTaler must be above 0.";
            if (MaxVoluntaryLoans < 1) yield return "bank.maxVoluntaryLoans must be at least 1.";
            if (TermRatesBp.Count == 0) yield return "bank.termRatesBp must name at least one term.";
            foreach (var pair in TermRatesBp)
            {
                if (pair.Key < 1 || pair.Value < 0) yield return $"bank.termRatesBp['{pair.Key}'] needs a term of at least 1 season and a rate of at least 0.";
            }

            if (EarlyRepaymentFeeBp < 0 || OverdraftRateBp < 0 || RescueExtraBp < 0 || AdministrationRateBp < 0)
                yield return "bank: rates and fees must not be negative.";
            if (!TermRatesBp.ContainsKey(RescueTermSeasons)) yield return "bank.rescueTermSeasons must be one of the terms in bank.termRatesBp.";
            if (CreditRoundingTaler <= 0) yield return "bank.creditRoundingTaler must be above 0.";
            if (RescueTopUpTaler < 0) yield return "bank.rescueTopUpTaler must not be negative.";
            if (AdministrationTermSeasons < 1) yield return "bank.administrationTermSeasons must be at least 1.";
            if (ForcedLoanDay < 2 || SecondWarningDay < 2 || SecondWarningDay >= ForcedLoanDay)
                yield return "bank: secondWarningDay must lie from 2 to below forcedLoanDay.";
            if (BankruptcyWarningDays < 1 || FinalWarningDaysLeft < 1 || FinalWarningDaysLeft >= BankruptcyWarningDays)
                yield return "bank: finalWarningDaysLeft must lie from 1 to below bankruptcyWarningDays.";
        }
    }
}
