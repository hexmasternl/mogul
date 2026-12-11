using System.Linq;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>Saving the main road's cars and counts in format 36 (game-play-main-road-cars task 5.1, visitor-cars spec).</summary>
    public sealed class MainRoadSaveTests
    {
        private const long Day = 10;

        private static GameSession RoundTrip(SaveSnapshot snapshot)
        {
            var restored = RoadTests.Session();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(snapshot)));
            return restored;
        }

        private static VisitorGroup WithMembers(GameSession session, VisitorGroup group, int size)
        {
            for (var i = 0; i < size; i++)
            {
                session.Visitors.Registry.AddMember(group, new Visitor { Kind = VisitorKind.DayVisitor });
            }

            return group;
        }

        [Test]
        public void RoundTrip_KeepsEachCarsModelColourStateAndPosition_AndTheTurnedAwayCount()
        {
            var (session, lot) = CarTests.ConnectedLot();
            var parked = WithMembers(session, CarTests.DayGroup(session, lot, 8.0), 2);
            var arriving = WithMembers(session, CarTests.DayGroup(session, lot, 9.0), 7);
            session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, VisitorSystem.At(Day, 6.0), VisitorSystem.At(Day, 8.99));
            session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, VisitorSystem.At(Day, 8.99), VisitorSystem.At(Day, 8.995));
            Assert.AreEqual(CarState.Parked, session.Cars.OfGroup(parked.Id).State);
            Assert.AreEqual(CarState.DrivingIn, session.Cars.OfGroup(arriving.Id).State);
            var through = session.Cars.Restore(session.Roads, null, 9_999, 0, CarState.DrivingThrough, 80f, CarModel.Van, 4, 0, 0);
            Assert.AreEqual(CarState.DrivingThrough, through.State);
            session.Visitors.CountTurnedAway(Day, 6);

            var restored = RoundTrip(session.Capture());
            Assert.AreEqual(3, restored.Cars.Cars.Count, "parked, driving in and driving through");
            foreach (var before in session.Cars.Cars)
            {
                var after = restored.Cars.Cars.Single(c => c.GroupId == before.GroupId);
                Assert.AreEqual(before.Model, after.Model, "model of " + before.GroupId);
                Assert.AreEqual(before.Colour, after.Colour, "colour of " + before.GroupId);
                Assert.AreEqual(before.State, after.State, "state of " + before.GroupId);
                Assert.AreEqual(before.EntryEnd, after.EntryEnd);
                Assert.AreEqual(before.ExitEnd, after.ExitEnd);
                Assert.Less(math.distance(before.Position, after.Position), 0.05f, "position of " + before.GroupId);
            }

            Assert.AreEqual(CarModel.Van, restored.Cars.Cars.Single(c => c.GroupId == 9_999).Model);
            Assert.AreEqual(6, restored.Visitors.TurnedAwayToday);
            Assert.AreEqual(Day, restored.Visitors.TurnedAwayDay);
        }

        [Test]
        public void AnOlderSave_GivesParkedCarsAFittingModel_AndAColourFromThePalette()
        {
            var (session, lot) = CarTests.ConnectedLot();
            var small = WithMembers(session, CarTests.DayGroup(session, lot, 8.0), 3);
            var large = WithMembers(session, CarTests.DayGroup(session, lot, 8.1), 7);
            session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, VisitorSystem.At(Day, 6.0), VisitorSystem.At(Day, 9.5));
            Assert.AreEqual(CarState.Parked, session.Cars.OfGroup(small.Id).State);
            Assert.AreEqual(CarState.Parked, session.Cars.OfGroup(large.Id).State);
            var snapshot = session.Capture();
            foreach (var car in snapshot.Infrastructure.Cars)
            {
                car.Model = -1; // format 35 had no model, colour or ends
                car.Colour = -1;
                car.EntryEnd = 0;
                car.ExitEnd = -1;
            }

            snapshot.Infrastructure.MainRoad = false;
            var restored = RoundTrip(snapshot);
            var s = restored.Cars.OfGroup(small.Id);
            var l = restored.Cars.OfGroup(large.Id);
            Assert.AreEqual(CarState.Parked, s.State);
            Assert.IsFalse(CarModels.IsLarge(s.Model), "a group of 3 gets a small car");
            Assert.AreEqual(CarModel.Van, l.Model, "a group of 7 needs the large car");
            Assert.AreEqual(new CarDraw(small.Id, 3).Model, s.Model, "the model drawn from the group");
            foreach (var car in new[] { s, l })
            {
                Assert.That(car.Colour, Is.InRange(0, InfrastructureTuning.CarPaletteSize - 1), "a colour from the palette");
                Assert.That(car.ExitEnd, Is.InRange(0, 1), "an exit end");
            }
        }
    }
}
