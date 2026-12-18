using System;
using Mogul.Simulation.Statistics;
using NUnit.Framework;

namespace Mogul.Tests.Statistics
{
    /// <summary>The season-year roll-over into weeks and totals and the 10-season limit (game-play-statistics-panel task 2.1).</summary>
    public sealed class SeasonRollOverTests
    {
        /// <summary>Closes every day from <paramref name="from"/> to <paramref name="to"/>, with a few arrivals each.</summary>
        internal static int RunDays(ResortStatistics stats, DateTime from, DateTime to, Action<ResortStatistics, DateTime> eachDay = null)
        {
            var arrivals = 0;
            for (var d = from; d <= to; d = d.AddDays(1))
            {
                var n = d.Day % 5;
                for (var i = 0; i < n; i++)
                {
                    stats.RecordArrival(i % 2 == 0, i);
                }

                arrivals += n;
                eachDay?.Invoke(stats, d);
                stats.OnNight(d, 50.0 + d.Day, 40.0 + d.Month);
            }

            return arrivals;
        }

        [Test]
        public void NewSeasonYear_IsKeptAsWeeks_WhoseArrivalsAddUpToTheDays()
        {
            var stats = new ResortStatistics(new DateTime(2026, 11, 1));
            var arrivals = RunDays(stats, new DateTime(2026, 11, 1), new DateTime(2027, 10, 31));

            Assert.AreEqual(0, stats.Days.Count);
            Assert.AreEqual(new DateTime(2027, 11, 1), stats.Today.Date);
            Assert.AreEqual(1, stats.Seasons.Count);
            var season = stats.Seasons[0];
            Assert.AreEqual(2026, season.StartYear);
            var sum = 0;
            var days = 0;
            foreach (var w in season.Weeks)
            {
                sum += w.Arrivals;
                days += w.DayCount;
                Assert.LessOrEqual(w.DayCount, 7);
            }

            Assert.AreEqual(arrivals, sum);
            Assert.AreEqual(365, days);
            Assert.AreEqual(1, season.Weeks[0].DayCount, "1 November 2026 is a Sunday: a short first week");
            Assert.AreEqual(DayOfWeek.Monday, season.Weeks[1].Date.DayOfWeek);
            Assert.AreEqual(arrivals, season.Totals.Arrivals);
            Assert.AreEqual(50.0 + 31, season.Weeks[season.Weeks.Count - 1].Reputation, "the reputation of the week's last day");

            RunDays(stats, new DateTime(2027, 11, 1), new DateTime(2027, 11, 1));
            Assert.AreEqual(1, stats.Days.Count);
            Assert.AreEqual(new DateTime(2027, 11, 1), stats.Days[0].Date);
        }

        [Test]
        public void ElevenSeasons_KeepsTheLastTen()
        {
            var stats = new ResortStatistics(new DateTime(2026, 11, 1));
            RunDays(stats, new DateTime(2026, 11, 1), new DateTime(2037, 10, 31));

            Assert.AreEqual(ResortStatistics.MaxEarlierSeasons, stats.Seasons.Count);
            Assert.AreEqual(2027, stats.Seasons[0].StartYear, "the oldest (2026/27) is gone");
            Assert.AreEqual(2036, stats.Seasons[stats.Seasons.Count - 1].StartYear);
        }

        [Test]
        public void DemolishedLift_StillCountsInTheSeasonTotals_ButLeavesThePerLiftTotals()
        {
            var stats = new ResortStatistics(new DateTime(2026, 11, 1));
            var demolished = false;
            stats.Exists = place => !(demolished && place.Kind == StatPlaceKind.Lift && place.Id == 4);
            RunDays(stats, new DateTime(2026, 11, 1), new DateTime(2026, 11, 30), (s, d) =>
            {
                for (var i = 0; i < (d.Day <= 20 ? 25 : 0); i++)
                {
                    s.RecordRide(4);
                }

                s.RecordRide(5);
            });
            demolished = true;

            var rides = 0;
            foreach (var d in stats.Days)
            {
                rides += d.Rides;
            }

            Assert.AreEqual(500 + 30, rides, "this season year's total rides still include the 500");
            RunDays(stats, new DateTime(2026, 12, 1), new DateTime(2027, 10, 31));
            var totals = stats.Seasons[0].Totals;
            Assert.AreEqual(500 + 30, totals.Rides);
            Assert.IsNull(totals.LiftOf(4));
            Assert.AreEqual(30, totals.LiftOf(5).Rides);
        }
    }
}
