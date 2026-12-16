using Mogul.Simulation.Visitors;
using Mogul.Tests.Maintenance;
using Mogul.Tests.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>lift-opening-hours spec "One set of lift hours" (game-play-lift-opening-hours task 1.1, design D1).</summary>
    public sealed class LiftHoursTests
    {
        private static long Day => VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour) => VisitorSystem.At(Day, hour);

        [Test]
        public void DefaultHours_OpenAt0830_CloseAt1730_QueueFrom0800()
        {
            var session = MaintenanceTestWorld.Session();
            var hours = session.LiftHours;

            Assert.AreEqual(8f, hours.EarlyQueueHour);
            Assert.AreEqual(8.5f, hours.OpenHour);
            Assert.AreEqual(17.5f, hours.CloseHour);
            Assert.IsFalse(hours.IsOpen(At(8.25)), "closed at 08:15");
            Assert.IsTrue(hours.IsEarlyQueueing(At(8.25)), "early queueing at 08:15");
            Assert.IsFalse(hours.IsEarlyQueueing(At(7.9)), "no queueing before 08:00");
            Assert.IsTrue(hours.IsOpen(At(8.5)), "open at 08:30");
            Assert.IsTrue(hours.IsOpen(At(17.4)), "open at 17:24");
            Assert.IsFalse(hours.IsOpen(At(17.5)), "closed at 17:30");
            Assert.IsTrue(hours.IsAfterClosing(At(19.0)));
            Assert.AreEqual(At(8.5), hours.NextOpening(At(7.0)));
            Assert.AreEqual(At(8.5), hours.NextOpening(At(8.5)));
            Assert.AreEqual(VisitorSystem.At(Day + 1, 8.5), hours.NextOpening(At(19.0)));
            Assert.IsTrue(hours.OpensBetween(At(8.4), At(8.6)));
            Assert.IsFalse(hours.OpensBetween(At(8.5), At(9.0)), "the opening itself lies before the interval");
        }

        [Test]
        public void DefaultHours_VisitorDayFollowsThem()
        {
            var tuning = VisitorTuning.CreateDefault();

            Assert.AreEqual(17.5f, tuning.DayLeaveFromHour, "day visitors leave from closing time");
            Assert.AreEqual(19f, tuning.DayLeaveToHour);
            Assert.AreEqual(19f, tuning.StuckReturnHour);
            Assert.AreEqual(16f, tuning.LateArrivalHour, "late arrivals keep their own 16:00");
        }

        [Test]
        public void SharedValues_TuningTheClosingTime_MovesEveryReader()
        {
            var session = MaintenanceTestWorld.Session();
            session.VisitorTuning.LiftHours.CloseHour = 17f;
            session.Step();

            Assert.AreSame(session.VisitorTuning.LiftHours, session.LiftHours, "the session reads the tuning's hours");
            Assert.AreSame(session.LiftHours, session.Visitors.Tuning.LiftHours, "the visitors read the same hours");
            Assert.IsFalse(session.LiftHours.IsOpen(At(17.0)), "the lifts close at 17:00");
            Assert.AreEqual(17f, session.Visitors.Tuning.DayLeaveFromHour, "day visitors leave from 17:00");
        }

        [Test]
        public void Clone_CopiesTheHours()
        {
            var tuning = VisitorTuning.CreateDefault();
            var copy = tuning.Clone();
            copy.LiftHours.CloseHour = 16f;

            Assert.AreEqual(17.5f, tuning.LiftHours.CloseHour, "a clone does not share its hours");
        }
    }
}
