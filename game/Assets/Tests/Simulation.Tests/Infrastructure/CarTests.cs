using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>Day visitor cars (game-play-parking-roads-shuttle 3.1).</summary>
    public sealed class CarTests
    {
        private const long Day = 10;

        /// <summary>A test resort with a connected 40 × 25 m lot at (200, 200).</summary>
        public static (GameSession Session, BuiltParkingLot Lot) ConnectedLot()
        {
            var session = RoadTests.Session();
            var lot = new BuildParkingLotCommand(new float2(200f, 200f), 0f).Execute(session).Lot;
            Assert.IsTrue(new BuildRoadCommand(new[] { new float2(300f, 216f), new float2(200f, 216f) }).Execute(session).Built);
            Assert.IsTrue(session.IsLotConnected(lot));
            return (session, lot);
        }

        public static VisitorGroup DayGroup(GameSession session, BuiltParkingLot lot, double arriveHour) =>
            session.Visitors.Registry.AddGroup(new VisitorGroup
            {
                Kind = VisitorKind.DayVisitor,
                HomeKind = VisitorHomeKind.ParkingLot,
                HomeId = lot.Id,
                StayStartDay = Day,
                StayDays = 1,
                ArriveAt = VisitorSystem.At(Day, arriveHour),
                LeaveAt = VisitorSystem.At(Day, 17.0),
            });

        private static void Run(GameSession session, long from, long to)
        {
            for (var t = from; t < to; t += 5)
            {
                session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, t, t + 5);
            }
        }

        [Test]
        public void TheCar_ArrivesAtTheLotByTheGroupsArrivalTime_AndLeavesToTheMapEdge()
        {
            var (session, lot) = ConnectedLot();
            var group = DayGroup(session, lot, 9.0);
            var start = VisitorSystem.At(Day, 6.0);
            var arrive = VisitorSystem.At(Day, 9.0);
            Run(session, start, arrive - 10);
            var car = session.Cars.OfGroup(group.Id);
            Assert.IsNotNull(car, "the car is on its way");
            Assert.AreEqual(CarState.DrivingIn, car.State);
            Run(session, arrive - 10, arrive);
            Assert.AreEqual(CarState.Parked, car.State, "parked when the group steps out (08:00–10:00)");
            Assert.AreEqual(0, car.Bay);
            Assert.That(math.distance(car.Position, lot.BayPosition(0)), Is.LessThan(0.01f));
            Assert.AreEqual(1, session.Cars.ParkedAt(lot.Id));
            Assert.AreEqual(1, session.Cars.FreeBay(lot));

            session.Visitors.Registry.RemoveGroup(group.Id); // the whole group is back and gone
            Run(session, arrive, arrive + 5);
            Assert.AreEqual(CarState.DrivingOut, car.State);
            Assert.AreEqual(0, session.Cars.FreeBay(lot), "the bay is free once the car leaves");
            Run(session, arrive + 5, arrive + 600);
            Assert.AreEqual(0, session.Cars.Cars.Count, "removed at the map edge");
        }

        [Test]
        public void TwelveGroups_ParkTwelveCars()
        {
            var (session, lot) = ConnectedLot();
            for (var i = 0; i < 12; i++)
            {
                DayGroup(session, lot, 8.0 + i * 0.1);
            }

            Run(session, VisitorSystem.At(Day, 6.0), VisitorSystem.At(Day, 10.0));
            Assert.AreEqual(12, session.Cars.ParkedAt(lot.Id));
        }
    }
}
