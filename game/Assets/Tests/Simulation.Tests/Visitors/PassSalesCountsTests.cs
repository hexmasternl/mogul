using Mogul.Simulation.Economy;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>Sales counts per pass type (lift-pass-sales spec; game-play-lift-pass-types-periods task 2.2).</summary>
    public sealed class PassSalesCountsTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        [Test]
        public void ATenDayGuest_AddsOneSevenDayAndOneThreeDaySale()
        {
            var (system, world) = PassSalesTests.World(1); // one bed: the generator adds no stay guests of its own
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 11, VisitorSystem.At(Day - 1, 19.0));
            var v = system.Registry.Find(g.Members[0]);
            VisitorSim.Run(system, world, VisitorSystem.At(Day - 1, 19.0), VisitorSystem.At(Day, 13.0));
            Assert.AreEqual(370, v.PassesPaidTaler);
            Assert.AreEqual(1, system.PassCounts.Today(PassPrices.SevenDayId));
            Assert.AreEqual(1, system.PassCounts.Today(PassPrices.ThreeDayId));
            Assert.AreEqual(1, system.PassCounts.Season(PassPrices.SevenDayId));
            Assert.AreEqual(1, system.PassCounts.Season(PassPrices.ThreeDayId));
            Assert.AreEqual(0, system.PassCounts.Today(PassPrices.OneDayId));

            VisitorSim.Run(system, world, VisitorSystem.At(Day, 13.0), VisitorSystem.At(Day + 1, 7.0));
            Assert.AreEqual(0, system.PassCounts.Today(PassPrices.SevenDayId), "the day change zeroes today's counts");
            Assert.AreEqual(1, system.PassCounts.Season(PassPrices.SevenDayId), "and keeps the season's");
        }

        [Test]
        public void ANewSeason_ZeroesBothCounts()
        {
            var counts = new PassSalesCounts();
            counts.StartDay(10, 2026);
            counts.Add(PassPrices.OneDayId, 3);
            counts.StartDay(11, 2026);
            Assert.AreEqual(0, counts.Today(PassPrices.OneDayId));
            Assert.AreEqual(3, counts.Season(PassPrices.OneDayId));
            counts.Add(PassPrices.OneDayId);
            counts.StartDay(400, 2027);
            Assert.AreEqual(0, counts.Today(PassPrices.OneDayId));
            Assert.AreEqual(0, counts.Season(PassPrices.OneDayId));
        }
    }
}
