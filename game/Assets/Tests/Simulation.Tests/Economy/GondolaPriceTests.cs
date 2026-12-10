using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>Gondola prices (gondola task 5.1, specs/build-costs).</summary>
    public sealed class GondolaPriceTests
    {
        private static PriceList Prices => DefaultPrices.List;

        [Test]
        public void Gondola8_CostsMoreThanTheDetachableEight_AndGondola10MoreThanGondola8()
        {
            var eight = Prices.Lift(DetachableLiftCatalogue.EightId);
            var g8 = Prices.Lift(GondolaLiftCatalogue.Gondola8Id);
            var g10 = Prices.Lift(GondolaLiftCatalogue.Gondola10Id);
            Assert.Greater(g8.StationTaler, eight.StationTaler);
            Assert.Greater(g8.PerMetreTaler, eight.PerMetreTaler);
            Assert.Greater(g8.RunningPerHourTaler, eight.RunningPerHourTaler);
            Assert.Greater(g10.StationTaler, g8.StationTaler);
            Assert.Greater(g10.PerMetreTaler, g8.PerMetreTaler);
            Assert.Greater(g10.RunningPerHourTaler, g8.RunningPerHourTaler);
        }

        [Test]
        public void AMidStation_AddsExactlyOneStationPrice()
        {
            var costs = new CostCalculator(Prices);
            var without = costs.QuoteLine(GondolaLiftCatalogue.Gondola8Id, 2400f, 0, 2);
            var with = costs.QuoteLine(GondolaLiftCatalogue.Gondola8Id, 2400f, 0, 3);
            Assert.AreEqual(Prices.Lift(GondolaLiftCatalogue.Gondola8Id).StationTaler, with.RawTotalTaler - without.RawTotalTaler);
            Assert.AreEqual(costs.QuoteLine(GondolaLiftCatalogue.Gondola8Id, 2400f, 0).TotalTaler, without.TotalTaler, "two stations by default");
        }
    }
}
