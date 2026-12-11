using System.Collections.Generic;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Structures;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>Finance categories and the categorised ledger (game-play-finance-panel tasks 1.1, 1.2).</summary>
    public sealed class LedgerCategoryTests
    {
        [Test]
        public void EveryCategory_HasADisplayName_AndIsIncomeOrExpense()
        {
            Assert.AreEqual(FinanceCategories.Count, System.Enum.GetValues(typeof(FinanceCategory)).Length);
            foreach (var c in FinanceCategories.All)
            {
                Assert.IsFalse(string.IsNullOrEmpty(FinanceCategories.DisplayName(c)), c.ToString());
            }

            Assert.IsTrue(FinanceCategories.IsIncome(FinanceCategory.LiftPasses));
            Assert.IsTrue(FinanceCategories.IsIncome(FinanceCategory.OtherIncome));
            Assert.IsFalse(FinanceCategories.IsIncome(FinanceCategory.Construction));
            Assert.IsFalse(FinanceCategories.IsIncome(FinanceCategory.OtherExpenses));
            Assert.AreEqual("Land & permits", FinanceCategories.DisplayName(FinanceCategory.LandAndPermits));
        }

        /// <summary>finance-records "Every category is classified" (game-play-bank-loans 1.1).</summary>
        [Test]
        public void EveryCategory_IsExactlyOneOfIncomeExpenseOrFinancing()
        {
            foreach (var c in FinanceCategories.All)
            {
                var kinds = (FinanceCategories.IsIncome(c) ? 1 : 0) + (FinanceCategories.IsExpense(c) ? 1 : 0) + (FinanceCategories.IsFinancing(c) ? 1 : 0);
                Assert.AreEqual(1, kinds, c.ToString());
                Assert.IsFalse(string.IsNullOrEmpty(FinanceCategories.DisplayName(c)), c.ToString());
            }

            Assert.AreEqual(FinanceCategoryKind.Income, FinanceCategories.KindOf(FinanceCategory.LiftPasses));
            Assert.AreEqual(FinanceCategoryKind.Expense, FinanceCategories.KindOf(FinanceCategory.Construction));
            Assert.AreEqual(FinanceCategoryKind.Expense, FinanceCategories.KindOf(FinanceCategory.Loans));
            Assert.AreEqual(FinanceCategoryKind.Financing, FinanceCategories.KindOf(FinanceCategory.LoanReceived));
            Assert.AreEqual(FinanceCategoryKind.Financing, FinanceCategories.KindOf(FinanceCategory.LoanRepaid));
            Assert.AreEqual(14, (int)FinanceCategory.LoanReceived);
            Assert.AreEqual(15, (int)FinanceCategory.LoanRepaid);
            Assert.AreEqual("Loan received", FinanceCategories.DisplayName(FinanceCategory.LoanReceived));
        }

        [Test]
        public void Book_RaisesBookedWithCategoryAndSignedAmount()
        {
            var ledger = new Ledger(10_000);
            var booked = new List<FinanceBooking>();
            ledger.Booked += booked.Add;
            var lift = new StructureRef(StructureKind.Lift, 3);
            ledger.Book(1612, FinanceCategory.Research);
            ledger.Receive(80, FinanceCategory.LiftPasses, lift);
            ledger.Book(0, FinanceCategory.Wages);
            Assert.AreEqual(10_000 - 1612 + 80, ledger.BalanceTaler);
            Assert.AreEqual(2, booked.Count);
            Assert.AreEqual(-1612, booked[0].Amount);
            Assert.AreEqual(FinanceCategory.Research, booked[0].Category);
            Assert.IsNull(booked[0].Structure);
            Assert.AreEqual(80, booked[1].Amount);
            Assert.AreEqual(lift, booked[1].Structure);
        }

        [Test]
        public void BookMany_RaisesOneBalanceChangedAndOneBookedPerPart()
        {
            var ledger = new Ledger(1_000);
            var balanceChanges = 0;
            var booked = 0;
            ledger.BalanceChanged += _ => balanceChanges++;
            ledger.Booked += _ => booked++;
            ledger.BookMany(new[]
            {
                FinanceBooking.Expense(10, FinanceCategory.RunningCosts, new StructureRef(StructureKind.Lift, 1)),
                FinanceBooking.Expense(20, FinanceCategory.RunningCosts, new StructureRef(StructureKind.Lift, 2)),
                FinanceBooking.Expense(30, FinanceCategory.RunningCosts, new StructureRef(StructureKind.Hotel, 1)),
            });
            Assert.AreEqual(940, ledger.BalanceTaler);
            Assert.AreEqual(1, balanceChanges);
            Assert.AreEqual(3, booked);
        }

        [Test]
        public void Charge_BooksConstruction_AndARefundLowersTheExpense()
        {
            var ledger = new Ledger(10_000);
            var booked = new List<FinanceBooking>();
            ledger.Booked += booked.Add;
            var records = new FinanceRecords(ledger, () => new System.DateTime(2026, 11, 1));
            ledger.Charge(new Quote(new[] { new QuotePart(QuotePartKind.Line, 700) }, 0, 0));
            ledger.Receive(200, FinanceCategory.Construction);
            Assert.AreEqual(FinanceCategory.Construction, booked[0].Category);
            Assert.AreEqual(500, records.Today.Of(FinanceCategory.Construction));
            Assert.AreEqual(0, records.Today.Income, "a refund is not income");
            Assert.AreEqual(9_500, ledger.BalanceTaler);
        }
    }
}
