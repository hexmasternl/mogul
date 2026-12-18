using System;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Statistics;
using Mogul.Tests.Lifts;
using NUnit.Framework;

namespace Mogul.Tests.Statistics
{
    /// <summary>The day entries and the nightly close inside a session (game-play-statistics-panel task 1.1).</summary>
    public sealed class ResortStatisticsTests
    {
        internal static GameSession NewSession(DateTime start)
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            var session = new GameSession(terrain, terrain.RemovedTrees);
            session.Calendar.Set(InspectionSystem.ToGameSeconds(start));
            return session;
        }

        internal static void RunUntil(GameSession session, DateTime end)
        {
            while (session.Calendar.LocalDateTime < end)
            {
                session.Advance(60.0);
            }
        }

        [Test]
        public void OffSeasonDay_GetsAnEntryWithZeros_AndTheNightsReputationAndValue()
        {
            var session = NewSession(new DateTime(2027, 7, 10, 12, 0, 0));
            Assert.AreEqual(new DateTime(2027, 7, 10), session.Statistics.Today.Date);
            RunUntil(session, new DateTime(2027, 7, 11, 0, 10, 0));

            Assert.AreEqual(1, session.Statistics.Days.Count);
            var day = session.Statistics.Days[0];
            Assert.AreEqual(new DateTime(2027, 7, 10), day.Date);
            Assert.AreEqual(0, day.Arrivals);
            Assert.AreEqual(0, day.Rides);
            Assert.AreEqual(0, day.Runs);
            Assert.AreEqual(session.ResortValue.Reputation.Value, day.Reputation, 1e-9);
            Assert.AreEqual(session.ResortValue.Result.Value, day.ResortValue, 1e-4);
            Assert.AreEqual(new DateTime(2027, 7, 11), session.Statistics.Today.Date);
        }

        [Test]
        public void FastForward_OverFiveNights_AddsFiveEntriesInDateOrder()
        {
            var session = NewSession(new DateTime(2027, 7, 10, 12, 0, 0));
            RunUntil(session, new DateTime(2027, 7, 15, 12, 0, 0));

            Assert.AreEqual(5, session.Statistics.Days.Count);
            for (var i = 0; i < 5; i++)
            {
                Assert.AreEqual(new DateTime(2027, 7, 10).AddDays(i), session.Statistics.Days[i].Date);
            }
        }

        [Test]
        public void OnNight_ClosesToday_AndStartsTheNextDay()
        {
            var stats = new ResortStatistics(new DateTime(2027, 1, 14));
            stats.RecordRide(3);
            stats.OnNight(new DateTime(2027, 1, 14), 61.5, 72.0);

            Assert.AreEqual(1, stats.Days.Count);
            Assert.AreEqual(1, stats.Days[0].Rides);
            Assert.AreEqual(61.5, stats.Days[0].Reputation);
            Assert.AreEqual(0, stats.Today.Rides);
            Assert.AreEqual(new DateTime(2027, 1, 15), stats.Today.Date);
        }
    }
}
