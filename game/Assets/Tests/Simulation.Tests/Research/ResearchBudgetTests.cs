using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Research;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>The daily instalment, the pause for lack of money and the totals (game-play-research-panel task 1.4, spec research-budget).</summary>
    public sealed class ResearchBudgetTests
    {
        private static long PayMonth(ResearchSystem r, Ledger ledger, int year, int month)
        {
            long sum = 0;
            for (var d = 1; d <= DateTime.DaysInMonth(year, month); d++)
            {
                sum += r.OnDayEnded(new DateTime(year, month, d), ledger);
            }

            return sum;
        }

        [TestCase(2027, 2, ResearchBudget.Medium)] // 28 days
        [TestCase(2028, 2, ResearchBudget.Low)] // 29 days (spec "Full month")
        [TestCase(2026, 11, ResearchBudget.Medium)] // 30 days
        [TestCase(2026, 12, ResearchBudget.High)] // 31 days
        [TestCase(2027, 1, ResearchBudget.Low)] // 31 days
        public void FullMonth_SumsToTheBudgetExactly(int year, int month, ResearchBudget budget)
        {
            var r = new ResearchSystem();
            r.SetBudget(budget);
            var ledger = new Ledger(1_000_000);
            var booked = new List<(FinanceCategory, long)>();
            ledger.Booked += b => booked.Add((b.Category, -b.Amount));
            var paid = PayMonth(r, ledger, year, month);
            Assert.AreEqual(ResearchBudgetPresets.MonthlyTaler(budget), paid);
            Assert.AreEqual(1_000_000 - paid, ledger.BalanceTaler);
            Assert.AreEqual(DateTime.DaysInMonth(year, month), booked.Count, "one booking per day");
            Assert.IsTrue(booked.TrueForAll(b => b.Item1 == FinanceCategory.Research));
            Assert.AreEqual(paid / ResearchBudgetPresets.TalerPerPoint, r.UnassignedPoints, 1e-9, "no money lost to rounding");
        }

        [Test]
        public void November_AtMedium_1666_And1686OnTheLastDay()
        {
            var r = new ResearchSystem();
            r.SetBudget(ResearchBudget.Medium);
            var ledger = new Ledger(100_000);
            Assert.AreEqual(1666, r.OnDayEnded(new DateTime(2026, 11, 12), ledger));
            Assert.AreEqual(100_000 - 1666, ledger.BalanceTaler);
            Assert.AreEqual(1686, r.OnDayEnded(new DateTime(2026, 11, 30), ledger));
        }

        [Test]
        public void MidMonthRaise_AppliesFromTheNextInstalment()
        {
            var r = new ResearchSystem();
            r.SetBudget(ResearchBudget.Low);
            var ledger = new Ledger(1_000_000);
            long early = 0;
            for (var d = 1; d <= 9; d++)
            {
                early += r.OnDayEnded(new DateTime(2027, 1, d), ledger);
            }

            r.SetBudget(ResearchBudget.High);
            Assert.AreEqual(9 * (20_000 / 31), early);
            Assert.AreEqual(120_000 / 31, r.OnDayEnded(new DateTime(2027, 1, 10), ledger));
            Assert.AreEqual(1_000_000 - early - 120_000 / 31, ledger.BalanceTaler, "earlier instalments stay as they were");
        }

        [Test]
        public void NotEnoughMoney_PaysNothing_AndPauses_ThenResumes()
        {
            var r = new ResearchSystem();
            r.SetBudget(ResearchBudget.Medium);
            r.SetOn(ResearchCatalogue.TripleChairLiftId, true);
            var ledger = new Ledger(900);
            var warnings = 0;
            r.ShortOfMoney += () => warnings++;
            Assert.AreEqual(0, r.OnDayEnded(new DateTime(2026, 11, 3), ledger));
            Assert.AreEqual(900, ledger.BalanceTaler);
            Assert.AreEqual(0, r.PointsOf(ResearchCatalogue.TripleChairLiftId));
            Assert.IsTrue(r.PausedForMoney);
            Assert.AreEqual(ResearchStatus.PausedNoMoney, r.Status);
            r.OnDayEnded(new DateTime(2026, 11, 4), ledger);
            r.OnDayEnded(new DateTime(2026, 11, 5), ledger);
            Assert.AreEqual(1, warnings, "one warning for three short days");

            ledger.Set(5_000);
            Assert.AreEqual(1666, r.OnDayEnded(new DateTime(2026, 11, 6), ledger));
            Assert.IsFalse(r.PausedForMoney);
            Assert.AreEqual(ResearchStatus.Researching, r.Status);
            Assert.AreEqual(1.666, r.PointsOf(ResearchCatalogue.TripleChairLiftId), 1e-9);

            ledger.Set(0);
            r.OnDayEnded(new DateTime(2026, 11, 7), ledger);
            Assert.AreEqual(2, warnings, "short again after resuming: a new warning");
        }

        [Test]
        public void TwoInstalments_Give3Point332Points()
        {
            var r = new ResearchSystem();
            r.SetBudget(ResearchBudget.Medium);
            var ledger = new Ledger(10_000);
            r.OnDayEnded(new DateTime(2026, 11, 1), ledger);
            r.OnDayEnded(new DateTime(2026, 11, 2), ledger);
            Assert.AreEqual(3.332, r.UnassignedPoints, 1e-9);
        }

        [Test]
        public void BudgetNone_KeepsProgress_AndRaisesNoWarning()
        {
            var r = new ResearchSystem();
            r.SetOn(ResearchCatalogue.TripleChairLiftId, true);
            r.Distribute(30);
            var warnings = 0;
            r.ShortOfMoney += () => warnings++;
            var ledger = new Ledger(0);
            for (var d = 1; d <= 20; d++)
            {
                Assert.AreEqual(0, r.OnDayEnded(new DateTime(2026, 11, d), ledger));
            }

            Assert.AreEqual(30, r.PointsOf(ResearchCatalogue.TripleChairLiftId), 1e-9);
            Assert.AreEqual(0, warnings);
            Assert.AreEqual(ResearchStatus.PausedNoBudget, r.Status);
        }

        [Test]
        public void Totals_MonthResets_SeasonFromFirstNovember()
        {
            var r = new ResearchSystem();
            r.SetBudget(ResearchBudget.Medium);
            var ledger = new Ledger(10_000_000);
            PayMonth(r, ledger, 2026, 11);
            Assert.AreEqual(50_000, r.SpentThisMonthTaler(new DateTime(2026, 11, 30)));
            Assert.AreEqual(0, r.SpentThisMonthTaler(new DateTime(2026, 12, 1)), "a new month starts at Tl 0");
            Assert.AreEqual(50_000, r.SpentThisSeasonTaler(new DateTime(2026, 12, 1)), "the season total is unchanged");
            r.OnDayEnded(new DateTime(2026, 12, 1), ledger);
            Assert.AreEqual(1612, r.SpentThisMonthTaler(new DateTime(2026, 12, 2)));
            Assert.AreEqual(51_612, r.SpentThisSeasonTaler(new DateTime(2027, 10, 31)));
            Assert.AreEqual(0, r.SpentThisSeasonTaler(new DateTime(2027, 11, 1)), "a new season starts on 1 November");
        }
    }
}
