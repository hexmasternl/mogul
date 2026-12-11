using System.Linq;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Visitors, prices and parking lots in saves (game-play-visitor-spawning 2.3).</summary>
    public sealed class VisitorSaveTests
    {
        public static readonly float2 HotelAt = new float2(1760f, 240f);

        /// <summary>
        /// Format 10 content for the save test world: a placed hotel with a price, a parking lot, a stay group of two for
        /// 7 nights and a day group; returns the stay group.
        /// </summary>
        public static VisitorGroup AddVisitors(GameSession session, BuiltHotel hotel = null)
        {
            session.DebugInvent("research.hospitality.hotels"); // the hotel is added directly; a load grants its node anyway
            hotel ??= session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, HotelAt);
            var hotelRef = new StructureRef(StructureKind.Hotel, hotel.Id);
            session.SetNightlyPrice(hotelRef, 80);
            BuildALot(session);
            var world = session.VisitorWorld;
            var now = session.Calendar.GameSeconds;
            var home = world.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel && h.Id == hotel.Id);
            var group = session.Visitors.Spawn(world, VisitorKind.StayGuest, home, 2, 7, now);
            session.Visitors.Spawn(world, VisitorKind.DayVisitor, world.ParkingLots[0], 3, 1, now);
            return group;
        }

        /// <summary>Flattens ground for a parking lot (the save world is a 10° slope) and builds one there.</summary>
        public static BuiltParkingLot BuildALot(GameSession session, float2? preferred = null)
        {
            var spot = preferred ?? new float2(1500f, 300f);
            foreach (var side in new[] { 60f, 50f, 48f, 40f })
            {
                var plan = session.PlanFlatten(spot, side);
                if (session.Flatten(plan).Applied)
                {
                    break;
                }
            }

            var built = new BuildParkingLotCommand(spot, 0f).Execute(session);
            if (built.Built)
            {
                return Connect(session, built.Lot);
            }

            for (var z = 120f; z <= 400f; z += 40f)
            {
                for (var x = 1300f; x <= 2300f; x += 50f)
                {
                    var at = new float2(x, z);
                    if (session.CheckParkingLot(at, 0f).IsValid)
                    {
                        var result = new BuildParkingLotCommand(at, 0f).Execute(session);
                        if (result.Built)
                        {
                            return Connect(session, result.Lot);
                        }
                    }
                }
            }

            Assert.Fail("no spot for a parking lot in the save test world");
            return null;
        }

        /// <summary>
        /// Joins a test lot to the road network with a straight road from the nearest reachable road point to its road end
        /// (game-play-parking-roads-shuttle: only connected lots receive day visitors). The road rules are skipped: the save
        /// test world is a 10° slope, steeper than any road may be.
        /// </summary>
        public static BuiltParkingLot Connect(GameSession session, BuiltParkingLot lot)
        {
            if (lot != null && !session.IsLotConnected(lot) && session.Roads.Nearest(lot.EntryRoadEnd, out var point, out _, out _, true))
            {
                session.Roads.Add(new[] { point, lot.EntryRoadEnd });
                session.UpdateLotConnections();
            }

            return lot;
        }

        [Test]
        public void ARider_StaysAtTheSamePointOfTheRide_WithTheSameStayAndPasses()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            SlopeSaveTests.AddTwoSlopes(session);
            var group = AddVisitors(session);
            var network = session.VisitorWorld.Network;
            var ride = network.Edges.First(e => e.Kind == NetworkEdgeKind.Ride);
            var rider = session.Visitors.Registry.Find(group.Members[0]);
            rider.State = VisitorState.Riding;
            rider.Edge = ride.Index;
            rider.Node = ride.To;
            rider.Along = 42.5f;
            rider.Position = new float2(1800f, 350f);

            var snapshot = SaveFormat.FromJson(SaveFormat.ToJson(session.Capture()));
            var restored = GameSession.Restore(snapshot, baseField, cover);
            var back = restored.Visitors.Registry.Find(rider.Id);

            Assert.AreEqual(VisitorState.Riding, back.State);
            Assert.AreEqual(rider.Edge, back.Edge);
            Assert.AreEqual(42.5f, back.Along);
            Assert.AreEqual(rider.Position, back.Position);
            Assert.AreEqual(rider.StayStartDay, back.StayStartDay);
            Assert.AreEqual(7, back.StayDays);
            CollectionAssert.AreEqual(rider.Passes, back.Passes);
            Assert.AreEqual(rider.PassesPaidTaler, back.PassesPaidTaler);
            Assert.AreEqual(rider.AppearanceSeed, back.AppearanceSeed);
            Assert.AreEqual(session.Visitors.Registry.Count, restored.Visitors.Registry.Count);
            Assert.AreEqual(session.Visitors.GeneratorState, restored.Visitors.GeneratorState);
            Assert.AreEqual(session.Visitors.AgentState, restored.Visitors.AgentState);
            Assert.AreEqual(80, restored.NightlyPriceOf(new StructureRef(StructureKind.Hotel, restored.Hotels.All.Last().Id)));
            Assert.AreEqual(1, restored.ParkingLots.Count);
            Assert.AreEqual(HotelAt, restored.Hotels.All.Last().Position);
            Assert.AreEqual(session.Visitors.Income.AccommodationSeason, restored.Visitors.Income.AccommodationSeason);
            Assert.AreEqual(ride.Index, restored.VisitorWorld.Network.Edges.First(e => e.Kind == NetworkEdgeKind.Ride && e.RefId == ride.RefId).Index,
                "the network is rebuilt with the same indices");
        }

        [Test]
        public void ResavingALoadedGame_GivesTheSameVisitorJson()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            AddVisitors(session);
            var json = SaveFormat.ToJson(session.Capture());
            var restored = GameSession.Restore(SaveFormat.FromJson(json), baseField, cover);
            Assert.AreEqual(json, SaveFormat.ToJson(restored.Capture()));
        }

        [Test]
        public void AnOlderSave_HasNoVisitors_AndDefaultPrices()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            var hotel = session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18);
            var body = Newtonsoft.Json.Linq.JObject.Parse(SaveFormat.ToJson(session.Capture()));
            body.Remove("Visitors");
            body.Remove("ParkingLots");
            var migrated = Migrations.Run(body, 9);
            var restored = GameSession.Restore(migrated.ToObject<SaveSnapshot>(Newtonsoft.Json.JsonSerializer.Create(SaveFormat.Settings)), baseField, cover);
            Assert.AreEqual(0, restored.Visitors.Registry.Count);
            Assert.AreEqual(0, restored.ParkingLots.Count);
            var hotelRef = new StructureRef(StructureKind.Hotel, hotel.Id);
            Assert.IsFalse(restored.Visitors.Prices.IsSet(hotelRef));
            Assert.AreEqual(PriceBook.DefaultFor(restored.NightlyValueOf(hotelRef)), restored.NightlyPriceOf(hotelRef));
        }
    }
}
