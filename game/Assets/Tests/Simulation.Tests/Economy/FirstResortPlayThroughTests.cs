using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// The first-resort play-through as a money run (game-economy-balance-parameters task 5.4, updated by
    /// game-economy-early-game-balance 4.1): a new game buys two 400 m Button lifts, a 640 m T-bar and four 600 m slopes
    /// at the shipped prices, then runs three game weeks. Each day books the starter resort's running costs (the lifts
    /// for the lift opening hours, the apartment, Lift pass office, parking lot and road for 24 hours), one mechanic's
    /// wage, and 100 day visitors buying a 1-day pass at the default price. Money must be left after building, and the
    /// balance must grow every week. The simulated season (StarterResortSeasonTests) measures the real visitor numbers.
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

            var resort = new EconomyBalanceTests.ReferenceResort(balance);
            var liftSeconds = (long)(resort.LiftHoursPerDay * 3_600);
            var pass = balance.PlayerPrices.LiftPassDefault(PassPrices.OneDayId);
            var running = new RunningCosts();
            var weekStart = afterBuilding;
            for (var week = 1; week <= Weeks; week++)
            {
                for (var day = 0; day < 7; day++)
                {
                    running.Accrue(liftSeconds, resort.LiftsPerHourTaler, ledger); // the lifts run only in the opening hours
                    running.Accrue(24 * 3_600, resort.BuildingsDailyTaler / 24.0, ledger);
                    ledger.Book(balance.Staff.MechanicWagePerDayTaler, FinanceCategory.Wages);
                    ledger.Receive(VisitorsPerDay * pass, FinanceCategory.LiftPasses);
                }

                Assert.Greater(ledger.BalanceTaler, weekStart, "the balance grows in week " + week);
                weekStart = ledger.BalanceTaler;
            }

            // 3 weeks × 7 days × (Tl 4,500 passes − Tl 1,808 running costs and wage) = Tl 56,532.
            Assert.AreEqual(afterBuilding + Weeks * 7 * (VisitorsPerDay * pass - resort.DailyRunningTaler), ledger.BalanceTaler);
            Assert.AreEqual(afterBuilding + 56_532L, ledger.BalanceTaler);
        }
    }
}
