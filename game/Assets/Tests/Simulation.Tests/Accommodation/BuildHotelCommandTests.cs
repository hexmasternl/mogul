using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Structures;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>Building hotels through the session (game-play-hotel-build-tool task 2.1).</summary>
    public sealed class BuildHotelCommandTests
    {
        private static readonly float2 At = HotelTestWorld.At;

        [Test]
        public void AngledMediumLuxurious_WithOneAndThreeSections_Has154Rooms_AndChargesTheQuote()
        {
            // Two trees under the entrance block, one far away.
            var session = HotelTestWorld.Session(true, 1_000_000_000L, At + new float2(0f, -4f), At + new float2(2f, -10f), new float2(50f, 50f));
            var layout = HotelTestWorld.Layout(HotelSize.Medium, HotelVariant.Luxurious, HotelShape.Angled, 1, 3);
            var check = session.CheckHotel(layout, At, 30f);
            Assert.IsTrue(check.IsValid, check.Issue.ToString());
            CollectionAssert.AreEqual(new[] { 0, 1 }, check.Trees);
            var quote = session.QuoteHotel(layout, At, 30f);
            var before = session.BalanceTaler;
            var events = new List<string>();
            session.TreesCleared += _ => events.Add("trees");
            session.HotelBuilt += _ => events.Add("hotel");

            var result = new BuildHotelCommand(layout, At, 30f, quote).Execute(session);

            Assert.IsTrue(result.Built, result.Affordability.Kind.ToString());
            var hotel = session.Hotels.All.Single();
            Assert.AreSame(result.Hotel, hotel);
            Assert.AreEqual(154, hotel.Rooms);
            Assert.AreEqual(308, hotel.MaxGuests);
            Assert.AreEqual(layout, hotel.Layout);
            Assert.AreEqual(HotelShape.Angled, hotel.Shape);
            Assert.AreEqual(1, hotel.LeftSections);
            Assert.AreEqual(3, hotel.RightSections);
            Assert.AreEqual(At, hotel.Position.Value);
            Assert.AreEqual(30f, hotel.YawDegrees);
            Assert.AreEqual(HotelTestWorld.Floor, hotel.FloorAltitude, 1e-3f);
            Assert.AreEqual(quote.TotalTaler, before - session.BalanceTaler);
            Assert.AreEqual(quote, result.Quote);
            CollectionAssert.AreEqual(new[] { "trees", "hotel" }, events);
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, session.RemovedTrees.ToArray());
            var structure = new StructureRef(StructureKind.Hotel, hotel.Id);
            Assert.IsNotNull(session.BuildDates.Of(structure));
            Assert.AreEqual(quote.TotalTaler - quote.PartTaler(Mogul.Simulation.Economy.QuotePartKind.Clearing), session.BuildValueOf(structure));
            Assert.AreEqual(layout.Shape == HotelShape.Angled ? 1 + 1 + 1 + 3 + 1 : 0, session.Hotels.Footprints.Count, "one rectangle per module");
        }

        [Test]
        public void InvalidSpot_ChangesNothing()
        {
            var session = HotelTestWorld.Session();
            var layout = HotelTestWorld.Layout(HotelSize.Small, HotelVariant.Regular, HotelShape.Straight);
            var before = session.BalanceTaler;
            var result = new BuildHotelCommand(layout, new float2(5f, 300f), 0f).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(HotelPlacementIssue.OutsideMap, result.Placement.Issue);
            Assert.AreEqual(0, session.Hotels.Count);
            Assert.AreEqual(before, session.BalanceTaler);
        }

        [Test]
        public void TooLittleMoney_ChangesNothing()
        {
            var session = HotelTestWorld.Session(true, 1_000L, At + new float2(0f, -4f));
            var layout = HotelTestWorld.Layout(HotelSize.Small, HotelVariant.Regular, HotelShape.Straight);
            var result = new BuildHotelCommand(layout, At, 0f).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.IsFalse(result.Affordability.IsOk);
            Assert.AreEqual(0, session.Hotels.Count);
            Assert.AreEqual(1_000L, session.BalanceTaler);
            Assert.AreEqual(0, session.RemovedTrees.Count());
        }

        [Test]
        public void Locked_ChangesNothing()
        {
            var session = HotelTestWorld.Session(false);
            var result = new BuildHotelCommand(HotelTestWorld.Layout(HotelSize.Small, HotelVariant.Regular, HotelShape.Straight), At, 0f).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(0, session.Hotels.Count);
        }

        [Test]
        public void OverAnApartment_IsSpaceTaken()
        {
            var session = HotelTestWorld.Session();
            var apartment = ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular);
            Assert.IsTrue(new BuildApartmentCommand(apartment, At + new float2(20f, -8f), 0f).Execute(session).Built);
            var layout = HotelTestWorld.Layout(HotelSize.Small, HotelVariant.Regular, HotelShape.Straight, 0, 1);
            Assert.AreEqual(HotelPlacementIssue.SpaceTaken, session.CheckHotel(layout, At, 0f).Issue);
            Assert.AreEqual(HotelPlacementIssue.None, session.CheckHotel(layout.WithSections(HotelSide.Right, -1, out _), At, 0f).Issue);
        }

        [Test]
        public void RunningCost_BooksTheScaledCostPerHour()
        {
            var session = HotelTestWorld.Session();
            var layout = HotelTestWorld.Layout(HotelSize.Small, HotelVariant.Regular, HotelShape.Straight, 2, 1); // 54 rooms: factor 3
            var hotel = new BuildHotelCommand(layout, At, 0f).Execute(session).Hotel;
            Assert.IsNotNull(hotel);
            var perHour = 3.0 * session.Prices.Building(layout.DesignId).RunningPerHourTaler;
            Assert.AreEqual(perHour, session.RunningCostPerHourTaler(new StructureRef(StructureKind.Hotel, hotel.Id)), 1e-9);

            session.Step();
            while (session.Calendar.GameSeconds % 3600 != 0)
            {
                session.Step();
            }

            var start = session.BalanceTaler;
            var hourStart = session.Calendar.GameSeconds;
            while (session.Calendar.GameSeconds - hourStart < 3600)
            {
                session.Step();
            }

            Assert.AreEqual(start - (long)perHour, session.BalanceTaler, 1.0);
        }
    }
}
