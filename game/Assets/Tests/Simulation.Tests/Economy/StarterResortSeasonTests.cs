using System;
using System.Linq;
using Mogul.Editor.Balance;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// The starter resort's whole first season (starter-resort-economy; game-economy-early-game-balance 2.1, 3.2): one
    /// run of 1 November 2026 to 30 April 2027, shared by the tests of this class. It takes a few minutes, so it runs in
    /// its own category: <c>-testCategory Balance</c>.
    /// </summary>
    [Category("Balance")]
    public sealed class StarterResortSeasonTests
    {
        private const int SeasonTimeout = 590_000;
        private static StarterResortRun _season;
        private static StarterResortReport _report;

        /// <summary>The season run, made by the first test that needs it.</summary>
        private static StarterResortRun Season
        {
            get
            {
                if (_season == null)
                {
                    _season = StarterResortRun.Season();
                    _report = StarterResortReport.Of(_season);
                    TestContext.WriteLine($"starter resort season: {_season.Elapsed.TotalSeconds:0} s, {_season.Steps} steps of {StarterResortRun.StepSeconds} s");
                    TestContext.WriteLine(_report.ToMarkdown());
                    TestContext.WriteLine("Biggest cost drains (season, construction excluded):");
                    foreach (var cost in _season.CostsByStructure.OrderByDescending(c => c.Value))
                    {
                        TestContext.WriteLine($"  {cost.Key}: Tl {cost.Value:N0}");
                    }

                    TestContext.WriteLine("Month: income / expenses / result, day visitors, stay guests, turned away, reputation at month end:");
                    foreach (var month in _season.Days.GroupBy(d => new DateTime(d.Date.Year, d.Date.Month, 1)))
                    {
                        var days = month.ToList();
                        TestContext.WriteLine($"  {month.Key:MMM yyyy}: {days.Sum(d => d.Income):N0} / {days.Sum(d => d.OperatingCosts):N0} / {days.Sum(d => d.Result):N0}, "
                                              + $"{days.Sum(d => d.DayVisitors)}, {days.Sum(d => d.StayGuests)}, {days.Sum(d => d.TurnedAway)}, {days[days.Count - 1].Reputation:0.0}");
                    }
                }

                return _season;
            }
        }

        private static StarterResortReport Report => Season != null ? _report : null;

        [Test]
        [Timeout(SeasonTimeout)]
        public void WholeSeason_EveryDayFrom1NovemberTo30April()
        {
            var days = Season.Days;
            Assert.AreEqual(181, days.Count, "1 November 2026 to 30 April 2027");
            Assert.AreEqual(new DateTime(2026, 11, 1), days[0].Date);
            Assert.AreEqual(new DateTime(2027, 4, 30), days[days.Count - 1].Date);
            for (var i = 1; i < days.Count; i++)
            {
                Assert.AreEqual(days[i - 1].Date.AddDays(1), days[i].Date, "no day missing");
            }

            Assert.AreEqual(Report.Days.Count, days.Count, "the report has a row per day");
        }

        [Test]
        [Timeout(SeasonTimeout)]
        public void SeasonIncome_AtLeast1Point5TimesTheRunningCostsAndWages()
        {
            var ratio = StarterResortTargets.IncomeToCostRatio(Season.Days);
            Assert.GreaterOrEqual(ratio, StarterResortTargets.MinIncomeToCostRatio, Report.Targets[0].ToString());
            Assert.IsTrue(Report.Targets[0].Met);
        }

        [Test]
        [Timeout(SeasonTimeout)]
        public void HighSeasonDays_AtLeast75PercentPositive()
        {
            var window = Season.Days.Count(d => d.Date >= StarterResortTargets.HighSeasonFrom && d.Date <= StarterResortTargets.HighSeasonTo);
            Assert.AreEqual(91, window, "15 December 2026 to 15 March 2027");
            Assert.GreaterOrEqual(StarterResortTargets.PositiveDayShare(Season.Days), StarterResortTargets.MinPositiveDayShare, Report.Targets[1].ToString());
            Assert.IsTrue(Report.Targets[1].Met);
        }

        [Test]
        [Timeout(SeasonTimeout)]
        public void NotACashMachine_TheSeasonResultStaysBelowA1500mDetachableQuad()
        {
            var cap = StarterResortTargets.DetachableQuadPriceTaler(Season.Session.Balance);
            Assert.Less(StarterResortTargets.SeasonResult(Season.Days), cap, Report.Targets[2].ToString());
            Assert.IsTrue(Report.Targets[2].Met);
        }
    }
}
