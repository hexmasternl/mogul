using System;
using Mogul.Simulation.Statistics;
using NUnit.Framework;

namespace Mogul.Tests.Statistics
{
    /// <summary>Operating and carrying minutes and uptime per lift (game-play-statistics-panel task 1.5).</summary>
    public sealed class LiftUptimeStatisticsTests
    {
        [Test]
        public void Breakdown_For120Of480OpenMinutes_GivesAnUptimeOf75Percent()
        {
            var stats = new ResortStatistics(new DateTime(2027, 1, 14));
            for (var minute = 0; minute < 480; minute++)
            {
                var brokenDown = minute >= 200 && minute < 320;
                stats.CountLiftMinutes(1, 1, !brokenDown);
            }

            stats.OnNight(new DateTime(2027, 1, 14), 50.0, 40.0);
            var lift = stats.Days[0].LiftOf(1);
            Assert.AreEqual(480, lift.OperatingMinutes);
            Assert.AreEqual(360, lift.CarryingMinutes);
            Assert.AreEqual(0.75, lift.Uptime.Value, 1e-9);
        }

        [Test]
        public void ADayOnTheSession_CountsOperatingMinutesFrom0830To1730()
        {
            // game-play-lift-opening-hours task 4.3: the operating window is the lift hours, 540 minutes.
            var session = Mogul.Tests.Saving.SaveTestWorld.Rich(out _, out _);
            session.SetOpenToPublic(true);
            session.Maintenance.BreakdownScale = 0.0;
            var day = Mogul.Tests.Visitors.VisitorSim.DayOf(2027, 1, 12);
            session.Calendar.Set(Mogul.Simulation.Visitors.VisitorSystem.At(day, 8.0));
            var tow = session.Lifts.TowLifts[0].Id;
            Mogul.Tests.Lifts.LiftHoursOperationTests.RunUntil(session, Mogul.Simulation.Visitors.VisitorSystem.At(day, 12.0));
            var noon = session.Statistics.Today.LiftOf(tow);
            Assert.AreEqual(210, noon.OperatingMinutes, 1, "08:30 to 12:00");
            Assert.AreEqual(noon.OperatingMinutes, noon.CarryingMinutes, 1, "carrying all the time it is open");

            Mogul.Tests.Lifts.LiftHoursOperationTests.RunUntil(session, Mogul.Simulation.Visitors.VisitorSystem.At(day, 20.9));
            var evening = session.Statistics.Today.LiftOf(tow);
            Assert.AreEqual(540, evening.OperatingMinutes, 1, "08:30 to 17:30");
            Assert.AreEqual(1.0, evening.Uptime.Value, 0.01);
        }

        [Test]
        public void NoOperatingMinutes_IsNoData()
        {
            var figures = new LiftFigures { LiftId = 1 };
            Assert.IsNull(figures.Uptime);
            Assert.IsNull(figures.AverageWaitMinutes);
        }
    }
}
