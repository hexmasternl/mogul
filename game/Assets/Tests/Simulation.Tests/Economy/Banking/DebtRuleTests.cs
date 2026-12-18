using System;
using System.Linq;
using Mogul.Simulation.Economy.Banking;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Views;
using NUnit.Framework;

namespace Mogul.Tests.Economy.Banking
{
    /// <summary>Overdraft interest, days below zero, warnings, rescue, bankruptcy warning and administration (debt-rules spec; tasks 4.1-4.4).</summary>
    public sealed class DebtRuleTests
    {
        private static readonly DateTime Start = new DateTime(2027, 2, 2);

        [Test]
        public void ADayBelowZero()
        {
            var f = new BankFixture(-250_000, Start);
            f.NextDay();
            Assert.AreEqual(123, f.Records.Today.Of(FinanceCategory.Loans));
            Assert.AreEqual(-250_123, f.Ledger.BalanceTaler);
        }

        [Test]
        public void PositiveDay()
        {
            var f = new BankFixture(10, Start);
            f.NextDay();
            Assert.AreEqual(0, f.Records.Today.Of(FinanceCategory.Loans));
            Assert.AreEqual(10, f.Ledger.BalanceTaler);
        }

        [Test]
        public void Counting()
        {
            var f = new BankFixture(-1_000, Start);
            f.Days(3);
            Assert.AreEqual(3, f.Bank.NegativeDays);
        }

        [Test]
        public void Reset()
        {
            var f = new BankFixture(-1_000, Start);
            f.Days(12);
            Assert.AreEqual(12, f.Bank.NegativeDays);
            f.Ledger.Set(5_000);
            f.NextDay();
            Assert.AreEqual(0, f.Bank.NegativeDays);
        }

        [Test]
        public void FirstNegativeDay()
        {
            var f = new BankFixture(-1_000, Start);
            f.NextDay();
            Assert.AreEqual(1, f.Raised.Count);
            Assert.AreEqual(NotificationSeverity.Warning, f.Raised[0].Severity);
            Assert.AreEqual(Bank.NegativeTitle, f.Raised[0].Title);
            Assert.AreEqual(Bank.OpenBankLabel, f.Raised[0].ActionLabel);
            Assert.AreEqual(NotificationActions.OpenBank, f.Raised[0].ActionId);
            f.Days(2);
            Assert.AreEqual(1, f.Raised.Count, "once per episode");
        }

        [Test]
        public void TenDaysLeft()
        {
            var f = new BankFixture(-1_000, Start);
            f.Days(19);
            Assert.AreEqual(1, f.Raised.Count);
            f.NextDay();
            Assert.AreEqual(20, f.Bank.NegativeDays);
            Assert.AreEqual(2, f.Raised.Count);
            Assert.AreEqual(NotificationSeverity.Warning, f.Raised[1].Severity);
            StringAssert.Contains("force a loan in 10 days", f.Raised[1].Title);
            Assert.AreEqual(NotificationActions.OpenBank, f.Raised[1].ActionId);
        }

        [Test]
        public void RescueOnDay30()
        {
            var f = new BankFixture(1_340_000, Start, BankFixture.NoOverdraft());
            f.Build(1_000_000);
            f.Ledger.Set(-340_000);
            f.Days(29);
            Assert.AreEqual(0, f.Bank.Loans.Count);
            f.NextDay();
            Assert.AreEqual(1, f.Bank.Loans.Count);
            var loan = f.Bank.Loans[0];
            Assert.AreEqual(LoanKind.Rescue, loan.Kind);
            Assert.AreEqual(440_000, loan.AmountTaler);
            Assert.AreEqual(1150, loan.RateBp);
            Assert.AreEqual(24, loan.PaymentsTotal);
            Assert.AreEqual(100_000, f.Ledger.BalanceTaler);
            Assert.AreEqual(0, f.Bank.NegativeDays);
            Assert.AreEqual(NotificationSeverity.Urgent, f.Raised.Last().Severity);
            Assert.AreEqual(Bank.RescueTitle, f.Raised.Last().Title);
            Assert.AreEqual(NotificationActions.OpenBank, f.Raised.Last().ActionId);
        }

        [Test]
        public void RescueWithDefaultOverdraft_CoversTheShortfallAfterInterest()
        {
            var f = new BankFixture(1_340_000, Start);
            f.Build(1_000_000);
            f.Ledger.Set(-340_000);
            f.Days(30);
            Assert.AreEqual(LoanKind.Rescue, f.Bank.Loans[0].Kind);
            Assert.GreaterOrEqual(f.Ledger.BalanceTaler, 100_000);
            Assert.Less(f.Ledger.BalanceTaler, 110_000);
            Assert.AreEqual(0, f.Bank.Loans[0].AmountTaler % 10_000);
        }

        [Test]
        public void RescueLoansIgnoreTheVoluntaryLimit()
        {
            var f = new BankFixture(5_000_000, Start, BankFixture.NoOverdraft());
            f.Build(1_000_000);
            for (var i = 0; i < 3; i++)
            {
                f.Bank.RestoreLoan(new Loan(i + 1, LoanKind.Voluntary, 350_000, 500, 12, Annuity.Payment(350_000, 500, 12), Start));
            }

            Assert.AreEqual(0, f.Bank.CreditLimitTaler);
            f.Ledger.Set(-100_000);
            f.Days(30);
            Assert.AreEqual(4, f.Bank.Loans.Count);
            Assert.AreEqual(LoanKind.Rescue, f.Bank.Loans[3].Kind);
        }

        private static BankFixture Overdrawn(long owed, long collateral, long balance)
        {
            var f = new BankFixture(collateral + 1, Start, BankFixture.NoOverdraft());
            f.Build(collateral);
            f.Bank.RestoreLoan(new Loan(1, LoanKind.Voluntary, owed, 500, 60, Annuity.Payment(owed, 500, 60), Start));
            f.Ledger.Set(balance);
            return f;
        }

        [Test]
        public void NoRescuePossible()
        {
            var f = Overdrawn(600_000, 300_000, -900_000);
            f.Days(30);
            Assert.AreEqual(1, f.Bank.Loans.Count);
            Assert.AreEqual(DebtStatus.BankruptcyWarning, f.Bank.Status);
            Assert.AreEqual(30, f.Bank.WarningDaysLeft);
            Assert.AreEqual(NotificationSeverity.Urgent, f.Raised.Last().Severity);
            StringAssert.StartsWith(Bank.BankruptcyTitle, f.Raised.Last().Title);
            Assert.AreEqual(BankRefusal.BankruptcyWarning, f.Bank.CanBorrow().Refusal);
        }

        [Test]
        public void RecoveredInTime()
        {
            var f = Overdrawn(600_000, 300_000, -900_000);
            f.Days(30 + 18);
            Assert.AreEqual(12, f.Bank.WarningDaysLeft);
            f.Ledger.Set(20_000);
            f.NextDay();
            Assert.AreEqual(DebtStatus.Normal, f.Bank.Status);
            Assert.AreEqual(NotificationSeverity.Info, f.Raised.Last().Severity);
            Assert.AreEqual(Bank.RecoveredTitle, f.Raised.Last().Title);
        }

        [Test]
        public void FinalWarningWithTenDaysLeft()
        {
            var f = Overdrawn(600_000, 300_000, -900_000);
            f.Days(30 + 20);
            Assert.AreEqual(10, f.Bank.WarningDaysLeft);
            Assert.AreEqual(NotificationSeverity.Urgent, f.Raised.Last().Severity);
            StringAssert.Contains("10 days left", f.Raised.Last().Title);
        }

        [Test]
        public void Administration()
        {
            var f = Overdrawn(600_000, 300_000, -900_000);
            f.Days(30 + 29);
            Assert.AreEqual(1, f.Bank.WarningDaysLeft);
            f.Ledger.Set(-700_000);
            var owed = f.Bank.OwedTaler; // Tl 600,000 less the principal of the payments on 1 March and 1 April
            f.NextDay();
            Assert.AreEqual(1, f.Bank.Loans.Count);
            var loan = f.Bank.Loans[0];
            Assert.AreEqual(LoanKind.Administration, loan.Kind);
            Assert.AreEqual(owed + 700_000, loan.AmountTaler);
            Assert.AreEqual(1500, loan.RateBp);
            Assert.AreEqual(60, loan.PaymentsTotal);
            Assert.AreEqual(0, f.Ledger.BalanceTaler);
            Assert.AreEqual(DebtStatus.Administration, f.Bank.Status);
            Assert.AreEqual(Bank.AdministrationTitle, f.Raised.Last().Title);
            f.Days(3);
            Assert.AreEqual(0, f.Bank.NegativeDays, "the game keeps running");
        }

        [Test]
        public void NoNewLoansInAdministration()
        {
            var f = new BankFixture(100_000, Start);
            f.Bank.RestoreLoan(new Loan(1, LoanKind.Administration, 50_000, 1500, 60, Annuity.Payment(50_000, 1500, 60), Start));
            var result = f.Bank.TakeLoan(50_000, 1);
            Assert.AreEqual(BankRefusal.InAdministration, result.Refusal);
            Assert.AreEqual(Bank.AdministrationReason, result.Reason);
        }

        [Test]
        public void LeavingAdministration()
        {
            var f = new BankFixture(10_000_000, new DateTime(2027, 1, 31));
            f.Bank.RestoreLoan(new Loan(1, LoanKind.Administration, 1_300_000, 1500, 60, Annuity.Payment(1_300_000, 1500, 60), Start.AddYears(-5),
                20_000, 1));
            f.NextDay();
            Assert.AreEqual(0, f.Bank.Loans.Count);
            Assert.AreEqual(DebtStatus.Normal, f.Bank.Status);
            Assert.AreEqual(NotificationSeverity.Info, f.Raised.Last().Severity);
            Assert.AreEqual(Bank.FreeTitle, f.Raised.Last().Title);
        }
    }
}
