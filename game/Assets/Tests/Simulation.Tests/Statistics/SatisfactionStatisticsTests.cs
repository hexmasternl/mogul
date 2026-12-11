using System;
using Mogul.Simulation.Statistics;
using NUnit.Framework;

namespace Mogul.Tests.Statistics
{
    /// <summary>Reputation, resort value and day ratings in the day entry (game-play-statistics-panel task 1.3).</summary>
    public sealed class SatisfactionStatisticsTests
    {
        [Test]
        public void NoRatingsYet_IsReportedAsNoRatings_NotZero()
        {
            var stats = new ResortStatistics(new DateTime(2027, 1, 14));
            stats.OnNight(new DateTime(2027, 1, 14), 50.0, 40.0);

            Assert.AreEqual(0, stats.Days[0].RatedVisitors);
            Assert.IsNull(stats.Days[0].AverageDayRating);
        }

        [Test]
        public void ADayWithTwoRatings_AveragesThem()
        {
            var session = ResortStatisticsTests.NewSession(new DateTime(2027, 1, 14, 12, 0, 0));
            session.Statistics.RecordDayRating(60.0);
            session.Statistics.RecordDayRating(80.0);
            ResortStatisticsTests.RunUntil(session, new DateTime(2027, 1, 15, 0, 10, 0));

            var day = session.Statistics.Days[0];
            Assert.AreEqual(2, day.RatedVisitors);
            Assert.AreEqual(140.0, day.DayRatingSum, 1e-9);
            Assert.AreEqual(70.0, day.AverageDayRating.Value, 1e-9);
        }

        [Test]
        public void ReputationAndValue_AreTheOnesAfterTheNightlyUpdate()
        {
            var session = ResortStatisticsTests.NewSession(new DateTime(2027, 1, 14, 12, 0, 0));
            ResortStatisticsTests.RunUntil(session, new DateTime(2027, 1, 15, 0, 10, 0));

            Assert.AreEqual(1, session.ResortValue.NightsRun);
            Assert.AreEqual(session.ResortValue.Reputation.Value, session.Statistics.Days[0].Reputation, 1e-9);
            Assert.AreEqual(session.ResortValue.Result.Value, session.Statistics.Days[0].ResortValue, 1e-4);
        }
    }
}
