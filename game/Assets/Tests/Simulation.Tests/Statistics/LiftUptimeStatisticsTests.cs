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
        public void NoOperatingMinutes_IsNoData()
        {
            var figures = new LiftFigures { LiftId = 1 };
            Assert.IsNull(figures.Uptime);
            Assert.IsNull(figures.AverageWaitMinutes);
        }
    }
}
