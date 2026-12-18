using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using Mogul.Tests.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>
    /// A season day in a test resort (game-play-parking-roads-shuttle 8.2): the save world's T-bar and slopes, a hotel
    /// 600 m from the lift, two connected lots and a shuttle line from a stop by the hotel to a stop by the T-bar. Cars come
    /// and go, the buses carry guests, Lift access rises when the line is created and a mid-day save keeps every car and bus.
    /// The roads are laid straight onto the network: the save world is a 10° slope, steeper than the road rules allow.
    /// </summary>
    public sealed class ParkingShuttlePlayTests
    {
        private static readonly float2 FarHotelAt = new float2(2400f, 300f);

        private static void RunUntil(GameSession session, long until, System.Action<long> each = null)
        {
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
                each?.Invoke(session.Calendar.GameSeconds);
            }
        }

        /// <summary>Flattens ground for a lot at <paramref name="spot"/> and builds one there.</summary>
        private static BuiltParkingLot FlatLot(GameSession session, float2 spot)
        {
            foreach (var side in new[] { 60f, 50f, 48f, 40f })
            {
                if (session.Flatten(session.PlanFlatten(spot, side)).Applied)
                {
                    break;
                }
            }

            var built = new BuildParkingLotCommand(spot, 0f).Execute(session);
            Assert.IsTrue(built.Built, built.Placement.Issue.ToString());
            return built.Lot;
        }

        [Test]
        public void ASeasonDay_WithCarsAndAShuttle()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            session.SetOpenToPublic(true);
            SlopeSaveTests.AddTwoSlopes(session);
            session.DebugInvent("research.hospitality.hotels");
            var hotel = session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, FarHotelAt);
            session.SetNightlyPrice(new StructureRef(StructureKind.Hotel, hotel.Id), 40);
            var first = VisitorSaveTests.BuildALot(session);
            var second = VisitorSaveTests.Connect(session, FlatLot(session, new float2(1300f, 300f)));
            Assert.IsTrue(session.IsLotConnected(first) && session.IsLotConnected(second), "both lots have a road");

            // The shuttle: a road past the hotel and the T-bar base (crossing the valley road), a stop by each, one line.
            session.Roads.Add(new[] { new float2(2340f, 244f), new float2(1860f, 244f) });
            var accessBefore = session.LiftAccessPercent();
            var byHotel = session.Shuttle.AddStop(new float2(2340f, 250.5f), 0f, new float2(2340f, 244f));
            var byLift = session.Shuttle.AddStop(new float2(1860f, 250.5f), 0f, new float2(1860f, 244f));
            var line = session.Shuttle.CreateLine(session.Roads, new[] { byHotel.Id, byLift.Id }, session.Calendar.GameSeconds);
            Assert.IsNotNull(line, "the stops are joined by road");
            Assert.IsTrue(session.Shuttle.AddBus(line, session.Calendar.GameSeconds));
            var accessAfter = session.LiftAccessPercent();
            Assert.IsTrue(accessBefore.HasValue && accessAfter.HasValue);
            Assert.Greater(accessAfter.Value, accessBefore.Value, "Lift access rises with the line");

            var day = VisitorSim.DayOf(2027, 1, 12);
            session.Calendar.Set(VisitorSystem.At(day - 1, 19.0));
            var world = session.VisitorWorld;
            var home = world.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel && h.Id == hotel.Id);
            for (var i = 0; i < 6; i++)
            {
                session.Visitors.Spawn(world, VisitorKind.StayGuest, home, 2, 7, session.Calendar.GameSeconds);
            }

            foreach (var v in session.Visitors.Registry.All)
            {
                v.Skill = VisitorSkill.Intermediate;
            }

            var maxCars = 0;
            var onBus = new HashSet<int>();
            var passengers = 0;
            RunUntil(session, VisitorSystem.At(day, 10.0), t =>
            {
                maxCars = math.max(maxCars, session.Cars.Cars.Count);
                passengers = math.max(passengers, line.PassengersToday);
                foreach (var v in session.Visitors.Registry.All)
                {
                    if (v.State == VisitorState.OnBus)
                    {
                        onBus.Add(v.Id);
                    }
                }
            });

            Assert.Greater(maxCars, 0, "day visitors come by car");
            var net = session.VisitorWorld.Network;
            var why = $"states: {string.Join(", ", session.Visitors.Registry.All.GroupBy(v => v.State).Select(g => g.Key + " " + g.Count()))}; "
                      + $"stops {net.Nodes.Count(n => n.Kind == NetworkNodeKind.BusStop)}, bus edges {net.Edges.Count(e => e.Kind == NetworkEdgeKind.Bus)}, "
                      + $"walks from stops {net.Edges.Count(e => e.Kind == NetworkEdgeKind.Walk && net.Nodes[e.From].Kind == NetworkNodeKind.BusStop)}"
                      + "; far guests: " + string.Join(" | ", session.Visitors.Registry.All.Where(v => v.HomeKind == VisitorHomeKind.Hotel && v.HomeId == hotel.Id).Select(v => v.State + " " + v.Position + " node " + (v.Node >= 0 ? net.Nodes[v.Node].Kind.ToString() : "-")))
                      + "; hotel node out: " + string.Join(",", net.Nodes.Where(n => n.Kind == NetworkNodeKind.Building).SelectMany(n => n.Out).Select(e => net.Nodes[net.Edges[e].To].Kind + ":" + net.Edges[e].Cost.ToString("0")));
            Assert.Greater(passengers, 0, "the buses carry guests; " + why);
            Assert.Greater(onBus.Count, 0, "guests ride the bus");

            // A mid-day save keeps every car and bus where it is.
            var restored = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);
            Assert.AreEqual(session.Cars.Cars.Count, restored.Cars.Cars.Count);
            foreach (var car in session.Cars.Cars)
            {
                var copy = restored.Cars.OfGroup(car.GroupId) ?? restored.Cars.Cars.First(c => c.GroupId == car.GroupId);
                Assert.AreEqual(car.State, copy.State);
                Assert.Less(math.distance(car.Position, copy.Position), 0.05f);
            }

            var restoredLine = restored.Shuttle.FindLine(line.Id);
            Assert.IsNotNull(restoredLine);
            Assert.AreEqual(line.PassengersToday, restoredLine.PassengersToday);
            Assert.AreEqual(line.Buses.Count, restoredLine.Buses.Count);
            for (var i = 0; i < line.Buses.Count; i++)
            {
                Assert.AreEqual(line.Buses[i].Along, restoredLine.Buses[i].Along, 0.01f);
                Assert.AreEqual(line.Buses[i].Riders.Count, restoredLine.Buses[i].Riders.Count);
            }

            Assert.AreEqual(line.Waiting.Count, restoredLine.Waiting.Count);

            // The cars leave once their groups have gone home.
            RunUntil(session, VisitorSystem.At(day, 21.5));
            Assert.AreEqual(0, session.Cars.Cars.Count(c => c.State != CarState.DrivingOut), "every car has left or is on its way out");
        }
    }
}
