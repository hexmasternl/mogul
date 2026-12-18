using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.Banking;
using Mogul.Simulation.Economy.Finance;
using NUnit.Framework;

namespace Mogul.Tests.Economy.Banking
{
    /// <summary>Payments on the 1st and early repayment (bank-loans spec; game-play-bank-loans tasks 3.2, 3.3).</summary>
    public sealed class LoanPaymentTests
    {
        private static BankFixture WithLoan(DateTime date, long balance = 1_000_000)
        {
            var f = new BankFixture(balance, date);
            f.Bank.RestoreLoan(new Loan(1, LoanKind.Voluntary, 1_200_000, 500, 12, Annuity.Payment(1_200_000, 500, 12), date));
            return f;
        }

        [Test]
        public void PaidOnThe1st()
        {
            var f = WithLoan(new DateTime(2027, 1, 14));
            f.Days(16); // to 30 January
            Assert.AreEqual(12, f.Bank.Loans[0].PaymentsLeft);
            f.Days(1); // 31 January
            Assert.AreEqual(12, f.Bank.Loans[0].PaymentsLeft);
            f.NextDay(); // 31 January → 1 February
            Assert.AreEqual(2, f.Date.Month);
            Assert.AreEqual(11, f.Bank.Loans[0].PaymentsLeft);
            Assert.AreEqual(5_000, f.Records.ThisMonth.Of(FinanceCategory.Loans));
            Assert.AreEqual(1_102_271, f.Bank.Loans[0].RemainingTaler);
        }

        [Test]
        public void OffSeason()
        {
            var f = WithLoan(new DateTime(2027, 6, 30));
            f.NextDay();
            Assert.AreEqual(7, f.Date.Month);
            Assert.AreEqual(11, f.Bank.Loans[0].PaymentsLeft);
        }

        [Test]
        public void NotTakenOnTheDayItWasPaidOut()
        {
            var f = WithLoan(new DateTime(2027, 7, 1));
            f.NextDay();
            Assert.AreEqual(12, f.Bank.Loans[0].PaymentsLeft);
        }

        [Test]
        public void PaymentOverdraws()
        {
            var f = WithLoan(new DateTime(2027, 1, 31), 40_000);
            f.NextDay();
            Assert.AreEqual(-62_729, f.Ledger.BalanceTaler);
        }

        [Test]
        public void LastPayment()
        {
            var f = WithLoan(new DateTime(2027, 1, 14), 10_000_000); // enough money: no day below zero
            long interest = 0;
            f.Ledger.Booked += b =>
            {
                if (b.Category == FinanceCategory.Loans)
                {
                    interest -= b.Amount;
                }
            };
            while (f.Bank.Loans.Count > 0 && f.Date < new DateTime(2028, 3, 1))
            {
                f.NextDay();
            }

            Assert.AreEqual(new DateTime(2028, 1, 1), f.Date, "the twelfth payment on 1 January");
            Assert.AreEqual(0, f.Bank.Loans.Count);
            Assert.AreEqual(0, f.Bank.OwedTaler);
            Assert.AreEqual(32_747, interest);
        }

        [Test]
        public void AMonthlyPayment()
        {
            var f = WithLoan(new DateTime(2027, 1, 31));
            var booked = new List<FinanceBooking>();
            f.Ledger.Booked += booked.Add;
            f.NextDay();
            Assert.AreEqual(2, booked.Count);
            Assert.AreEqual(FinanceCategory.Loans, booked[0].Category);
            Assert.AreEqual(-5_000, booked[0].Amount);
            Assert.AreEqual(FinanceCategory.LoanRepaid, booked[1].Category);
            Assert.AreEqual(-97_729, booked[1].Amount);
            Assert.IsFalse(booked[0].Structure.HasValue);
            Assert.IsFalse(booked[1].Structure.HasValue);
        }

        [Test]
        public void RepayEarly()
        {
            var f = WithLoan(new DateTime(2027, 1, 31));
            f.NextDay();
            f.Ledger.Set(1_500_000);
            var result = f.Bank.Repay(1);
            Assert.IsTrue(result.IsOk, result.ToString());
            Assert.AreEqual(397_729, f.Ledger.BalanceTaler);
            Assert.AreEqual(0, f.Bank.Loans.Count);
            Assert.AreEqual(1_102_271 + 97_729, f.Records.ThisMonth.Of(FinanceCategory.LoanRepaid));
            f.Days(40);
            Assert.AreEqual(397_729, f.Ledger.BalanceTaler, "no further payments");
        }

        [Test]
        public void RepayNotEnoughMoney()
        {
            var f = WithLoan(new DateTime(2027, 1, 31));
            f.NextDay();
            f.Ledger.Set(500_000);
            var result = f.Bank.Repay(1);
            Assert.AreEqual(BankRefusal.NotEnoughMoney, result.Refusal);
            Assert.AreEqual("Tl 1,102,271 is needed.", result.Reason);
            Assert.AreEqual(500_000, f.Ledger.BalanceTaler);
            Assert.AreEqual(1, f.Bank.Loans.Count);
        }

        [Test]
        public void RepayFee_IsBookedAsLoans()
        {
            var d = BankTuning.Default;
            var tuning = new BankTuning(d.StarterCreditTaler, d.CollateralShare, d.ProfitMultiple, d.AmountStepTaler, d.MaxVoluntaryLoans, d.TermRatesBp,
                100, d.OverdraftRateBp, d.RescueExtraBp, d.RescueTermSeasons, d.RescueTopUpTaler, d.AdministrationRateBp, d.AdministrationTermSeasons,
                d.ForcedLoanDay, d.SecondWarningDay, d.BankruptcyWarningDays, d.FinalWarningDaysLeft, d.CreditRoundingTaler);
            var f = new BankFixture(2_000_000, new DateTime(2027, 1, 10), tuning);
            f.Bank.TakeLoan(100_000, 1);
            Assert.AreEqual(101_000, f.Bank.RepaymentCostTaler(f.Bank.Loans[0]));
            Assert.IsTrue(f.Bank.Repay(f.Bank.Loans[0].Id).IsOk);
            Assert.AreEqual(1_000, f.Records.Today.Of(FinanceCategory.Loans));
        }
    }
}
