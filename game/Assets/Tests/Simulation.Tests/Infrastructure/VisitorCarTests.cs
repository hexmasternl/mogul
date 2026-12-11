using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>
    /// Visitor cars on the main road (game-play-main-road-cars tasks 2.2 to 2.4): models, colours and ends, the lot chosen
    /// when the car enters, reserved bays, driving through and leaving at either end. The test road runs from (300, 0), the
    /// "west" end, to (300, 300), the other end.
    /// </summary>
    public sealed class VisitorCarTests
    {
        private const long Day = 10;

        private static void Run(GameSession session, long from, long to)
        {
            for (var t = from; t < to; t += 5)
            {
                session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, t, t + 5);
            }
        }

        /// <summary>A day group with no lot yet, as the generator makes it.</summary>
        private static VisitorGroup Pending(GameSession session, int size, double arriveHour)
        {
            var group = session.Visitors.Registry.AddGroup(new VisitorGroup
            {
                Kind = VisitorKind.DayVisitor,
                HomeKind = VisitorHomeKind.ParkingLot,
                HomeId = -1,
                StayStartDay = Day,
                StayDays = 1,
                ArriveAt = VisitorSystem.At(Day, arriveHour),
                LeaveAt = VisitorSystem.At(Day, 17.0),
            });
            for (var i = 0; i < size; i++)
            {
                session.Visitors.Registry.AddMember(group, new Visitor { Kind = VisitorKind.DayVisitor });
            }

            return group;
        }

        /// <summary>A second connected lot: its road leaves the main road at (300, 100) and runs west to x = 100.</summary>
        private static BuiltParkingLot SecondLot(GameSession session)
        {
            var lot = new BuildParkingLotCommand(new float2(100f, 84f), 0f).Execute(session).Lot;
            Assert.IsNotNull(lot);
            Assert.IsTrue(new BuildRoadCommand(new[] { new float2(300f, 100f), new float2(100f, 100f) }).Execute(session).Built);
            Assert.IsTrue(session.IsLotConnected(lot));
            return lot;
        }

        // --- 2.2 models, colours and ends ------------------------------------------------------------------------

        [Test]
        public void ASmallGroup_GetsASmallCar_AndALargeGroup_ALargeOne()
        {
            for (var id = 1; id <= 50; id++)
            {
                Assert.IsFalse(CarModels.IsLarge(new CarDraw(id, 3).Model), "a group of 3 comes in a small car");
                Assert.IsTrue(CarModels.IsLarge(new CarDraw(id, 7).Model), "a group of 7 comes in a large car");
                Assert.GreaterOrEqual(CarModels.SeatsOf(new CarDraw(id, 8).Model), 8);
            }
        }

        [Test]
        public void Variety_EverySmallTypeAppears_AndColoursVary_AndBothEndsAreUsed()
        {
            var models = new HashSet<CarModel>();
            for (var id = 1; id <= 200; id++)
            {
                models.Add(new CarDraw(id, 1 + id % 4).Model);
            }

            CollectionAssert.IsSubsetOf(CarModels.Small, models, "every small type in 200 groups of 1 to 4");
            Assert.That(Enumerable.Range(1, 100).Select(id => new CarDraw(id, 2).Colour).Distinct().Count(), Is.GreaterThanOrEqualTo(4), "colours");
            Assert.That(Enumerable.Range(1, 100).All(id => new CarDraw(id, 2).Colour is >= 0 and < InfrastructureTuning.CarPaletteSize));
            var ends = Enumerable.Range(1, 60).Select(id => new CarDraw(id, 2).EntryEnd).ToList();
            Assert.That(ends, Has.Member(0).And.Member(1), "cars enter at both ends");
            Assert.That(Enumerable.Range(1, 60).Select(id => new CarDraw(id, 2).ExitEnd), Has.Member(0).And.Member(1), "and leave at both");
        }

        [Test]
        public void TheSameGroup_AlwaysGetsTheSameCar()
        {
            var a = new CarDraw(42, 3);
            var b = new CarDraw(42, 3);
            Assert.AreEqual(a.Model, b.Model);
            Assert.AreEqual(a.Colour, b.Colour);
            Assert.AreEqual(a.EntryEnd, b.EntryEnd);
            Assert.AreEqual(a.ExitEnd, b.ExitEnd);
        }

        [Test]
        public void ACar_EntersAtItsEnd_AndKeepsItsColourFromArrivalToDeparture()
        {
            var (session, lot) = CarTests.ConnectedLot();
            var group = Pending(session, 3, 9.0);
            var draw = new CarDraw(group.Id, 3);
            Run(session, VisitorSystem.At(Day, 6.0), VisitorSystem.At(Day, 9.0) + 120); // a farther bay than planned: a little late
            var car = session.Cars.OfGroup(group.Id);
            Assert.IsNotNull(car);
            Assert.AreEqual(CarState.Parked, car.State);
            Assert.AreEqual(draw.EntryEnd, car.EntryEnd);
            Assert.That(math.distance(car.Route[0], session.Roads.MapEdgePointOf(draw.EntryEnd)), Is.LessThan(0.01f), "from its end of the main road");
            Assert.AreEqual(draw.Colour, car.Colour);
            Assert.AreEqual(draw.Model, car.Model);

            session.Visitors.Registry.RemoveGroup(group.Id); // the whole group has left
            Run(session, VisitorSystem.At(Day, 17.0), VisitorSystem.At(Day, 17.0) + 10);
            Assert.AreEqual(CarState.DrivingOut, car.State);
            Assert.AreEqual(draw.Colour, car.Colour, "the same colour on the way out");
            Assert.That(math.distance(car.Route[car.Route.Count - 1], session.Roads.MapEdgePointOf(car.ExitEnd)), Is.LessThan(0.01f),
                "it leaves at its exit end");
            Run(session, VisitorSystem.At(Day, 17.0) + 10, VisitorSystem.At(Day, 17.0) + 600);
            Assert.AreEqual(0, session.Cars.Cars.Count, "removed at the main road's end");
        }

        // --- 2.3 the lot is chosen when the car enters ---------------------------------------------------------------

        [Test]
        public void ACar_PicksTheConnectedLotNearestByRoad_FromItsEntryEnd()
        {
            var (session, near) = CarTests.ConnectedLot(); // RoadEnd (200, 215.5): 316 m from (300, 0), 184 m from (300, 300)
            var far = SecondLot(session);                   // RoadEnd (100, 99.5): 300 m from (300, 0), 400 m from (300, 300)
            for (var i = 0; i < 6; i++)
            {
                var group = Pending(session, 2, 9.0);
                Run(session, VisitorSystem.At(Day, 6.0) + i * 5, VisitorSystem.At(Day, 9.0) + 120 + i * 5);
                var car = session.Cars.OfGroup(group.Id);
                var expected = car.EntryEnd == 0 ? far : near;
                Assert.AreEqual(expected.Id, car.LotId, $"entering at end {car.EntryEnd}");
                Assert.AreEqual(expected.Id, group.HomeId, "the group's home is the chosen lot");
                Assert.That(math.distance(car.Position, expected.BayPosition(car.Bay)), Is.LessThan(0.01f), "parked in its reserved bay");
            }
        }

        [Test]
        public void AReservedBay_IsNotGivenToAnotherCar()
        {
            var (session, lot) = CarTests.ConnectedLot();
            for (var i = 0; i < lot.Spaces - 1; i++)
            {
                CarTests.DayGroup(session, lot, 7.0); // fills every bay but one
            }

            Run(session, VisitorSystem.At(Day, 6.0), VisitorSystem.At(Day, 7.5));
            Assert.AreEqual(lot.Spaces - 1, session.Cars.ParkedAt(lot.Id));

            var first = Pending(session, 2, 8.0);
            var second = Pending(session, 2, 8.0);
            Run(session, VisitorSystem.At(Day, 7.5), VisitorSystem.At(Day, 8.0));
            // Whichever car enters first (they may come from different ends) reserves the last bay; the other drives through.
            var parked = session.Cars.Cars.Where(c => (c.GroupId == first.Id || c.GroupId == second.Id) && c.LotId == lot.Id).ToList();
            Assert.AreEqual(1, parked.Count, "one car gets the last bay");
            Assert.AreEqual(lot.Spaces - 1, parked[0].Bay);
            var other = parked[0].GroupId == first.Id ? second : first;
            Assert.IsNull(session.Visitors.Registry.FindGroup(other.Id), "the other's group is turned away");
            Assert.AreEqual(2, session.Visitors.TurnedAwayToday);
        }

        [Test]
        public void TheLotsVisitorCapacity_CapsTheDay_AndTheRestIsTurnedAway()
        {
            var (session, lot) = CarTests.ConnectedLot();
            var groups = new List<VisitorGroup>();
            var total = 0;
            while (total < lot.Capacity + 40)
            {
                groups.Add(Pending(session, 8, 8.0 + groups.Count * 0.01));
                total += 8;
            }

            Run(session, VisitorSystem.At(Day, 6.0), VisitorSystem.At(Day, 10.0));
            var arrived = groups.Where(g => session.Visitors.Registry.FindGroup(g.Id) != null).Sum(g => g.Members.Count);
            Assert.LessOrEqual(arrived, lot.Capacity, "no more than the lot's visitor capacity");
            Assert.AreEqual(total - arrived, session.Visitors.TurnedAwayToday, "the rest is counted as turned away");
            Assert.That(groups.Where(g => session.Visitors.Registry.FindGroup(g.Id) != null), Has.All.Matches<VisitorGroup>(g => g.HomeId == lot.Id));
        }

        // --- 2.4 driving through ----------------------------------------------------------------------------------------

        [Test]
        public void NoLotWithRoom_TheCarDrivesThroughToTheOtherEnd_AndIsRemovedThere()
        {
            var session = RoadTests.Session();
            var group = Pending(session, 4, 9.0);
            var draw = new CarDraw(group.Id, 4);
            var raised = new List<DriveThrough>();
            session.Cars.DroveThrough += t => raised.Add(t);
            var spawnAt = VisitorSystem.At(Day, 9.0); // with no lot the planned drive is half the main road: it enters just before 09:00
            Run(session, spawnAt - 3600, spawnAt + 5);
            var car = session.Cars.Cars.Single();
            Assert.AreEqual(CarState.DrivingThrough, car.State);
            Assert.That(math.distance(car.Route[0], session.Roads.MapEdgePointOf(draw.EntryEnd)), Is.LessThan(0.01f));
            Assert.That(math.distance(car.Route[car.Route.Count - 1], session.Roads.MapEdgePointOf(1 - draw.EntryEnd)), Is.LessThan(0.01f),
                "it drives to the other end");
            Assert.AreEqual(DriveThroughReason.NoLot, raised.Single().Reason, "no parking at all");
            Assert.IsNull(session.Visitors.Registry.FindGroup(group.Id), "the group never arrives");
            Assert.AreEqual(4, session.Visitors.TurnedAwayToday);
            Run(session, spawnAt + 5, spawnAt + 120);
            Assert.AreEqual(0, session.Cars.Cars.Count, "removed at the other end");
        }

        [Test]
        public void ALotNotConnected_IsNotChosen()
        {
            var session = RoadTests.Session();
            var lot = new BuildParkingLotCommand(new float2(150f, 200f), 0f).Execute(session).Lot;
            Assert.IsNotNull(lot);
            Assert.IsFalse(session.IsLotConnected(lot));
            var raised = new List<DriveThrough>();
            session.Cars.DroveThrough += t => raised.Add(t);
            Pending(session, 2, 9.0);
            Run(session, VisitorSystem.At(Day, 6.0), VisitorSystem.At(Day, 9.0) + 120);
            Assert.AreEqual(DriveThroughReason.NoLot, raised.Single().Reason);
            Assert.AreEqual(0, session.Cars.ParkedAt(lot.Id));
        }

        [Test]
        public void EveryConnectedLotFull_DrivesThroughWithTheFullReason()
        {
            var (session, lot) = CarTests.ConnectedLot();
            for (var i = 0; i < lot.Spaces; i++)
            {
                CarTests.DayGroup(session, lot, 7.0);
            }

            Run(session, VisitorSystem.At(Day, 6.0), VisitorSystem.At(Day, 7.5));
            var raised = new List<DriveThrough>();
            session.Cars.DroveThrough += t => raised.Add(t);
            Pending(session, 4, 9.0);
            Run(session, VisitorSystem.At(Day, 7.5), VisitorSystem.At(Day, 9.0));
            Assert.AreEqual(DriveThroughReason.Full, raised.Single().Reason);
            Assert.AreEqual(lot.Id, raised.Single().FullLot.Id, "the full lot for Show me");
            Assert.AreEqual(4, session.Visitors.TurnedAwayToday);
        }
    }
}
