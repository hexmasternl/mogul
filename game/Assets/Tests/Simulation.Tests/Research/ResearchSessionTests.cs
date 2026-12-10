using System.Collections.Generic;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Research;
using Mogul.Simulation.Session;
using Mogul.Tests.Lifts;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>Research driven by the session's day change (game-play-research-panel tasks 1.4 and 1.6).</summary>
    public sealed class ResearchSessionTests
    {
        internal static GameSession NewSession() => new GameSession(SyntheticTowTerrain.Slope(15f), new HashSet<int>());

        private static void StepUntilDay(GameSession session, int day)
        {
            var guard = 0;
            while (session.Calendar.Day != day)
            {
                session.Step();
                Assert.Less(++guard, 1_000_000);
            }
        }

        [Test]
        public void BudgetSetOnFirstNovember_PaysAtTheFirstDayChange_AndNotWhilePaused()
        {
            var session = NewSession();
            Assert.AreEqual(1, session.Calendar.Day);
            Assert.AreEqual(11, session.Calendar.Month);
            Assert.AreEqual(ResearchBudget.None, session.Research.Budget);
            Assert.IsTrue(session.SetResearchBudget(ResearchBudget.Medium), "a player command: works while paused");
            Assert.IsTrue(session.SetResearchOn(ResearchCatalogue.TripleChairLiftId, true));
            var research = new List<long>();
            session.Ledger.Booked += b =>
            {
                if (b.Category == Mogul.Simulation.Economy.Finance.FinanceCategory.Research)
                {
                    research.Add(-b.Amount);
                }
            };

            Assert.AreEqual(0, session.Advance(0), "the paused clock makes no steps");
            CollectionAssert.IsEmpty(research);

            StepUntilDay(session, 2);
            CollectionAssert.AreEqual(new[] { 1666L }, research, "one instalment at the first day change");
            Assert.AreEqual(1.666, session.Research.PointsOf(ResearchCatalogue.TripleChairLiftId), 1e-9);
            Assert.AreEqual(1666, session.Research.SpentThisMonthTaler(session.Today));
        }

        [Test]
        public void SameResult_AtNormalAndAtHighSpeed()
        {
            var slow = NewSession();
            var fast = NewSession();
            foreach (var s in new[] { slow, fast })
            {
                s.SetResearchBudget(ResearchBudget.High);
                s.SetResearchOn(ResearchCatalogue.TripleChairLiftId, true);
            }

            // Normal speed: small advances; high speed: big advances (more steps per frame).
            var target = 5 * 86_400L + 12 * 3600L; // noon, away from a day change
            while (slow.Calendar.GameSeconds < target)
            {
                slow.Advance(slow.Clock.StepSeconds);
            }

            while (fast.Calendar.GameSeconds < slow.Calendar.GameSeconds)
            {
                fast.Advance(fast.Clock.StepSeconds * 50);
            }

            Assert.AreEqual(slow.Calendar.Day, fast.Calendar.Day);
            Assert.AreEqual(slow.Research.PointsOf(ResearchCatalogue.TripleChairLiftId), fast.Research.PointsOf(ResearchCatalogue.TripleChairLiftId), 1e-9);
            Assert.AreEqual(slow.Research.SpentThisSeasonTaler(slow.Today), fast.Research.SpentThisSeasonTaler(fast.Today));
            Assert.Greater(slow.Research.SpentThisSeasonTaler(slow.Today), 0);
        }

        [Test]
        public void DebugInvent_LeavesTheSwitchedOnSet()
        {
            // game-play-research-parallel-projects task 1.3.
            var session = NewSession();
            session.SetResearchOn(ResearchCatalogue.TripleChairLiftId, true);
            session.SetResearchOn("research.hospitality.hotels", true);
            Assert.IsTrue(session.DebugInvent(ResearchCatalogue.TripleChairLiftId));
            CollectionAssert.AreEqual(new[] { "research.hospitality.hotels" }, session.Research.SwitchedOn);
            Assert.Greater(session.DebugInventAll(), 0);
            Assert.AreEqual(0, session.Research.SwitchedOn.Count);
            Assert.IsTrue(session.Research.IsInvented("research.hospitality.hotels"));
        }
    }
}
