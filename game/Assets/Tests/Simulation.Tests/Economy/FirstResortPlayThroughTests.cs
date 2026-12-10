using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// The first-resort play-through as a money run (game-economy-balance-parameters task 5.4): a new game buys two
    /// 400 m Button lifts, a 640 m T-bar and four 600 m slopes at the shipped prices, then runs three game weeks. Each
    /// day books the lifts' running costs for 24 hours, one mechanic's wage, and 100 day visitors buying a 1-day pass
    /// at the default price. Money must be left after building, and the balance must grow every week. The visitor
    /// count is the design's assumption (§6), not a simulated one; the real number is judged in a hand playtest.
    /// </summary>
    public sealed class FirstResortPlayThroughTests
    {
        private const int Weeks = 3;
        private const int VisitorsPerDay = 100;

        [Test]
        public void ANewGame_BuildsTheFirstResort_AndTheBalanceGrowsWeekOnWeek()
        {
            var balance = BalanceCatalogue.Shipped;
            var costs = new CostCalculator(balance.Prices);
            var ledger = new Ledger(balance.Start.BalanceTaler);

            for (var i = 0; i < 2; i++)
            {
                Assert.IsTrue(ledger.Charge(costs.QuoteLine(TowLiftCatalogue.ButtonId, 400f, 20)).IsOk, "Button lift " + (i + 1));
            }

            Assert.IsTrue(ledger.Charge(costs.QuoteLine(TowLiftCatalogue.TBarId, 640f, 20)).IsOk, "T-bar");
            for (var i = 0; i < 4; i++)
            {
                Assert.IsTrue(ledger.Charge(costs.QuoteSlope(600f, 100, 5, 3_000, 2_000)).IsOk, "slope " + (i + 1));
            }

            var afterBuilding = ledger.BalanceTaler;
            Assert.Greater(afterBuilding, balance.Start.BalanceTaler * 40 / 100, "at least 40 % of the start is left to grow with");

            var perHour = 2 * balance.Prices.Lift(TowLiftCatalogue.ButtonId).RunningPerHourTaler
                          + balance.Prices.Lift(TowLiftCatalogue.TBarId).RunningPerHourTaler;
            var pass = balance.PlayerPrices.LiftPassDefault(PassPrices.OneDayId);
            var running = new RunningCosts();
            var weekStart = afterBuilding;
            for (var week = 1; week <= Weeks; week++)
            {
                for (var day = 0; day < 7; day++)
                {
                    running.Accrue(24 * 3_600, perHour, ledger);
                    ledger.Book(balance.Staff.MechanicWagePerDayTaler, FinanceCategory.Wages);
                    ledger.Receive(VisitorsPerDay * pass, FinanceCategory.LiftPasses);
                }

                Assert.Greater(ledger.BalanceTaler, weekStart, "the balance grows in week " + week);
                weekStart = ledger.BalanceTaler;
            }

            // 3 weeks × 7 days × (Tl 4,500 passes − Tl 2,390 costs) = Tl 44,310.
            Assert.AreEqual(afterBuilding + Weeks * 7 * (VisitorsPerDay * pass - 24 * perHour - balance.Staff.MechanicWagePerDayTaler),
                ledger.BalanceTaler);
        }
    }
}
