using System;
using Mogul.Simulation.Statistics;
using NUnit.Framework;

namespace Mogul.Tests.Statistics
{
    /// <summary>Per-lift rides, boardings and waits and per-slope runs (game-play-statistics-panel task 1.4).</summary>
    public sealed class LiftSlopeStatisticsTests
    {
        private const int Dorfbahn = 1;
        private const int Gipfellift = 2;
        private const int Wiese = 7;

        [Test]
        public void ABusyDay_KeepsRidesPerLift_AndRunsPerSlope()
        {
            var stats = new ResortStatistics(new DateTime(2027, 1, 14));
            for (var i = 0; i < 900; i++)
            {
                stats.RecordRide(Dorfbahn);
                stats.RecordBoarding(Dorfbahn, 120.0);
            }

            for (var i = 0; i < 100; i++)
            {
                stats.RecordRide(Gipfellift);
            }

            for (var i = 0; i < 450; i++)
            {
                stats.RecordRun(Wiese);
            }

            stats.OnNight(new DateTime(2027, 1, 14), 50.0, 40.0);
            var day = stats.Days[0];
            Assert.AreEqual(new DateTime(2027, 1, 14), day.Date);
            Assert.GreaterOrEqual(day.Rides, 900);
            Assert.AreEqual(900, day.LiftOf(Dorfbahn).Rides);
            Assert.AreEqual(900, day.LiftOf(Dorfbahn).Boardings);
            Assert.AreEqual(2.0, day.LiftOf(Dorfbahn).AverageWaitMinutes.Value, 1e-9);
            Assert.AreEqual(120, day.LiftOf(Dorfbahn).PeakWaitSeconds);
            Assert.AreEqual(450, day.RunsOf(Wiese));
            Assert.AreEqual(450, day.Runs);
        }

        [Test]
        public void RunOnTheWiese_AddsOneRunToday()
        {
            var stats = new ResortStatistics(new DateTime(2027, 1, 14));
            stats.RecordRun(Wiese);
            Assert.AreEqual(1, stats.Today.RunsOf(Wiese));
            Assert.AreEqual(0, stats.Today.RunsOf(Wiese + 1));
        }

        [Test]
        public void PerStructureFigures_StaySortedById()
        {
            var stats = new ResortStatistics(new DateTime(2027, 1, 14));
            stats.RecordRide(5);
            stats.RecordRide(2);
            stats.RecordRide(9);
            stats.RecordRide(2);
            CollectionAssert.AreEqual(new[] { 2, 5, 9 }, new[] { stats.Today.Lifts[0].LiftId, stats.Today.Lifts[1].LiftId, stats.Today.Lifts[2].LiftId });
            Assert.AreEqual(2, stats.Today.LiftOf(2).Rides);
        }
    }
}
