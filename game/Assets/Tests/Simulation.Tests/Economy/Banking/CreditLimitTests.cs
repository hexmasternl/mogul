using System;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Banking;
using Mogul.Simulation.Economy.Finance;
using NUnit.Framework;

namespace Mogul.Tests.Economy.Banking
{
    /// <summary>The credit limit (bank-loans "Credit limit", "Bank tuning in the balance file"; game-play-bank-loans 2.1, 2.4).</summary>
    public sealed class CreditLimitTests
    {
        private static readonly BankTuning Tuning = BankTuning.Default;

        [Test]
        public void NewGame()
        {
            Assert.AreEqual(500_000, CreditLimit.Compute(0, Array.Empty<long>(), 0, Tuning));
            var ledger = new Ledger(1_000_000);
            var bank = new Bank(ledger, new FinanceRecords(ledger, () => new DateTime(2026, 12, 1)), Tuning);
            Assert.AreEqual(500_000, bank.CreditLimitTaler);
        }

        [Test]
        public void GrownResort() =>
            Assert.AreEqual(1_500_000, CreditLimit.Compute(2_000_000, new long[] { 50_000, 50_000, 50_000 }, 300_000, Tuning));

        [Test]
        public void LossesDoNotCountAgainstTheLimit() =>
            Assert.AreEqual(1_000_000, CreditLimit.Compute(1_000_000, new long[] { -20_000, -20_000, -20_000 }, 0, Tuning));

        [Test]
        public void RoundedDown_AndNeverBelowZero()
        {
            Assert.AreEqual(500_000, CreditLimit.Compute(19_999, Array.Empty<long>(), 0, Tuning));
            Assert.AreEqual(0, CreditLimit.Compute(0, Array.Empty<long>(), 900_000, Tuning));
            Assert.AreEqual(1_500_000, CreditLimit.Ceiling(1_000_000, Tuning));
        }

        [Test]
        public void TunedStarterCredit()
        {
            var json = BalanceFileTests.Sample.Replace(@"""starterCreditTaler"": 500000", @"""starterCreditTaler"": 800000");
            var tuning = BalanceFile.Parse(json).Bank;
            var ledger = new Ledger(1_000_000);
            var bank = new Bank(ledger, new FinanceRecords(ledger, () => new DateTime(2026, 12, 1)), tuning);
            Assert.AreEqual(800_000, bank.CreditLimitTaler);
        }

        [Test]
        public void ProfitTerm_AveragesOnlyCompleteMonths()
        {
            var date = new DateTime(2027, 1, 15);
            var ledger = new Ledger(1_000_000);
            var records = new FinanceRecords(ledger, () => date);
            var bank = new Bank(ledger, records, Tuning);
            records.MonthIncome[1] = 60_000; // December
            records.MonthExpenses[1] = 20_000;
            Assert.IsEmpty(bank.LastMonthlyResults(), "no complete month yet");
            bank.CompleteMonths = 1;
            CollectionAssert.AreEqual(new long[] { 40_000 }, bank.LastMonthlyResults());
            Assert.AreEqual(740_000, bank.CreditLimitTaler);
        }
    }
}
