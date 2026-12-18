using System;
using Mogul.Simulation.Statistics;
using NUnit.Framework;

namespace Mogul.Tests.Statistics
{
    /// <summary>The range queries the panel uses (game-play-statistics-panel task 2.2).</summary>
    public sealed class StatisticsRangeTests
    {
        [Test]
        public void AllSeasons_WeeklyPointsAddUpToTheDailyArrivals()
        {
            var stats = new ResortStatistics(new DateTime(2026, 11, 1));
            var arrivals = SeasonRollOverTests.RunDays(stats, new DateTime(2026, 11, 1), new DateTime(2028, 1, 15));
            stats.RecordArrival(true, 0);
            arrivals++;

            var weekly = 0;
            foreach (var p in stats.Range(StatRange.AllSeasons))
            {
                weekly += p.Arrivals;
                Assert.LessOrEqual(p.DayCount, 7);
            }

            Assert.AreEqual(arrivals, weekly);
            Assert.AreEqual(arrivals, stats.Sum(StatRange.AllSeasons).Arrivals);

            var daily = 0;
            foreach (var p in stats.Range(StatRange.ThisSeason))
            {
                daily += p.Arrivals;
            }

            Assert.AreEqual(daily, stats.Sum(StatRange.ThisSeason).Arrivals);
            Assert.AreEqual(new DateTime(2027, 11, 1), stats.Range(StatRange.ThisSeason)[0].Date);
        }

        [Test]
        public void ThisWeek_HasFewerPoints_InTheFirstDaysOfASeasonYear()
        {
            var stats = new ResortStatistics(new DateTime(2026, 11, 1));
            SeasonRollOverTests.RunDays(stats, new DateTime(2026, 11, 1), new DateTime(2027, 11, 2));

            var points = stats.Range(StatRange.ThisWeek);
            Assert.AreEqual(3, points.Count, "1 and 2 November closed, 3 November so far");
            Assert.AreSame(stats.Today, points[points.Count - 1]);

            SeasonRollOverTests.RunDays(stats, new DateTime(2027, 11, 3), new DateTime(2027, 11, 20));
            Assert.AreEqual(7, stats.Range(StatRange.ThisWeek).Count);
        }

        [Test]
        public void TopComplaints_AreSortedByCount_AndLimitedToFive()
        {
            var stats = new ResortStatistics(new DateTime(2027, 1, 14));
            stats.Complain(ComplaintKind.LiftStopped, StatPlace.Lift(2), 12);
            stats.Complain(ComplaintKind.LongWait, StatPlace.Lift(1), 40);
            stats.OnNight(new DateTime(2027, 1, 14), 50, 40);
            stats.Complain(ComplaintKind.LongWait, StatPlace.Lift(1), 2);
            for (var i = 0; i < 6; i++)
            {
                stats.Complain(ComplaintKind.LongWait, StatPlace.Lift(10 + i), 1);
            }

            var top = stats.TopComplaints(StatRange.ThisWeek);
            Assert.AreEqual(5, top.Count);
            Assert.AreEqual(ComplaintKind.LongWait, top[0].Kind);
            Assert.AreEqual(1, top[0].Place.Id);
            Assert.AreEqual(42, top[0].Count);
            Assert.AreEqual(2, top[1].Place.Id);
            Assert.AreEqual(12, top[1].Count);
        }
    }
}
