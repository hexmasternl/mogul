using System.Collections.Generic;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>Bus stops, shuttle lines and the buses (game-play-parking-roads-shuttle 4.1–4.3).</summary>
    public sealed class ShuttleTests
    {
        private const long Day = 10;

        /// <summary>Riders that always get on and remember who got off where.</summary>
        public sealed class Riders : IShuttleRiders
        {
            public readonly List<(int Visitor, int Stop)> Off = new List<(int, int)>();
            public readonly List<int> On = new List<int>();

            public bool BoardedBus(int visitorId)
            {
                On.Add(visitorId);
                return true;
            }

            public void LeftBus(int visitorId, int stopId) => Off.Add((visitorId, stopId));
        }

        /// <summary>The road test map with stops A (z 50) and B (z 250) beside the valley road, 200 m apart.</summary>
        public static (GameSession Session, BusStop A, BusStop B) TwoStops()
        {
            var session = Unlocked();
            var a = new BuildBusStopCommand(new float2(310f, 50f)).Execute(session).Stop;
            var b = new BuildBusStopCommand(new float2(310f, 250f)).Execute(session).Stop;
            Assert.IsNotNull(a);
            Assert.IsNotNull(b);
            return (session, a, b);
        }

        /// <summary>The road test map with the shuttle researched.</summary>
        public static GameSession Unlocked()
        {
            var session = RoadTests.Session();
            Assert.IsTrue(session.Research.Invent(InfrastructureItems.ShuttleResearchId));
            return session;
        }

        [Test]
        public void TheShuttle_IsResearched_RoadsAndLotsAreNot()
        {
            var session = RoadTests.Session();
            Assert.IsTrue(session.IsUnlocked(InfrastructureItems.Road), "roads are in the start set");
            Assert.IsTrue(session.IsUnlocked(ParkingLotDesign.Id));
            Assert.IsFalse(session.IsUnlocked(InfrastructureItems.BusStop));
            Assert.IsFalse(session.IsUnlocked(InfrastructureItems.ShuttleLine));
            Assert.AreEqual(Mogul.Simulation.Economy.AffordabilityKind.Locked, new BuildBusStopCommand(new float2(308f, 100f)).Execute(session).Affordability.Kind);
            Assert.IsTrue(session.Research.Invent(InfrastructureItems.ShuttleResearchId));
            Assert.IsTrue(session.IsUnlocked(InfrastructureItems.BusStop));
            Assert.IsTrue(session.IsUnlocked(InfrastructureItems.ShuttleLine));
            CollectionAssert.IsEmpty(Mogul.Simulation.Research.ResearchTreeValidator.Check(Mogul.Simulation.Research.ResearchCatalogue.Tree), "the tree stays consistent");
        }

        private static ShuttleLine Line(GameSession session, params int[] stops)
        {
            var result = new CreateShuttleLineCommand(stops).Execute(session);
            Assert.IsTrue(result.Built, result.Issue);
            ShuttleSystem.Respace(result.Line, true);
            return result.Line;
        }

        [Test]
        public void AStop_SnapsBesideARoad_AndIsCharged()
        {
            var session = Unlocked();
            var plan = session.CheckBusStop(new float2(308f, 100f));
            Assert.IsTrue(plan.IsValid, plan.Issue.ToString());
            Assert.AreEqual(305.5f, plan.Centre.x, 0.01f, "beside the 6 m road, not on it");
            Assert.AreEqual(300f, plan.RoadPoint.x, 0.01f);
            Assert.AreEqual(BusStopIssue.NotByRoad, session.CheckBusStop(new float2(200f, 100f)).Issue);
            Assert.AreEqual("Must stand by a road", BusStopIssueText.Format(BusStopIssue.NotByRoad));
            var before = session.BalanceTaler;
            var built = new BuildBusStopCommand(new float2(308f, 100f)).Execute(session);
            Assert.IsTrue(built.Built);
            Assert.AreEqual(session.Prices.Infrastructure.BusStopTaler, before - session.BalanceTaler);
            Assert.AreEqual(BusStopIssue.SpaceTaken, session.CheckBusStop(new float2(308f, 102f)).Issue, "no overlap");
        }

        [Test]
        public void ALine_IsCreatedWithOneBus_LoopsBack_AndNeedsARoad()
        {
            var (session, a, b) = TwoStops();
            Assert.IsTrue(new BuildRoadCommand(new[] { new float2(300f, 150f), new float2(400f, 150f) }).Execute(session).Built);
            var c = new BuildBusStopCommand(new float2(395f, 158f)).Execute(session).Stop;
            var before = session.BalanceTaler;
            var line = Line(session, a.Id, b.Id, c.Id);
            Assert.AreEqual(session.Prices.Infrastructure.BusTaler, before - session.BalanceTaler, "the bus is bought");
            Assert.AreEqual(1, line.Buses.Count);
            Assert.AreEqual(200f + 195f + 195f, line.LoopLength, 0.5f, "A to B, B to C and back from C to A");
            Assert.That(math.distance(line.Loop[line.Loop.Count - 1], a.RoadPoint), Is.LessThan(0.01f), "the loop ends at the first stop");

            session.Roads.Add(new[] { new float2(500f, 100f), new float2(500f, 300f) }); // a road joined to nothing
            var d = new BuildBusStopCommand(new float2(506f, 200f)).Execute(session).Stop;
            Assert.AreEqual(BusStopIssueText.NoRoadBetween, session.CheckLineStop(b.Id, d.Id));
            Assert.AreEqual("No road between these stops", new CreateShuttleLineCommand(new[] { a.Id, d.Id }).Execute(session).Issue);
        }

        [Test]
        public void AddingAndRemovingBuses_DoublesAndHalvesTheRunningCost()
        {
            var (session, a, b) = TwoStops();
            var line = Line(session, a.Id, b.Id);
            var perBus = session.Prices.Infrastructure.BusRunningPerHourTaler;
            var one = session.RunningCostPerHourTaler();
            Assert.IsTrue(new AddBusCommand(line.Id).Execute(session).IsOk);
            Assert.AreEqual(2, line.Buses.Count);
            Assert.AreEqual(one + perBus, session.RunningCostPerHourTaler(), 1e-6, "the line's running cost doubles");
            ShuttleSystem.Respace(line, true); // as at 07:30 (the session's clock may stand outside service hours)
            Assert.AreEqual(line.LoopLength / 2f, line.Buses[1].Along, 0.01f, "spaced evenly");
            Assert.IsTrue(session.Shuttle.RemoveBus(line, session.Calendar.GameSeconds, new Riders()));
            Assert.AreEqual(one, session.RunningCostPerHourTaler(), 1e-6, "and halves again");
            Assert.IsFalse(session.Shuttle.RemoveBus(line, session.Calendar.GameSeconds, new Riders()), "a line keeps one bus");
        }

        [Test]
        public void ABus_Dwells30sAtAStop_AndAFullBusLeavesVisitorsWaiting()
        {
            var (session, a, b) = TwoStops();
            var line = Line(session, a.Id, b.Id);
            var riders = new Riders();
            for (var i = 0; i < 41; i++)
            {
                Assert.IsTrue(session.Shuttle.Wait(1000 + i, line.Id, b.Id, a.Id));
            }

            var t0 = VisitorSystem.At(Day, 8.0);
            var bus = line.Buses[0];
            session.Shuttle.Step(t0, t0 + 30, riders);
            Assert.AreEqual(200f, bus.Along, 0.01f, "at B after 24 s of driving");
            Assert.AreEqual(24f, bus.DwellLeft, 0.01f, "dwelling 30 s");
            Assert.AreEqual(40, bus.Riders.Count, "40 seats");
            Assert.AreEqual(1, line.Waiting.Count, "the 41st waits for the next bus");
            Assert.AreEqual(40, line.PassengersToday);
            session.Shuttle.Step(t0 + 30, t0 + 60, riders);
            Assert.AreEqual(200f + 6f * InfrastructureTuning.BusSpeed, bus.Along, 0.01f, "left after the dwell");
            session.Shuttle.Step(t0 + 60, t0 + 90, riders);
            Assert.AreEqual(40, riders.Off.Count, "everyone got off at A");
        }

        [Test]
        public void AtTheEndOfService_BusesFinishAndReturn_TheSameAtEverySpeed()
        {
            (BusPhase, float, int, int) RunAt(long step)
            {
                var (session, a, b) = TwoStops();
                var line = Line(session, a.Id, b.Id);
                var riders = new Riders();
                for (var i = 0; i < 5; i++)
                {
                    session.Shuttle.Wait(2000 + i, line.Id, b.Id, a.Id);
                }

                var from = VisitorSystem.At(Day, 18.48);
                var to = VisitorSystem.At(Day, 19.0);
                for (var t = from; t < to; t += step)
                {
                    session.Shuttle.Step(t, System.Math.Min(to, t + step), riders);
                }

                var bus = line.Buses[0];
                return (bus.Phase, bus.Along, bus.Riders.Count, riders.Off.Count);
            }

            var slow = RunAt(1);
            var fast = RunAt(600);
            Assert.AreEqual(slow, fast, "identical at 1× and at the fastest speed");
            Assert.AreEqual(BusPhase.Waiting, slow.Item1, "waiting at the first stop after service");
            Assert.AreEqual(0f, slow.Item2, 0.01f);
            Assert.AreEqual(0, slow.Item3, "nobody stays on board");
            Assert.AreEqual(5, slow.Item4, "riders got off at the next stop");
        }
    }
}
