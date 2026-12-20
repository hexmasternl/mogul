using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Structures;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>Moving and demolishing hotels with their real footprint (game-play-hotel-build-tool task 2.3).</summary>
    public sealed class HotelMoveTests
    {
        private static readonly float2 At = HotelTestWorld.At;
        private static readonly string Apartment = ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular);

        private static (Mogul.Simulation.Session.GameSession Session, BuiltHotel Hotel) Built(HotelShape shape = HotelShape.Angled)
        {
            var session = HotelTestWorld.Session();
            var hotel = new BuildHotelCommand(HotelTestWorld.Layout(HotelSize.Small, HotelVariant.Regular, shape, 1, 2), At, 0f).Execute(session).Hotel;
            Assert.IsNotNull(hotel);
            return (session, hotel);
        }

        [Test]
        public void MovingAHotelOntoAnApartment_IsRefused_WithSpaceTaken()
        {
            var (session, hotel) = Built();
            var target = new float2(150f, 150f);
            Assert.IsTrue(new BuildApartmentCommand(Apartment, target + new float2(-20f, -8f), 0f).Execute(session).Built);
            var structure = new StructureRef(StructureKind.Hotel, hotel.Id);

            var quote = session.QuoteMove(structure, target, 0f);
            Assert.IsFalse(quote.IsValid);
            Assert.AreEqual(nameof(HotelPlacementIssue.SpaceTaken), quote.Issue);
            var before = session.BalanceTaler;
            Assert.IsFalse(session.Move(structure, target, 0f).IsOk);
            Assert.AreEqual(At, hotel.Position.Value, "the hotel stays where it was");
            Assert.AreEqual(before, session.BalanceTaler);
        }

        [Test]
        public void MovingAHotel_KeepsItsLayout_TurnsItAndMovesItsFootprint()
        {
            var (session, hotel) = Built();
            var structure = new StructureRef(StructureKind.Hotel, hotel.Id);
            Assert.IsTrue(session.QuoteMove(structure, At + new float2(10f, 0f), 0f).IsValid, "its own footprint is no obstacle");
            var to = new float2(150f, 450f);
            Assert.IsTrue(session.Move(structure, to, 30f).IsOk);
            Assert.AreEqual(to, hotel.Position.Value);
            Assert.AreEqual(30f, hotel.YawDegrees);
            Assert.AreEqual(HotelShape.Angled, hotel.Shape);
            Assert.AreEqual(2, hotel.RightSections);
            var apartmentAtOldSpot = session.CheckApartment(ApartmentCatalogue.Get(Apartment), At + new float2(0f, -8f), 0f);
            Assert.AreEqual(PlacementIssue.None, apartmentAtOldSpot.Issue, "the old ground is free");
            var apartmentAtNewSpot = session.CheckApartment(ApartmentCatalogue.Get(Apartment), HotelFootprint.For(hotel.Layout, to, 30f).Last().Centre, 0f);
            Assert.AreEqual(PlacementIssue.SpaceTaken, apartmentAtNewSpot.Issue, "the new footprint is taken");
        }

        [Test]
        public void DemolishingAHotel_FreesItsWholeFootprint()
        {
            var (session, hotel) = Built();
            var rightCap = session.Hotels.Footprints.Last().Centre;
            Assert.AreEqual(PlacementIssue.SpaceTaken, session.CheckApartment(ApartmentCatalogue.Get(Apartment), rightCap, 0f).Issue);
            Assert.AreEqual(Mogul.Simulation.Demolition.DemolitionOutcome.Removed, session.Demolish(new StructureRef(StructureKind.Hotel, hotel.Id)));
            Assert.AreEqual(0, session.Hotels.Count);
            Assert.AreEqual(0, session.Hotels.Footprints.Count);
            Assert.AreEqual(PlacementIssue.None, session.CheckApartment(ApartmentCatalogue.Get(Apartment), rightCap, 0f).Issue);
        }
    }
}
