using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Structures;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The build-costs delta for hotels: price and running cost scale with rooms (game-play-hotel-build-tool task 1.3).</summary>
    public sealed class HotelPricingTests
    {
        private static readonly string SmallRegular = HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular);

        [Test]
        public void Factor_IsRoomsOverSmallestRooms()
        {
            var design = HotelCatalogue.Get(SmallRegular);
            Assert.AreEqual(1.0, HotelPricing.Factor(new HotelLayout(design, HotelShape.Straight)), 1e-12);
            var wide = new HotelLayout(design, HotelShape.Angled, 2, 1);
            Assert.AreEqual(54, HotelCapacity.Rooms(wide));
            Assert.AreEqual(3.0, HotelPricing.Factor(wide), 1e-12);
            Assert.AreEqual(HotelCapacity.Rooms(new HotelLayout(design, HotelShape.Straight)), HotelPricing.SmallestRooms(design));
        }

        [Test]
        public void SmallestHotel_CostsTheDesignBuildCost()
        {
            var session = BuildLodgingCommandTests.Session();
            var quote = session.Costs.QuoteHotel(new HotelLayout(SmallRegular, HotelShape.Straight), 0);
            Assert.AreEqual(session.Prices.Rounding.Round(session.Prices.Building(SmallRegular).BuildTaler), quote.TotalTaler);
        }

        [Test]
        public void WiderHotel_CostsThreeTimesPlusTrees()
        {
            var session = BuildLodgingCommandTests.Session();
            var quote = session.Costs.QuoteHotel(new HotelLayout(SmallRegular, HotelShape.Straight, 2, 1), 4);
            var raw = 3 * session.Prices.Building(SmallRegular).BuildTaler + 4 * session.Prices.PerTreeTaler;
            Assert.AreEqual(raw, quote.RawTotalTaler);
            Assert.AreEqual(4, quote.Trees);
            Assert.AreEqual(session.Prices.Rounding.Round(raw), quote.TotalTaler);
        }

        [Test]
        public void WiderHotel_RunningCostScalesThreeTimes()
        {
            var session = BuildLodgingCommandTests.Session();
            var hotel = session.AddHotel(SmallRegular, 54, new float2(60f, 80f));
            var perHour = session.Prices.Building(SmallRegular).RunningPerHourTaler;
            Assert.AreEqual(3.0 * perHour, session.RunningCostPerHourTaler(new StructureRef(StructureKind.Hotel, hotel.Id)), 1e-9);
            Assert.AreEqual(3.0 * perHour, session.RunningCostPerHourTaler(), 1e-9, "the hourly booking uses the same factor");
        }
    }
}
