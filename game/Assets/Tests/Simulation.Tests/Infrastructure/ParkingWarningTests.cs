using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>The "No parking lot" and "Parking full" warnings (game-play-main-road-cars task 3.1, parking-lots spec).</summary>
    public sealed class ParkingWarningTests
    {
        private const long Day = 10;

        private static void Run(GameSession session, long from, long to)
        {
            for (var t = from; t < to; t += 5)
            {
                session.Cars.Step(session.Roads, session.ParkingLots, session.Visitors.Registry, t, t + 5);
            }
        }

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

        private static List<Notification> Listen(GameSession session)
        {
            var raised = new List<Notification>();
            session.Visitors.Raised += raised.Add;
            return raised;
        }

        /// <summary>Fills every bay of <paramref name="lot"/> with parked cars of groups that stay.</summary>
        private static void Fill(GameSession session, BuiltParkingLot lot)
        {
            for (var i = 0; i < lot.Spaces; i++)
            {
                CarTests.DayGroup(session, lot, 7.0);
            }

            Run(session, VisitorSystem.At(Day, 6.0), VisitorSystem.At(Day, 7.5));
        }

        [Test]
        public void NoLotsAtAll_RaisesOneNoParkingLotWarning_AtTheMainRoad()
        {
            var session = RoadTests.Session();
            var raised = Listen(session);
            for (var i = 0; i < 21; i++)
            {
                Pending(session, 2, 9.0);
            }

            Run(session, VisitorSystem.At(Day, 6.0), VisitorSystem.At(Day, 9.5));
            var warnings = raised.Where(n => n.Title == ParkingWarnings.NoLotTitle).ToList();
            Assert.AreEqual(1, warnings.Count, "once a day, however many cars drive through");
            Assert.AreEqual(NotificationSeverity.Warning, warnings[0].Severity);
            Assert.AreEqual(ParkingWarnings.NoLotsMessage, warnings[0].Message);
            Assert.That(session.Roads.DistanceTo(warnings[0].WorldFocus.Value), Is.LessThan(0.01f), "Show me goes to the main road");
            Assert.AreEqual(42, session.Visitors.TurnedAwayToday);
        }

        [Test]
        public void LotsButNoneConnected_SaysSo()
        {
            var session = RoadTests.Session();
            Assert.IsNotNull(new BuildParkingLotCommand(new float2(150f, 200f), 0f).Execute(session).Lot);
            var raised = Listen(session);
            Pending(session, 2, 9.0);
            Run(session, VisitorSystem.At(Day, 6.0), VisitorSystem.At(Day, 9.5));
            var warning = raised.Single(n => n.Title == ParkingWarnings.NoLotTitle);
            Assert.AreEqual(ParkingWarnings.NoneConnectedMessage, warning.Message);
        }

        [Test]
        public void AllLotsFull_RaisesParkingFull_WithShowMeAtTheLot()
        {
            var (session, lot) = CarTests.ConnectedLot();
            Fill(session, lot);
            var raised = Listen(session);
            Pending(session, 4, 9.0);
            Pending(session, 4, 9.2);
            Run(session, VisitorSystem.At(Day, 7.5), VisitorSystem.At(Day, 9.5));
            var warnings = raised.Where(n => n.Title == ParkingWarnings.FullTitle).ToList();
            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual(NotificationSeverity.Warning, warnings[0].Severity);
            Assert.AreEqual(lot.Centre, warnings[0].WorldFocus.Value);
            Assert.IsFalse(raised.Any(n => n.Title == ParkingWarnings.NoLotTitle));
        }

        [Test]
        public void RoomLeft_RaisesNoWarning()
        {
            var (session, full) = CarTests.ConnectedLot();
            Fill(session, full);
            var other = new BuildParkingLotCommand(new float2(100f, 84f), 0f).Execute(session).Lot;
            Assert.IsTrue(new BuildRoadCommand(new[] { new float2(300f, 100f), new float2(100f, 100f) }).Execute(session).Built);
            var raised = Listen(session);
            var group = Pending(session, 4, 9.0);
            Run(session, VisitorSystem.At(Day, 7.5), VisitorSystem.At(Day, 9.5));
            Assert.AreEqual(other.Id, group.HomeId, "it parks at the lot with free bays");
            Assert.IsEmpty(raised.Where(n => n.Title == ParkingWarnings.FullTitle || n.Title == ParkingWarnings.NoLotTitle));
        }

        [Test]
        public void EachWarning_IsRaisedOnceADay_AndAgainTheNextDay()
        {
            var warnings = new ParkingWarnings();
            Assert.IsTrue(warnings.TryRaise(DriveThroughReason.NoLot, 5));
            for (var i = 0; i < 20; i++)
            {
                Assert.IsFalse(warnings.TryRaise(DriveThroughReason.NoLot, 5));
            }

            Assert.IsTrue(warnings.TryRaise(DriveThroughReason.Full, 5), "the other warning counts separately");
            Assert.IsFalse(warnings.TryRaise(DriveThroughReason.Full, 5));
            Assert.IsTrue(warnings.TryRaise(DriveThroughReason.NoLot, 6), "again the next day");
            Assert.IsTrue(warnings.TryRaise(DriveThroughReason.Full, 6));
        }

        [Test]
        public void AfterLoading_ATodaysWarningIsNotRaisedAgain()
        {
            var (session, lot) = CarTests.ConnectedLot();
            Fill(session, lot);
            var raised = Listen(session);
            Pending(session, 4, 9.0);
            Run(session, VisitorSystem.At(Day, 7.5), VisitorSystem.At(Day, 9.5));
            Assert.AreEqual(1, raised.Count(n => n.Title == ParkingWarnings.FullTitle));

            var restored = RoadTests.Session();
            restored.RestoreFrom(session.Capture());
            Assert.AreEqual(session.ParkingWarnings.LastFullDay, restored.ParkingWarnings.LastFullDay, "the warning day is saved");
            var again = Listen(restored);
            Pending(restored, 4, 9.6);
            Run(restored, VisitorSystem.At(Day, 9.5), VisitorSystem.At(Day, 10.0));
            Assert.IsFalse(again.Any(n => n.Title == ParkingWarnings.FullTitle), "not raised a second time that day");
        }
    }
}
