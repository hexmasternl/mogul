using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Tests.Saving;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Demolition
{
    /// <summary>The build value book and its price-list fallback (game-play-demolish-move-structures task 1.2).</summary>
    public sealed class BuildValueTests
    {
        [Test]
        public void RecordedValue_IsTheChargedPriceWithoutClearing()
        {
            var session = DemolitionTestWorld.Hill(); // a lift needs a slope on a map big enough
            var tow = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, new float2(300f, 200f), new float2(300f, 500f)).Execute(session);
            Assert.IsTrue(tow.Built, string.Join(", ", tow.Plan.Issues));

            var expected = tow.Quote.TotalTaler - tow.Quote.PartTaler(QuotePartKind.Clearing);
            Assert.AreEqual(expected, session.BuildValues.Of(new StructureRef(StructureKind.Lift, tow.Lift.Id)));
            Assert.AreEqual(expected, session.BuildValueOf(new StructureRef(StructureKind.Lift, tow.Lift.Id)));
        }

        [Test]
        public void RecordedValue_OfAParkingLot_IsItsPriceWithoutClearing()
        {
            var session = DemolitionTestWorld.Create();
            var lot = DemolitionTestWorld.BuildParkingLot(session, out var quote);

            Assert.AreEqual(quote.TotalTaler - quote.PartTaler(QuotePartKind.Clearing), session.BuildValues.Of(lot.Structure));
        }

        [Test]
        public void OlderSave_WithoutBuildValues_UsesTodaysPriceListLinePrice()
        {
            var session = SaveTestWorld.Rich(out _, out _, steps: 5);
            var id = session.Lifts.TowLifts[0].Id;
            var structure = new StructureRef(StructureKind.Lift, id);
            session.BuildValues.Clear();

            Assert.IsNull(session.BuildValues.Of(structure));
            Assert.AreEqual(session.ListPriceOf(structure), session.BuildValueOf(structure));
            Assert.Greater(session.BuildValueOf(structure), 0);
        }

        [Test]
        public void Slopes_HaveNoBuildValue()
        {
            var session = DemolitionTestWorld.Create();
            Assert.AreEqual(0, session.BuildValueOf(new StructureRef(StructureKind.Slope, 1)));
        }

        [Test]
        public void AHotelAddedWithoutAPrice_UsesItsDesignsListPrice()
        {
            var session = DemolitionTestWorld.Create();
            var hotel = DemolitionTestWorld.AddHotel(session);
            var structure = new StructureRef(StructureKind.Hotel, hotel.Id);

            Assert.IsNull(session.BuildValues.Of(structure));
            Assert.AreEqual(session.Prices.Building(hotel.DesignId).BuildTaler, session.BuildValueOf(structure));
        }
    }
}
