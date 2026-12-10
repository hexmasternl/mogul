using System;
using Mogul.Simulation.Economy.Banking;
using Mogul.Simulation.Economy.Finance;
using NUnit.Framework;

namespace Mogul.Tests.Economy.Banking
{
    /// <summary>Annuity, taking, paying and repaying loans (bank-loans spec; game-play-bank-loans tasks 3.1-3.3).</summary>
    public sealed class LoanTests
    {
        private static readonly DateTime Jan14 = new DateTime(2027, 1, 14);

        [Test]
        public void PaymentOfAOneSeasonLoan()
        {
            Assert.AreEqual(102_729, Annuity.Payment(1_200_000, 500, 12));
            Assert.AreEqual(32_747, Annuity.TotalInterest(1_200_000, 500, 12));
        }

        [Test]
        public void FirstPaymentSplit()
        {
            var (interest, principal) = Annuity.Split(1_200_000, 102_729, 500, false);
            Assert.AreEqual(5_000, interest);
            Assert.AreEqual(97_729, principal);
            Assert.AreEqual(1_102_271, 1_200_000 - principal);
        }

        [Test]
        public void TakeALoan()
        {
            var f = new BankFixture(2_300_000, Jan14);
            f.Build(2_000_000);
            Assert.AreEqual(300_000, f.Ledger.BalanceTaler);
            Assert.AreEqual(1_500_000, f.Bank.CreditLimitTaler);
            var result = f.Bank.TakeLoan(1_200_000, 1);
            Assert.IsTrue(result.IsOk, result.ToString());
            Assert.AreEqual(1_500_000, f.Ledger.BalanceTaler);
            Assert.AreEqual(1, f.Bank.Loans.Count);
            var loan = f.Bank.Loans[0];
            Assert.AreEqual(LoanKind.Voluntary, loan.Kind);
            Assert.AreEqual(1_200_000, loan.AmountTaler);
            Assert.AreEqual(500, loan.RateBp);
            Assert.AreEqual(12, loan.PaymentsLeft);
            Assert.AreEqual(102_729, loan.MonthlyPaymentTaler);
            Assert.AreEqual(1_200_000, loan.RemainingTaler);
            Assert.AreEqual(300_000, f.Bank.CreditLimitTaler);
            Assert.AreEqual(1_200_000, f.Records.Today.Of(FinanceCategory.LoanReceived));
            Assert.AreEqual(-2_000_000, f.Records.Today.Result, "only the build counts; the loan is financing");
        }

        [Test]
        public void AboveTheLimit()
        {
            var f = new BankFixture(100_000, Jan14);
            Assert.AreEqual(500_000, f.Bank.CreditLimitTaler);
            var result = f.Bank.TakeLoan(550_000, 1);
            Assert.AreEqual(BankRefusal.AboveLimit, result.Refusal);
            Assert.AreEqual(100_000, f.Ledger.BalanceTaler);
            Assert.AreEqual(0, f.Bank.Loans.Count);
            Assert.AreEqual(BankRefusal.NotAStep, f.Bank.TakeLoan(70_000, 1).Refusal);
        }

        [Test]
        public void TooManyLoans()
        {
            var f = new BankFixture(100_000, Jan14);
            for (var i = 0; i < 3; i++)
            {
                Assert.IsTrue(f.Bank.TakeLoan(50_000, 1).IsOk);
            }

            var result = f.Bank.TakeLoan(50_000, 1);
            Assert.AreEqual(BankRefusal.TooManyLoans, result.Refusal);
            Assert.AreEqual("At most 3 loans can run at a time.", result.Reason);
            Assert.AreEqual(3, f.Bank.Loans.Count);
        }

        [Test]
        public void LongerTermCostsMore()
        {
            Assert.Greater(BankTuning.Default.TermRatesBp[5], BankTuning.Default.TermRatesBp[1]);
            CollectionAssert.AreEqual(new[] { 500, 550, 600, 700 }, BankTuning.Default.TermRatesBp.Values);
        }
    }
}
