using System;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Statistics;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Mogul.Tests.Statistics
{
    /// <summary>The size bound and the allocation-free recording (game-play-statistics-panel task 2.3).</summary>
    public sealed class StatisticsSizeTests
    {
        private const int LiftCount = 50;
        private const int SlopeCount = 100;

        private static void BusyDay(ResortStatistics stats, DateTime day)
        {
            var season = day.Month >= 11 || day.Month <= 4;
            if (!season)
            {
                return;
            }

            for (var i = 0; i < 40; i++)
            {
                stats.RecordArrival(i % 3 != 0, i % 5);
            }

            stats.SamplePresent(300 + day.Day);
            for (var lift = 1; lift <= LiftCount; lift++)
            {
                for (var r = 0; r < 3; r++)
                {
                    stats.RecordRide(lift);
                    stats.RecordBoarding(lift, 60.0 * (lift % 20) + day.Day + r);
                }

                stats.CountLiftMinutes(lift, 450, true);
                stats.CountLiftMinutes(lift, 30, lift % 7 != 0);
                if (lift % 10 == day.Day % 10)
                {
                    stats.Complain(ComplaintKind.LiftStopped, StatPlace.Lift(lift), 12 + lift);
                }
            }

            for (var slope = 1; slope <= SlopeCount; slope++)
            {
                stats.RecordRun(100 + slope);
            }

            stats.RecordDayRating(70.0 + day.Day % 10);
        }

        [Test]
        public void ALargeResort_OverElevenSeasonYears_StaysUnderOneMegabyte()
        {
            var stats = new ResortStatistics(new DateTime(2026, 11, 1));
            SeasonRollOverTests.RunDays(stats, new DateTime(2026, 11, 1), new DateTime(2037, 10, 30), BusyDay);
            Assert.AreEqual(ResortStatistics.MaxEarlierSeasons, stats.Seasons.Count);
            Assert.Greater(stats.Days.Count, 360);

            var json = JsonConvert.SerializeObject(StatisticsSaving.Capture(stats), SaveFormat.Settings);
            TestContext.WriteLine($"statistics: {json.Length} characters");
            Assert.Less(json.Length, 1_000_000);
        }

        [Test]
        public void RecordingAStep_AllocatesNothing_OnceTheStructuresHaveFiguresToday()
        {
            var stats = new ResortStatistics(new DateTime(2027, 1, 14));
            for (var lift = 1; lift <= LiftCount; lift++)
            {
                stats.RecordRide(lift);
                stats.RecordBoarding(lift, 1_000.0);
                stats.CountLiftMinutes(lift, 1, true);
                stats.Complain(ComplaintKind.LongWait, StatPlace.Lift(lift));
            }

            for (var slope = 1; slope <= SlopeCount; slope++)
            {
                stats.RecordRun(slope);
            }

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var step = 0; step < 1_000; step++)
            {
                var lift = 1 + step % LiftCount;
                stats.SamplePresent(step);
                stats.RecordRide(lift);
                stats.RecordBoarding(lift, 1_000.0);
                stats.CountLiftMinutes(lift, 1, step % 2 == 0);
                stats.RecordRun(1 + step % SlopeCount);
                stats.RecordArrival(true, step % 5);
                stats.RecordDayRating(50.0);
            }

            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
