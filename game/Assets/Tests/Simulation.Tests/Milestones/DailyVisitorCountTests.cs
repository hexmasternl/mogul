using Mogul.Simulation.Visitors;
using Mogul.Tests.Maintenance;
using NUnit.Framework;

namespace Mogul.Tests.Milestones
{
    /// <summary>The daily distinct-visitor counter (game-play-milestones task 1.3).</summary>
    public sealed class DailyVisitorCountTests
    {
        [Test]
        public void AVisitorPresentAllDay_CountsOnce_AndTheCountRestartsEachNight()
        {
            var count = new DailyVisitorCount();
            count.Record(7);
            count.Record(7); // seen again later the same day
            count.Record(8);
            Assert.AreEqual(2, count.TodayCount);

            count.CloseDay(new[] { 7 }); // 7 is a stay guest still here, 8 went home
            Assert.AreEqual(2, count.LastDayCount);
            Assert.AreEqual(1, count.TodayCount, "the new day starts with who is still in the resort");

            count.Record(7);
            count.CloseDay(new int[0]);
            Assert.AreEqual(1, count.LastDayCount, "the stay guest counts once on the second day too");
            Assert.AreEqual(0, count.TodayCount);
        }

        [Test]
        public void Session_ClosesTheVisitorDay_AtMidnight()
        {
            var session = MaintenanceTestWorld.Session();
            var visitors = session.Visitors.DailyVisitors;
            visitors.Record(1);
            visitors.Record(2);
            visitors.Record(3);
            session.Calendar.Set((session.Calendar.GameSeconds / 86_400 + 1) * 86_400 - 1);
            session.Step();
            Assert.AreEqual(3, visitors.LastDayCount);
            Assert.AreEqual(0, visitors.TodayCount, "nobody is in the resort");
        }
    }
}
