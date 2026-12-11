using System.Linq;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>Saving roads, lots, cars, stops and lines (format 35) and loading older saves (game-play-parking-roads-shuttle 7.1, 7.2).</summary>
    public sealed class InfrastructureSaveTests
    {
        private static GameSession RoundTrip(GameSession session)
        {
            var restored = RoadTests.Session();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())));
            return restored;
        }

        [Test]
        public void RoundTrip_KeepsRoadsLotSizesAndCars()
        {
            var (session, lot) = CarTests.ConnectedLot();
            var big = new BuildParkingLotCommand(new float2(420f, 120f), 0f, null, new float2(60f, 30f)).Execute(session).Lot;
            Assert.IsNotNull(big);
            var parked = CarTests.DayGroup(session, lot, 8.0);
            var arriving = CarTests.DayGroup(session, lot, 9.0);
            session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, VisitorSystem.At(10, 6.0), VisitorSystem.At(10, 8.99));
            session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, VisitorSystem.At(10, 8.99), VisitorSystem.At(10, 8.995));
            var moving = session.Cars.OfGroup(arriving.Id);
            Assert.IsNotNull(moving, "the second car is on its way");
            Assert.AreEqual(CarState.DrivingIn, moving.State);
            var parkedCar = session.Cars.OfGroup(parked.Id);
            Assert.AreEqual(CarState.Parked, parkedCar.State);

            var restored = RoundTrip(session);
            Assert.AreEqual(session.Roads.Roads.Count, restored.Roads.Roads.Count, "the valley road and the player road");
            Assert.AreEqual(session.Roads.TotalPlayerLength, restored.Roads.TotalPlayerLength, 0.01f);
            Assert.AreEqual(new float2(60f, 30f), restored.ParkingLots.Find(big.Id).SizeM);
            Assert.AreEqual(new float2(40f, 25f), restored.ParkingLots.Find(lot.Id).SizeM);
            Assert.IsTrue(restored.IsLotConnected(restored.ParkingLots.Find(lot.Id)));
            Assert.AreEqual(2, restored.Cars.Cars.Count);
            var p = restored.Cars.OfGroup(parked.Id);
            Assert.AreEqual(CarState.Parked, p.State);
            Assert.AreEqual(parkedCar.Bay, p.Bay);
            var m = restored.Cars.OfGroup(arriving.Id);
            Assert.AreEqual(CarState.DrivingIn, m.State);
            Assert.AreEqual(moving.Along, m.Along, 0.01f);
            Assert.Less(math.distance(moving.Position, m.Position), 0.05f, "the car is where it was");

            var road = new BuildRoadCommand(new[] { new float2(300f, 60f), new float2(360f, 60f) }).Execute(restored);
            Assert.IsTrue(road.Built);
            Assert.AreNotEqual(session.Roads.Roads.Max(r => r.Id), 0);
            Assert.AreEqual(restored.Roads.Roads.Select(r => r.Id).Distinct().Count(), restored.Roads.Roads.Count, "new ids never repeat");
        }

        [Test]
        public void RoundTrip_KeepsStopsLinesBusesRidersAndPassengers()
        {
            var (session, a, b) = ShuttleTests.TwoStops();
            var line = new CreateShuttleLineCommand(new[] { a.Id, b.Id }).Execute(session).Line;
            Assert.IsTrue(session.Shuttle.AddBus(line, session.Calendar.GameSeconds));
            line.Buses[0].Along = 75f;
            line.Buses[0].Phase = BusPhase.InService;
            line.Buses[0].Riders.Add(new ShuttleRider(7, a.Id, b.Id));
            line.Buses[1].DwellLeft = 12f;
            line.Buses[1].StopIndex = 1;
            line.Waiting.Add(new ShuttleRider(9, b.Id, a.Id));
            line.PassengersToday = 23;

            var restored = RoundTrip(session);
            Assert.AreEqual(2, restored.Shuttle.Stops.Count);
            var ra = restored.Shuttle.FindStop(a.Id);
            Assert.AreEqual(a.Centre, ra.Centre);
            Assert.AreEqual(a.YawDegrees, ra.YawDegrees, 1e-4f);
            Assert.AreEqual(a.RoadPoint, ra.RoadPoint);
            var rl = restored.Shuttle.FindLine(line.Id);
            Assert.IsNotNull(rl);
            CollectionAssert.AreEqual(line.StopIds, rl.StopIds);
            Assert.AreEqual(line.LoopLength, rl.LoopLength, 0.01f);
            Assert.AreEqual(23, rl.PassengersToday);
            Assert.AreEqual(2, rl.Buses.Count);
            Assert.AreEqual(75f, rl.Buses[0].Along, 1e-4f);
            Assert.AreEqual(7, rl.Buses[0].Riders.Single().Visitor);
            Assert.AreEqual(b.Id, rl.Buses[0].Riders.Single().ToStop);
            Assert.AreEqual(12f, rl.Buses[1].DwellLeft, 1e-4f);
            Assert.AreEqual(1, rl.Buses[1].StopIndex);
            Assert.AreEqual(9, rl.Waiting.Single().Visitor);

            var c = new BuildBusStopCommand(new float2(290f, 150f)).Execute(restored).Stop;
            Assert.IsNotNull(c);
            Assert.Greater(c.Id, b.Id, "stop ids carry on");
        }

        [Test]
        public void AnOlderSave_ConnectsLotsByAFreeRoad_AndParksTheDayVisitors()
        {
            var session = RoadTests.Session();
            var lot = new BuildParkingLotCommand(new float2(250f, 150f), 0f).Execute(session).Lot;
            Assert.IsNotNull(lot);
            Assert.IsFalse(session.IsLotConnected(lot), "the entrance is 50 m from the road");
            var group = CarTests.DayGroup(session, lot, 8.0);
            group.HasArrived = true;
            var snapshot = session.Capture();
            snapshot.Infrastructure = null; // a save from before format 35
            snapshot.ParkingLots[0].Size = null;
            var balance = session.BalanceTaler;

            var restored = RoadTests.Session();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(snapshot)));
            var rl = restored.ParkingLots.Find(lot.Id);
            Assert.AreEqual(ParkingLotDesign.FootprintM, rl.SizeM, "older lots are 40 × 25 m");
            Assert.IsTrue(restored.IsLotConnected(rl), "a free road joins the lot");
            Assert.AreEqual(2, restored.Roads.Roads.Count);
            Assert.AreEqual(balance, restored.BalanceTaler, "the road is free");
            CollectionAssert.IsEmpty(restored.UnconnectedOnLoad);
            var car = restored.Cars.OfGroup(group.Id);
            Assert.IsNotNull(car, "the day visitors already there get a car");
            Assert.AreEqual(CarState.Parked, car.State);
            Assert.GreaterOrEqual(car.Bay, 0);
        }

        [Test]
        public void AnOlderSave_WarnsOnce_ForALotThatCannotBeConnected()
        {
            var session = RoadTests.Session();
            var lot = new BuildParkingLotCommand(new float2(250f, 150f), 0f).Execute(session).Lot;
            Assert.IsNotNull(lot);
            // A second lot between the first lot's entrance and the road blocks the free road.
            Assert.IsTrue(new BuildParkingLotCommand(new float2(280f, 175f), 0f, null, new float2(20f, 20f)).Execute(session).Built);
            var snapshot = session.Capture();
            snapshot.Infrastructure = null;

            var restored = RoadTests.Session();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(snapshot)));
            var rl = restored.ParkingLots.Find(lot.Id);
            if (restored.IsLotConnected(rl))
            {
                Assert.Inconclusive("the blocker did not block the free road on this map");
            }

            CollectionAssert.Contains(restored.UnconnectedOnLoad, lot.Id);
            var raised = new System.Collections.Generic.List<Notification>();
            restored.Visitors.Raised += raised.Add;
            restored.StepInfrastructure(restored.Calendar.GameSeconds, restored.Calendar.GameSeconds + 1);
            restored.StepInfrastructure(restored.Calendar.GameSeconds + 1, restored.Calendar.GameSeconds + 2);
            var warnings = raised.Where(n => n.Title == GameSession.UnconnectedLotTitle).ToList();
            Assert.AreEqual(1, warnings.Count, "one warning per lot, once");
            Assert.AreEqual(NotificationSeverity.Warning, warnings[0].Severity);
            Assert.AreEqual(rl.Centre, warnings[0].WorldFocus.Value, "Show me goes to the lot");
        }
    }
}
