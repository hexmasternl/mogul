using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Banking;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Views;

namespace Mogul.Tests.Economy.Banking
{
    /// <summary>A ledger, finance records and a bank on a game date the test moves day by day (game-play-bank-loans tests).</summary>
    internal sealed class BankFixture
    {
        public DateTime Date;
        public readonly Ledger Ledger;
        public readonly FinanceRecords Records;
        public readonly Bank Bank;
        public readonly List<Notification> Raised = new List<Notification>();

        public BankFixture(long balance, DateTime date, BankTuning tuning = null)
        {
            Date = date;
            Ledger = new Ledger(balance);
            Records = new FinanceRecords(Ledger, () => Date);
            _ = Records.Date;
            Bank = new Bank(Ledger, Records, tuning ?? BankTuning.Default);
            Bank.Raised += Raised.Add;
        }

        /// <summary>Default tuning without overdraft interest, so a scenario's balance stays a round number.</summary>
        public static BankTuning NoOverdraft()
        {
            var d = BankTuning.Default;
            return new BankTuning(d.StarterCreditTaler, d.CollateralShare, d.ProfitMultiple, d.AmountStepTaler, d.MaxVoluntaryLoans, d.TermRatesBp,
                d.EarlyRepaymentFeeBp, 0, d.RescueExtraBp, d.RescueTermSeasons, d.RescueTopUpTaler, d.AdministrationRateBp, d.AdministrationTermSeasons,
                d.ForcedLoanDay, d.SecondWarningDay, d.BankruptcyWarningDays, d.FinalWarningDaysLeft, d.CreditRoundingTaler);
        }

        /// <summary>Books <paramref name="taler"/> of construction on a structure, which raises the collateral by as much.</summary>
        public void Build(long taler, int id = 1) => Ledger.Book(taler, FinanceCategory.Construction, new StructureRef(StructureKind.Lift, id));

        /// <summary>One game day change, as the session does it: the records first, then the bank.</summary>
        public void NextDay()
        {
            var closing = Ledger.BalanceTaler;
            Date = Date.AddDays(1);
            Records.OnDayChanged(Date, closing, _ => 100);
            Bank.OnDayChanged(Date, closing);
        }

        public void Days(int n)
        {
            for (var i = 0; i < n; i++)
            {
                NextDay();
            }
        }
    }
}
