using System;
using Mogul.Simulation.Research;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>The estimated finish date with the even split (game-play-research-parallel-projects task 2.1).</summary>
    public sealed class ResearchEstimateTests
    {
        [Test]
        public void EstimateAtMedium()
        {
            // research-projects "Estimate at Medium": Tl 50,000 in November plus 7 × Tl 1,612 in December.
            var r = new ResearchSystem();
            r.SetBudget(ResearchBudget.Medium);
            r.SetOn(ResearchCatalogue.TripleChairLiftId, true);
            Assert.AreEqual(new DateTime(2026, 12, 7), r.EstimatedFinish(ResearchCatalogue.TripleChairLiftId, new DateTime(2026, 11, 1)));
        }

        [Test]
        public void NoEstimateAtNone()
        {
            var r = new ResearchSystem();
            r.SetOn(ResearchCatalogue.TripleChairLiftId, true);
            Assert.IsNull(r.EstimatedFinish(ResearchCatalogue.TripleChairLiftId, new DateTime(2026, 11, 1)));
        }

        [Test]
        public void TwoProjectsShareThePoints()
        {
            // research-projects "Two projects share the points": A needs 10, B 30, 2 points a day.
            var days = ResearchSystem.FinishDays(new[] { 10.0, 30.0 }, 0, _ => 2, 100);
            Assert.AreEqual(9, days[0], "the end of day 10");
            Assert.AreEqual(19, days[1], "the end of day 20");
        }

        [Test]
        public void ExtraOfAFinishedProject_GoesToTheOthersTheSameDay()
        {
            var days = ResearchSystem.FinishDays(new[] { 0.5, 1.4 }, 0, _ => 2, 100);
            Assert.AreEqual(0, days[0]);
            Assert.AreEqual(0, days[1], "1 point share plus 0.5 extra reaches 1.4 on day 1");
        }

        [Test]
        public void UnassignedPointsCountOnTheFirstDay()
        {
            var days = ResearchSystem.FinishDays(new[] { 5.0 }, 4, _ => 1, 100);
            Assert.AreEqual(0, days[0]);
            Assert.AreEqual(-1, ResearchSystem.FinishDays(new[] { 500.0 }, 0, _ => 1, 100)[0], "beyond the horizon");
        }

        [Test]
        public void TwoSwitchedOnAtMedium_FinishLaterThanOne()
        {
            var r = ResearchProjectsTests.Abcde();
            r.SetBudget(ResearchBudget.Medium);
            r.SetOn("A", true);
            r.SetOn("B", true);
            var today = new DateTime(2026, 11, 1);
            Assert.AreEqual(new DateTime(2027, 1, 13), r.EstimatedFinish("A", today), "Nov 50 + Dec 50 + 13 × 1,612 in January = 120.956 ≥ 120");
            Assert.AreEqual(r.EstimatedFinish("A", today), r.EstimatedFinish("B", today));
        }

        [Test]
        public void SwitchedOffHasNoDate()
        {
            // research-projects "Switched off has no date".
            var r = new ResearchSystem();
            r.SetBudget(ResearchBudget.Medium);
            r.Invent(ResearchCatalogue.TripleChairLiftId);
            Assert.IsTrue(r.IsAvailable("research.lifts.quad-chair"));
            Assert.IsNull(r.EstimatedFinish("research.lifts.quad-chair", new DateTime(2026, 11, 1)));
        }
    }
}
