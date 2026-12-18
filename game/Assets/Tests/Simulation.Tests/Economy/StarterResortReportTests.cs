using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Balance;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// The starter resort's daily money report and its targets (starter-resort-economy "Daily money report" and "Targets
    /// in one place"; game-economy-early-game-balance 2.2), on made-up days so they run in a moment.
    /// </summary>
    public sealed class StarterResortReportTests
    {
        /// <summary><paramref name="count"/> days from 14 December 2026: Tl 5,000 of passes and Tl 2,000 of running costs a day, the second one a loss.</summary>
        private static List<StarterResortDay> Days(int count)
        {
            var days = new List<StarterResortDay>();
            for (var i = 0; i < count; i++)
            {
                var day = new StarterResortDay(new DateTime(2026, 12, 14).AddDays(i));
                day.ByCategory[(int)FinanceCategory.LiftPasses] = i == 1 ? 1_000 : 5_000;
                day.ByCategory[(int)FinanceCategory.Parking] = 100;
                day.ByCategory[(int)FinanceCategory.RunningCosts] = 1_800;
                day.ByCategory[(int)FinanceCategory.Wages] = 230;
                day.ByCategory[(int)FinanceCategory.Construction] = i == 0 ? 50_000 : 0;
                day.Balance = 1_000_000 + i * 3_000;
                day.DayVisitors = 100 + i;
                day.StayGuests = i % 3;
                day.TurnedAway = i;
                day.Reputation = 20 + i * 0.5;
                days.Add(day);
            }

            return days;
        }

        private static string[] CsvLines(StarterResortReport report) =>
            report.ToCsv().Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);

        [Test]
        public void OneRowPerDay_WithAColumnPerCategory_TheResultBalanceVisitorsAndReputation()
        {
            var report = new StarterResortReport(Days(10), BalanceCatalogue.Shipped);
            var lines = CsvLines(report);
            var header = lines[0].Split(',');
            foreach (var category in FinanceCategories.All.Where(c => !FinanceCategories.IsFinancing(c)))
            {
                CollectionAssert.Contains(header, "\"" + FinanceCategories.DisplayName(category) + "\"", "a column for " + category);
            }

            foreach (var column in new[] { "Result", "Balance", "Day visitors", "Stay guests", "Turned away", "Reputation" })
            {
                CollectionAssert.Contains(header, column);
            }

            for (var i = 0; i < 10; i++)
            {
                var cells = lines[1 + i].Split(',');
                Assert.AreEqual(new DateTime(2026, 12, 14).AddDays(i).ToString("yyyy-MM-dd"), cells[0], "row " + i);
                Assert.AreEqual(header.Length, cells.Length, "every column filled on row " + i);
                Assert.AreEqual(report.Days[i].Result.ToString(), cells[Array.IndexOf(header, "Result")]);
                Assert.AreEqual(report.Days[i].Balance.ToString(), cells[Array.IndexOf(header, "Balance")]);
            }

            StringAssert.StartsWith("Total,", lines[11], "the totals row follows the days");
        }

        [Test]
        public void Totals_EqualTheSumOfTheDailyAmounts()
        {
            var days = Days(12);
            var report = new StarterResortReport(days, BalanceCatalogue.Shipped);
            foreach (var category in FinanceCategories.All)
            {
                Assert.AreEqual(days.Sum(d => d.Of(category)), report.Total(category), category.ToString());
            }

            Assert.AreEqual(days.Sum(d => d.Income), report.Income);
            Assert.AreEqual(days.Sum(d => d.Result), report.Result);
            Assert.AreEqual(5_100 * 11 + 1_100 - 12 * 2_030, report.Result, "construction is not part of the result");
        }

        [Test]
        public void TargetSummary_EndsTheReport_WithNameRequiredMeasuredAndMet()
        {
            var report = new StarterResortReport(Days(10), BalanceCatalogue.Shipped);
            var lines = CsvLines(report).Where(l => l.Length > 0).ToArray();
            var targets = lines.Skip(lines.Length - 3).ToArray();
            Assert.AreEqual("Target,Required,Measured,Met", lines[lines.Length - 4]);
            StringAssert.StartsWith("\"" + StarterResortTargets.IncomeRatioName + "\",\"≥ 1.50\"", targets[0]);
            StringAssert.StartsWith("\"" + StarterResortTargets.PositiveDaysName + "\",\"≥ 75%\",\"88.9%\"", targets[1], "8 of the 9 days in the window");
            StringAssert.StartsWith("\"" + StarterResortTargets.NotACashMachineName + "\",\"< Tl 3,675,000\"", targets[2]);
            Assert.IsTrue(targets.All(t => t.EndsWith(",met")), string.Join("\n", targets));
        }

        [Test]
        public void Targets_ReadTheirValuesFromOnePlace()
        {
            var days = Days(10);
            var results = StarterResortTargets.Evaluate(days, BalanceCatalogue.Shipped);
            Assert.AreEqual(1.5, StarterResortTargets.MinIncomeToCostRatio);
            Assert.AreEqual(0.75, StarterResortTargets.MinPositiveDayShare);
            Assert.AreEqual(new DateTime(2026, 12, 15), StarterResortTargets.HighSeasonFrom);
            Assert.AreEqual(new DateTime(2027, 3, 15), StarterResortTargets.HighSeasonTo);
            Assert.AreEqual(3_675_000L, StarterResortTargets.DetachableQuadPriceTaler(BalanceCatalogue.Shipped), "a 1,500 m Detachable Quad from the shipped file");
            Assert.AreEqual(3, results.Count);

            // A loss-making season misses the income and positive-day targets.
            foreach (var d in days)
            {
                d.ByCategory[(int)FinanceCategory.RunningCosts] = 6_000;
            }

            var losing = StarterResortTargets.Evaluate(days, BalanceCatalogue.Shipped);
            Assert.IsFalse(losing[0].Met, losing[0].ToString());
            Assert.IsFalse(losing[1].Met, losing[1].ToString());
            Assert.IsTrue(losing[2].Met, losing[2].ToString());
        }
    }
}
