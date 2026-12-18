using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>The shuttle in the resort network and visitors riding it (game-play-parking-roads-shuttle 4.4–4.5).</summary>
    public sealed class ShuttleVisitorTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        /// <summary>The one-lift loop (base at 1000, 300) with a hotel, and optionally a line from a stop 40 m from the hotel to one 60 m from the lift base.</summary>
        private static ResortNetwork Net(float2 hotel, bool shuttle, float busSeconds = 200f)
        {
            var stops = shuttle ? new[] { new NetworkStop(1, hotel + new float2(40f, 0f), "S1"), new NetworkStop(2, new float2(1000f, 240f), "S2") } : null;
            var buses = shuttle ? new[] { new NetworkBusEdge(7, 1, 2, busSeconds, 900f), new NetworkBusEdge(7, 2, 1, busSeconds, 900f) } : null;
            return ResortNetworkBuilder.Build(new[] { VisitorTestWorld.Lift(1, 1000f, 300f, 900f) },
                VisitorTestWorld.LoopZones().Slope(1, PisteColour.Blue, 1, 2), new[] { VisitorTestWorld.Hotel(1, hotel.x, hotel.y) },
                VisitorTestWorld.InValley, null, stops, buses);
        }

        private static (VisitorSystem System, FixedVisitorWorld World, List<(int Visitor, int Line, int From, int To)> Waits) Guests(float2 hotel, bool shuttle)
        {
            var world = new FixedVisitorWorld { Network = Net(hotel, shuttle) };
            world.AccommodationList.Add(new VisitorHome(VisitorHomeKind.Hotel, 1, hotel, 10, 75.0, "Hotel 1"));
            var system = new VisitorSystem();
            system.SetOpenToPublic(true);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            var waits = new List<(int, int, int, int)>();
            system.WaitForBus = (v, line, from, to) =>
            {
                waits.Add((v, line, from, to));
                return true;
            };
            system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 7, At(19.0, Day - 1));
            foreach (var v in system.Registry.All)
            {
                v.Skill = VisitorSkill.Intermediate;
            }

            return (system, world, waits);
        }

        private static bool AtTheLift(Visitor v) => v.State is VisitorState.Queueing or VisitorState.Riding or VisitorState.Skiing;

        [Test]
        public void WithoutAShuttle_EdgeCostsAreWalkingSeconds_SoRouteChoicesAreUnchanged()
        {
            var net = VisitorTestWorld.Loop(PisteColour.Blue, VisitorTestWorld.Hotel(1, 1000f, 200f), VisitorTestWorld.Lot(1, 1100f, 200f));
            Assert.IsNotEmpty(net.Edges);
            foreach (var e in net.Edges)
            {
                Assert.AreEqual(e.Length / net.WalkSpeed, e.Cost, 1e-3f, "every cost is its length at one speed: the same order as before");
            }
        }

        [Test]
        public void WhenTheBusIsQuicker_TheGuestRidesIt()
        {
            var (system, world, waits) = Guests(new float2(100f, 300f), true);
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(11.5), 10);
            var v = VisitorSim.All(system)[0];
            Assert.GreaterOrEqual(waits.Count, 1, "walked to the stop and queued for the line (again after a break at home, as no bus runs here): " + v.State);
            CollectionAssert.Contains(waits, (v.Id, 7, 1, 2), "from the hotel's stop to the lift's");
            Assert.AreEqual(VisitorState.AtBusStop, v.State);
            Assert.That(math.distance(v.Position, new float2(140f, 300f)), Is.LessThan(0.5f), "drawn at the stop");

            Assert.IsTrue(system.BoardedBus(v.Id));
            Assert.AreEqual(VisitorState.OnBus, v.State);
            Assert.IsFalse(v.IsOutside, "hidden inside the bus");
            system.LeftBus(v.Id, 2);
            Assert.That(math.distance(v.Position, new float2(1000f, 240f)), Is.LessThan(0.01f), "appears at the stop where they get off");
            VisitorSim.Run(system, world, At(11.5), At(11.75), 5);
            Assert.IsTrue(AtTheLift(v), "walked on from the stop to the lift: " + v.State);
        }

        [Test]
        public void WhenWalkingIsQuicker_TheGuestWalks()
        {
            var (system, world, waits) = Guests(new float2(1000f, 200f), true);
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(11.5), 10);
            Assert.IsEmpty(waits);
            Assert.IsTrue(AtTheLift(VisitorSim.All(system)[0]) || VisitorSim.All(system)[0].State == VisitorState.Walking, VisitorSim.All(system)[0].State.ToString());
        }

        [Test]
        public void AFarAwayHome_ReachesTheLiftOnlyByBus()
        {
            var far = new float2(300f, 800f); // outside the valley, no lift within walking reach
            var (alone, aloneWorld, none) = Guests(far, false);
            VisitorSim.Run(alone, aloneWorld, At(19.0, Day - 1), At(11.5), 10);
            Assert.AreEqual(VisitorState.InAccommodation, VisitorSim.All(alone)[0].State, "no way to a lift without the shuttle");
            Assert.IsEmpty(none);

            var (system, world, waits) = Guests(far, true);
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(11.5), 10);
            Assert.GreaterOrEqual(waits.Count, 1, "the line connects the hotel to the lift");
        }

        [Test]
        public void DeletingALine_DropsItsRidersAtTheNextStop_AndKeepsTheStops()
        {
            var (session, a, b) = ShuttleTests.TwoStops();
            var line = new Mogul.Simulation.Session.CreateShuttleLineCommand(new[] { a.Id, b.Id }).Execute(session).Line;
            ShuttleSystem.Respace(line, true);
            var riders = new ShuttleTests.Riders();
            session.Shuttle.Wait(1, line.Id, a.Id, b.Id);
            line.Buses[0].StopIndex = 1;
            line.Buses[0].Along = line.LoopLength - 1f; // just before A, on the way back from B
            var t0 = VisitorSystem.At(10, 8.0);
            session.Shuttle.Step(t0, t0 + 1, riders);
            Assert.AreEqual(1, line.Buses[0].Riders.Count, "boarded at A");
            session.Shuttle.Step(t0 + 1, t0 + 35, riders);
            Assert.AreEqual(1, line.Buses[0].Riders.Count, "on the way to B");
            Assert.IsTrue(session.Shuttle.DeleteLine(line, riders));
            Assert.AreEqual((1, b.Id), riders.Off[0], "off at the next stop");
            Assert.AreEqual(0, session.Shuttle.Lines.Count);
            Assert.AreEqual(2, session.Shuttle.Stops.Count, "the stops stay");
        }
    }
}
