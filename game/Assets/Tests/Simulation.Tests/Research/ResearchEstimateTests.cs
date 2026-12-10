using System;
using Mogul.Simulation.Research;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>The estimated finish date (game-play-research-panel task 1.5).</summary>
    public sealed class ResearchEstimateTests
    {
        [Test]
        public void TripleChairLift_AtMediumFromFirstNovember_FinishesAtTheEndOfSevenDecember()
        {
            var r = new ResearchSystem();
            r.SetBudget(ResearchBudget.Medium);
            r.Start(ResearchCatalogue.TripleChairLiftId);
            Assert.AreEqual(new DateTime(2026, 12, 7), r.EstimatedFinish(ResearchCatalogue.TripleChairLiftId, new DateTime(2026, 11, 1)));
        }

        [Test]
        public void QueuedProject_FollowsTheActiveOne()
        {
            var r = ResearchProjectsTests.Abcde();
            r.SetBudget(ResearchBudget.Medium);
            r.Start("A");
            r.Enqueue("B");
            var a = r.EstimatedFinish("A", new DateTime(2026, 11, 1));
            var b = r.EstimatedFinish("B", new DateTime(2026, 11, 1));
            Assert.AreEqual(new DateTime(2026, 12, 7), a);
            Assert.Greater(b.Value, a.Value);
            Assert.AreEqual(new DateTime(2027, 1, 13), b, "Nov 50 + Dec 50 + 13 × 1,612 in January = 120.956 ≥ 120");
            Assert.IsNull(r.EstimatedFinish("C", new DateTime(2026, 11, 1)), "not active or queued");
        }

        [Test]
        public void BudgetNone_GivesNoEstimate()
        {
            var r = new ResearchSystem();
            r.Start(ResearchCatalogue.TripleChairLiftId);
            Assert.IsNull(r.EstimatedFinish(ResearchCatalogue.TripleChairLiftId, new DateTime(2026, 11, 1)));
        }
    }
}
