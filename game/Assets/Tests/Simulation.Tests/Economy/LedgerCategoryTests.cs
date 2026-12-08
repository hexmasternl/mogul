using System.Collections.Generic;
using Mogul.Simulation.Economy;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>Expense categories on the ledger (game-play-research-panel task 1.2).</summary>
    public sealed class LedgerCategoryTests
    {
        [Test]
        public void Book_WithResearch_RaisesBookedWithTheCategory()
        {
            var ledger = new Ledger(10_000);
            var booked = new List<(ExpenseCategory, long)>();
            ledger.Booked += (c, t) => booked.Add((c, t));
            ledger.Book(1612, ExpenseCategory.Research);
            Assert.AreEqual(10_000 - 1612, ledger.BalanceTaler);
            CollectionAssert.AreEqual(new[] { (ExpenseCategory.Research, 1612L) }, booked);
        }

        [Test]
        public void Book_WithoutCategory_IsOther_AndIncomeIsNotAnExpense()
        {
            var ledger = new Ledger(0);
            var booked = new List<(ExpenseCategory, long)>();
            ledger.Booked += (c, t) => booked.Add((c, t));
            ledger.Book(50);
            ledger.Receive(80);
            ledger.Book(0);
            Assert.AreEqual(30, ledger.BalanceTaler);
            CollectionAssert.AreEqual(new[] { (ExpenseCategory.Other, 50L) }, booked);
        }
    }
}
