using System.Linq;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>Cars that won't pay the fee drive on (parking-fees "Cars that won't pay drive on"; game-play-parking-lot-upgrade 4.2).</summary>
    public sealed class FeeDriveOnTests
    {
        /// <summary>Steps the cars from 06:00 until a car that is not parked is on the road (or 09:30), so a short drive-through is still seen.</summary>
        private static void RunUntilACar(Mogul.Simulation.Session.GameSession session)
        {
            for (var t = VisitorSystem.At(ParkingFeeTests.Day, 6.0); t < VisitorSystem.At(ParkingFeeTests.Day, 9.5) && session.Cars.Cars.All(c => c.State == CarState.Parked); t += 5)
            {
                session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, t, t + 5);
            }
        }

        private static VisitorGroup GroupOfThree(Mogul.Simulation.Session.GameSession session, double hour, float tolerance)
        {
            var group = ParkingFeeTests.ChoosingGroup(session, hour, tolerance);
            for (var i = 0; i < 3; i++)
            {
                session.Visitors.Registry.AddMember(group, new Visitor());
            }

            return group;
        }

        [Test]
        public void TooExpensive_TheCarTurnsAtTheEntryRoad_AndDrivesOn()
        {
            var (session, lot) = CarTests.ConnectedLot();
            session.SetParkingFee(5); // 0 lifts: visitors pay up to Tl 3
            var turnedAway = session.Visitors.TurnedAwayToday;
            var group = GroupOfThree(session, 9.0, 1f);
            var groupId = group.Id;
            Car car = null;
            for (var t = VisitorSystem.At(ParkingFeeTests.Day, 6.0); t < VisitorSystem.At(ParkingFeeTests.Day, 9.5) && car == null; t += 5)
            {
                session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, t, t + 5);
                car = session.Cars.Cars.Count > 0 ? session.Cars.Cars[0] : null;
            }

            Assert.IsNotNull(car, "the car enters");
            Assert.AreEqual(CarState.TurningAway, car.State);
            Assert.AreEqual(-1, car.Bay, "no bay is reserved");
            Assert.AreEqual(0, session.Cars.FreeBay(lot), "every bay stays free");
            CollectionAssert.Contains(car.Route, lot.EntryRoadEnd, "it drives to the end of the entry road and turns there");
            var end = car.Route[car.Route.Count - 1];
            Assert.IsTrue(math.distance(end, session.Roads.MapEdgePointOf(0)) < 0.01f || math.distance(end, session.Roads.MapEdgePointOf(1)) < 0.01f,
                "and leaves at a main road end");
            Assert.IsNull(session.Visitors.Registry.FindGroup(groupId), "the group never arrives");
            Assert.AreEqual(turnedAway + 3, session.Visitors.TurnedAwayToday);
            Assert.AreEqual(1, session.FeeDriveOnsToday(lot.Id));
            Assert.AreEqual(1, session.ResortFeeDriveOnsToday);

            ParkingFeeTests.Run(session, 9.5, 11.0);
            Assert.AreEqual(0, session.Cars.Cars.Count, "removed at the main road end");
            Assert.AreEqual(0, session.Finance.Today.Of(Mogul.Simulation.Economy.Finance.FinanceCategory.Parking), "a car that drives on pays nothing");
        }

        [Test]
        public void FairFee_TheCarParks()
        {
            var (session, lot) = CarTests.ConnectedLot();
            var group = GroupOfThree(session, 9.0, 0.85f); // Tl 2 against Tl 3 × 0.85
            ParkingFeeTests.Run(session, 6.0, 9.5);
            var car = session.Cars.OfGroup(group.Id);
            Assert.IsNotNull(car);
            Assert.AreEqual(CarState.Parked, car.State);
            Assert.AreEqual(lot.Id, car.LotId);
            Assert.AreEqual(0, session.ResortFeeDriveOnsToday);
        }

        [Test]
        public void FullFirst_DrivesThrough_NoFeeDriveOn()
        {
            var session = RoadTests.Session(); // no connected lot: nothing has room
            session.SetParkingFee(50);
            GroupOfThree(session, 9.0, 1f);
            RunUntilACar(session);
            Assert.AreEqual(1, session.Cars.Cars.Count);
            Assert.AreEqual(CarState.DrivingThrough, session.Cars.Cars[0].State, "drives through as for a full resort");
            Assert.AreEqual(0, session.ResortFeeDriveOnsToday, "not a fee drive-on");
        }

        [Test]
        public void FullLot_DrivesThrough_NoFeeDriveOn()
        {
            var (session, lot) = CarTests.ConnectedLot();
            for (var i = 0; i < lot.Spaces; i++)
            {
                CarTests.DayGroup(session, lot, 7.0).HasArrived = true; // already parked
            }

            session.SetParkingFee(50);
            GroupOfThree(session, 9.0, 1f);
            RunUntilACar(session);
            var through = session.Cars.Cars.Count(c => c.State == CarState.DrivingThrough);
            Assert.AreEqual(1, through, "every lot is full: it drives through");
            Assert.AreEqual(0, session.ResortFeeDriveOnsToday);
        }

        [Test]
        public void TurningAway_IsTheSameAfterAReload()
        {
            var (session, lot) = CarTests.ConnectedLot();
            session.SetParkingFee(5);
            GroupOfThree(session, 9.0, 1f);
            Car car = null;
            for (var t = VisitorSystem.At(ParkingFeeTests.Day, 6.0); t < VisitorSystem.At(ParkingFeeTests.Day, 9.5) && car == null; t += 5)
            {
                session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, t, t + 5);
                car = session.Cars.Cars.Count > 0 ? session.Cars.Cars[0] : null;
            }

            Assert.IsNotNull(car);
            var restored = RoadTests.Session();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())));
            Assert.AreEqual(1, restored.Cars.Cars.Count);
            var again = restored.Cars.Cars[0];
            Assert.AreEqual(CarState.TurningAway, again.State);
            Assert.AreEqual(car.Along, again.Along, 0.01f);
            Assert.Less(math.distance(car.Position, again.Position), 0.05f, "the car is where it was");
            Assert.AreEqual(car.Route.Count, again.Route.Count, "the same way to the entry road and back");
            Assert.AreEqual(5, restored.ParkingFees.FeeTaler);
            Assert.AreEqual(session.ResortFeeDriveOnsToday, restored.ResortFeeDriveOnsToday);
            Assert.AreEqual(session.FeeDriveOnsToday(lot.Id), restored.FeeDriveOnsToday(lot.Id));
        }
    }
}
