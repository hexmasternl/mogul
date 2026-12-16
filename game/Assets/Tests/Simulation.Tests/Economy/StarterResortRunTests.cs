using System;
using System.Globalization;
using System.Linq;
using Mogul.Editor.Balance;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// The starter resort run in the regular suite (starter-resort-economy "Simulated first season"; game-economy-early-game-balance
    /// 2.1): a 14-day January slice and the determinism check. The whole season runs in <see cref="StarterResortSeasonTests"/>
    /// (category Balance).
    /// </summary>
    public sealed class StarterResortRunTests
    {
        /// <summary>One day's figures as text, for comparing runs and for failure messages.</summary>
        public static string RowText(StarterResortDay d) =>
            string.Format(CultureInfo.InvariantCulture, "{0:yyyy-MM-dd} [{1}] balance {2} day visitors {3} stay guests {4} turned away {5} reputation {6:R}",
                d.Date, string.Join(",", d.ByCategory), d.Balance, d.DayVisitors, d.StayGuests, d.TurnedAway, d.Reputation);

        [Test]
        [Timeout(300_000)]
        public void AJanuarySlice_HasARowPerDay_AndTheBalanceRisesDayByDay()
        {
            var from = new DateTime(2027, 1, 10);
            var to = new DateTime(2027, 1, 23);
            var run = StarterResortRun.Run(from, to);
            TestContext.WriteLine($"14 January days in {run.Elapsed.TotalSeconds:0.0} s ({run.Steps} steps)");
            foreach (var d in run.Days)
            {
                TestContext.WriteLine(RowText(d));
            }

            Assert.AreEqual(14, run.Days.Count, "one row per day");
            for (var i = 0; i < run.Days.Count; i++)
            {
                Assert.AreEqual(from.AddDays(i), run.Days[i].Date, "the days in order");
            }

            Assert.Greater(run.Days.Sum(d => d.DayVisitors), 0, "day visitors came");
            for (var i = 1; i < run.Days.Count; i++)
            {
                Assert.Greater(run.Days[i].Balance, run.Days[i - 1].Balance, "the money rises on " + RowText(run.Days[i]));
            }
        }

        [Test]
        [Timeout(300_000)]
        public void TwoRuns_WithTheSameBalanceAndTuning_ReportTheSameDays()
        {
            var from = new DateTime(2026, 11, 1);
            var to = new DateTime(2026, 11, 5);
            var first = StarterResortRun.Run(from, to);
            var second = StarterResortRun.Run(from, to);
            Assert.AreEqual(5, first.Days.Count);
            CollectionAssert.AreEqual(first.Days.Select(RowText).ToList(), second.Days.Select(RowText).ToList(),
                "the same amounts, visitor counts and reputation every day");
        }
    }
}
