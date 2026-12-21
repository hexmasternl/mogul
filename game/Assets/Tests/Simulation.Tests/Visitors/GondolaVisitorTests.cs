using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Visitors on gondolas: legs both ways, mid-stations and the way down (gondola task 6.1, specs/visitor-movement).</summary>
    public sealed class GondolaVisitorTests
    {
        private const int Gondola = 5;
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour) => VisitorSystem.At(Day, hour);

        private static readonly float2 BasePoint = new float2(1000f, 290f);
        private static readonly float2 MidPoint = new float2(1000f, 600f);
        private static readonly float2 TopPoint = new float2(1000f, 908f);

        /// <summary>The legs of gondola 5 from (1000, 290) to (1000, 908), through (1000, 600) with a mid-station.</summary>
        private static List<NetworkLift> Legs(bool mid)
        {
            var points = mid ? new[] { BasePoint, MidPoint, TopPoint } : new[] { BasePoint, TopPoint };
            var legs = new List<NetworkLift>();
            foreach (var (from, to) in GondolaLegs.Of(points.Length))
            {
                legs.Add(new NetworkLift(GondolaLegs.Id(Gondola, from, to), "Gondola 8 1", points[from], points[to], 2400f, 6f,
                    NetworkLiftKind.Gondola, Gondola, from, to, to < from));
            }

            return legs;
        }

        private static int Up(bool mid) => GondolaLegs.Id(Gondola, 0, mid ? 2 : 1);

        private static int Down(bool mid) => GondolaLegs.Id(Gondola, mid ? 2 : 1, 0);

        private static ResortNetwork Build(List<NetworkLift> lifts, FakeSlopes slopes) =>
            ResortNetworkBuilder.Build(lifts, slopes, new[] { VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y) },
                VisitorTestWorld.InValley);

        /// <summary>Top zone 1 with one slope of <paramref name="colour"/> down to bottom zone 2 by the base.</summary>
        private static ResortNetwork TopOnly(PisteColour colour, bool legs = true) =>
            Build(legs ? Legs(false) : new List<NetworkLift>(),
                new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 280f).Slope(1, colour, 1, 2));

        /// <summary>Steps with motion at game speed (as a session at 1×), so rides and walks finish within the test hours.</summary>
        private static void Run(VisitorSystem system, IVisitorWorld world, long from, long to, long step = 5, System.Action<long> each = null)
        {
            for (var t = from; t < to;)
            {
                var next = System.Math.Min(to, t + step);
                system.Step(world, t, next, next - t);
                t = next;
                each?.Invoke(t);
            }
        }

        private static (VisitorSystem, FixedVisitorWorld) World(ResortNetwork network)
        {
            var (system, world) = VisitorSim.HotelWorld(40, network);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            return (system, world);
        }

        private static Visitor Guest(VisitorSystem system, FixedVisitorWorld world, VisitorSkill skill)
        {
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 7, VisitorSystem.At(Day - 1, 19.0));
            var v = system.Registry.Find(group.Members[0]);
            v.Skill = skill;
            return v;
        }

        [Test]
        public void ABeginner_MayTakeAGondolaToARedOnlyTop_ButNotAChairlift()
        {
            var lifts = Legs(false);
            lifts.Add(VisitorTestWorld.Lift(2, 1500f, 300f, 900f));
            var slopes = new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 280f).Slope(1, PisteColour.Red, 1, 2)
                .Zone(3, 1500f, 908f).Zone(4, 1500f, 280f).Slope(2, PisteColour.Red, 3, 4);
            var net = Build(lifts, slopes);

            Assert.IsTrue(net.LiftAllowed(Up(false), VisitorSkill.Beginner), "they can ride the gondola down again");
            Assert.IsFalse(net.LiftAllowed(2, VisitorSkill.Beginner), "a red-only top without a ride down");

            var (system, world) = World(net);
            var v = Guest(system, world, VisitorSkill.Beginner);
            system.DropAt(world, v.Id, net.Zone(2), At(10.0));
            var rodeUp = false;
            var rodeDown = false;
            Run(system, world, At(10.0), At(11.5), 5, _ =>
            {
                rodeUp |= v.State == VisitorState.Riding && v.LiftId == Up(false);
                rodeDown |= v.State == VisitorState.Riding && v.LiftId == Down(false);
                Assert.IsFalse(v.State == VisitorState.Skiing, "never on the red slope");
            });

            Assert.IsTrue(rodeUp, "queued for and rode the gondola up");
            Assert.IsTrue(rodeDown, "and rode it down again");
        }

        [Test]
        public void AtClosing_AVisitorAtTheTopWithOnlyABlackSlope_RidesDownAndWalksHome()
        {
            var net = TopOnly(PisteColour.Black);
            var (system, world) = World(net);
            var v = Guest(system, world, VisitorSkill.Intermediate);
            system.DropAt(world, v.Id, net.Zone(1), At(17.5));
            var rodeDown = false;
            Run(system, world, At(17.5), At(19.5), 5,_ => rodeDown |= v.State == VisitorState.Riding && v.LiftId == Down(false));

            Assert.IsTrue(rodeDown, "down with the gondola");
            Assert.AreEqual(VisitorState.InAccommodation, v.State, "and home");
            Assert.AreEqual(0, system.StuckToday);
        }

        [Test]
        public void AnExpertAtTheTop_SkisTheBlackSlope_RatherThanRidingDown()
        {
            var net = TopOnly(PisteColour.Black);
            var (system, world) = World(net);
            var v = Guest(system, world, VisitorSkill.Expert);
            system.DropAt(world, v.Id, net.Zone(1), At(11.0));

            Assert.AreEqual(VisitorState.Skiing, v.State);
        }

        [Test]
        public void ATopWithoutAZone_StillHasItsWayDown()
        {
            var net = Build(Legs(false), new FakeSlopes().Zone(2, 1000f, 280f));
            Assert.IsTrue(net.LiftAllowed(Up(false), VisitorSkill.Beginner));
            var top = net.LiftExit(Up(false));
            var (system, world) = World(net);
            var v = Guest(system, world, VisitorSkill.Beginner);
            system.DropAt(world, v.Id, top, At(17.5));
            Run(system, world, At(17.5), At(19.0), 5);

            Assert.AreEqual(VisitorState.InAccommodation, v.State);
        }

        [Test]
        public void AnIntermediate_GetsOffAtTheMidStation_ForItsBlueSlope()
        {
            var slopes = new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 280f).Zone(3, 1010f, 600f)
                .Slope(1, PisteColour.Black, 1, 2).Slope(2, PisteColour.Blue, 3, 2);
            var net = Build(Legs(true), slopes);
            var (system, world) = World(net);
            var v = Guest(system, world, VisitorSkill.Intermediate);
            system.DropAt(world, v.Id, net.Zone(2), At(10.0));
            var toMid = false;
            var skiedBlue = false;
            Run(system, world, At(10.0), At(11.0), 5, _ =>
            {
                toMid |= v.State == VisitorState.Riding && v.LiftId == GondolaLegs.Id(Gondola, 0, 1);
                var e = net.Edge(v.Edge);
                skiedBlue |= v.State == VisitorState.Skiing && e != null && e.RefId == 2;
                Assert.IsFalse(v.State == VisitorState.Skiing && e != null && e.RefId == 1, "never on the black slope");
            });

            Assert.IsTrue(toMid, "rode to the mid-station");
            Assert.IsTrue(skiedBlue, "and skied the blue slope from there");
        }

        [Test]
        public void AGreenSlopeEndingAtTheMidStation_LeadsIntoItsQueuesBothWays()
        {
            // Slope 1 bends round the mid-station zone: a zone on its run would give a way on along it
            // (game-play-visitor-stuck-routing design §2), which a visitor takes before a lift.
            var slopes = new FakeSlopes().Zone(1, 1000f, 908f).Zone(2, 1000f, 280f).Zone(3, 1010f, 600f).Zone(4, 1300f, 800f)
                .SlopeVia(1, PisteColour.Green, 1, 2, new float2(900f, 600f)).Slope(3, PisteColour.Green, 4, 3);
            var net = Build(Legs(true), slopes);
            var mid = net.Zone(3);
            var targets = new HashSet<int>();
            foreach (var ei in net.Nodes[mid].Out)
            {
                var to = net.Nodes[net.Edges[ei].To];
                if (to.Kind == NetworkNodeKind.LiftBase)
                {
                    targets.Add(to.RefId);
                }
            }

            CollectionAssert.AreEquivalent(new[] { GondolaLegs.Id(Gondola, 1, 2), GondolaLegs.Id(Gondola, 1, 0) }, targets);

            var (system, world) = World(net);
            var v = Guest(system, world, VisitorSkill.Beginner);
            system.DropAt(world, v.Id, net.Zone(4), At(10.0));
            var queuedAtMid = false;
            Run(system, world, At(10.0), At(10.5), 5, _ =>
                queuedAtMid |= v.State == VisitorState.Queueing && system.Queues.TryGetValue(GondolaLegs.Id(Gondola, 1, 2), out var q) && q.Contains(v.Id));

            Assert.IsTrue(queuedAtMid, "skied to the mid-station and queued to ride on");
        }

        [Test]
        public void WhileTheGondolaIsStopped_AVisitorAtTheTopSkisTheBlackSlope_InsteadOfGettingStuck()
        {
            // An open slope of any colour is a way on (game-play-visitor-stuck-routing design §6): no longer stuck at the top.
            var stopped = TopOnly(PisteColour.Black, false);
            var (system, world) = World(stopped);
            var v = Guest(system, world, VisitorSkill.Intermediate);
            system.DropAt(world, v.Id, stopped.Zone(1), At(11.0));
            Assert.AreEqual(VisitorState.Skiing, v.State, "down the black slope, the only way on");
            Run(system, world, At(11.0), At(11.0) + 360, 5, _ => Assert.AreNotEqual(VisitorState.Stuck, v.State));
            Assert.IsTrue(System.Linq.Enumerable.Any(v.Thoughts.Items, x => x.Kind == ThoughtKind.TooDifficult), "complaining it is too difficult");
        }

        [Test]
        public void WhileTheGondolaRuns_AVisitorAtTheTopRidesDown_RatherThanSkiTheBlackSlope()
        {
            var running = TopOnly(PisteColour.Black);
            var (system, world) = World(running);
            var v = Guest(system, world, VisitorSkill.Intermediate);
            system.DropAt(world, v.Id, running.Zone(1), At(11.0));
            var rodeDown = false;
            Run(system, world, At(11.0), At(12.0), 5, _ => rodeDown |= v.State == VisitorState.Riding && v.LiftId == Down(false));
            Assert.IsTrue(rodeDown, "rides the gondola down");
        }

        [Test]
        public void InASession_TheGondolaJoinsAsLegs_AndLeavesTheNetworkWhileStopped()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0;
            session.Calendar.Set(At(10.0)); // inside the lift hours (game-play-lift-opening-hours)
            var gondola = GondolaMaintenanceTests.Gondola(session, new float2(800f, 400f));
            var net = session.VisitorWorld.Network;
            var up = GondolaLegs.Id(gondola.Id, 0, 1);
            var down = GondolaLegs.Id(gondola.Id, 1, 0);
            Assert.IsTrue(net.Lifts.ContainsKey(up));
            Assert.IsTrue(net.Lifts.ContainsKey(down));
            Assert.IsTrue(net.Lifts[down].Down);
            Assert.IsFalse(net.Lifts.ContainsKey(gondola.Id), "the gondola itself is not a network lift");

            var carriers = session.VisitorWorld.Carriers(up);
            Assert.AreEqual(gondola.CabinCount, carriers.CarrierCount);
            var crossed = new List<int>();
            for (var i = 0; i < 300 && crossed.Count == 0; i++)
            {
                session.Step();
                carriers.CrossedLoading(crossed);
            }

            Assert.Greater(crossed.Count, 0, "cabins pass the base boarding point");
            var cabin = crossed[0];
            Assert.IsTrue(carriers.SetRiders(cabin, 8));
            Assert.AreEqual(0, session.VisitorWorld.Carriers(down).FreePlaces(cabin), "the legs share the cabin's places");
            Assert.IsFalse(session.VisitorWorld.Carriers(down).SetRiders(cabin, 1));

            gondola.Stop();
            net = session.VisitorWorld.Network;
            Assert.IsFalse(net.Lifts.ContainsKey(up), "a stopped gondola has no legs");
            gondola.Start();
            Assert.IsTrue(session.VisitorWorld.Network.Lifts.ContainsKey(up));
        }
    }
}
