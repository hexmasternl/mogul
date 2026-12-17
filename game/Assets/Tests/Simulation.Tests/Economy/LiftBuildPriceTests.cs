using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// balance-parameters "Lift build prices" (game-economy-lift-build-prices task 1.1): the shipped lift build prices are
    /// half of the first pass, checked through reference lines on open ground with no trees; running costs stay.
    /// </summary>
    public sealed class LiftBuildPriceTests
    {
        private static BalanceParameters Shipped => BalanceCatalogue.Shipped;

        private static long Line(string liftTypeId, float lengthM) =>
            new CostCalculator(Shipped.Prices).QuoteLine(liftTypeId, lengthM, 0).TotalTaler;

        [Test]
        public void TBarReferenceLine()
        {
            Assert.AreEqual(180_000L, Line(TowLiftCatalogue.TBarId, 640f));
        }

        [Test]
        public void DoubleReferenceLine()
        {
            Assert.AreEqual(650_000L, Line(ChairLiftCatalogue.DoubleId, 1_000f));
        }

        [Test]
        public void DetachableQuadReferenceLine()
        {
            Assert.AreEqual(3_675_000L, Line(DetachableLiftCatalogue.QuadId, 1_500f));
        }

        [Test]
        public void RunningCostsUnchanged()
        {
            Assert.AreEqual(25L, Shipped.Prices.Lift(TowLiftCatalogue.ButtonId).RunningPerHourTaler);
            Assert.AreEqual(40L, Shipped.Prices.Lift(TowLiftCatalogue.TBarId).RunningPerHourTaler);
            Assert.AreEqual(90L, Shipped.Prices.Lift(ChairLiftCatalogue.DoubleId).RunningPerHourTaler);
        }

        [Test]
        public void TargetsStillHold()
        {
            CollectionAssert.IsEmpty(BalanceValidator.Check(Shipped));
            var resort = new EconomyBalanceTests.ReferenceResort(Shipped);
            Assert.IsTrue(resort.Affordable, resort.ToString());
            Assert.IsTrue(resort.PaysItsWay, resort.ToString());
            Assert.IsTrue(resort.DoubleIsAGoal, resort.ToString());
            Assert.IsTrue(resort.DetachableQuadIsAGoal, resort.ToString());
        }
    }
}
