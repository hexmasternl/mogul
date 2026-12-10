using System;
using System.Linq;
using Mogul.Simulation.Research;
using Mogul.UI.Hud;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>The Research panel's list and texts (game-play-research-parallel-projects task 5.2, spec research-panel).</summary>
    public sealed class ResearchPanelOrderTests
    {
        [Test]
        public void List_HoldsTheAvailableProjects_InCatalogueOrder_WhetherOnOrOff()
        {
            var r = ResearchProjectsTests.Abcde();
            r.SetOn("C", true);
            r.SetOn("A", true);
            CollectionAssert.AreEqual(new[] { "A", "B", "C", "D", "E" }, ResearchPanel.ListOrder(r).Select(p => p.Id).ToArray(), "N needs A: not listed");
        }

        [Test]
        public void InventedProjects_LeaveTheList_AndTheirDependantsJoinIt()
        {
            var r = ResearchProjectsTests.Abcde();
            r.Invent("A");
            CollectionAssert.AreEqual(new[] { "B", "C", "D", "E", "N" }, ResearchPanel.ListOrder(r).Select(p => p.Id).ToArray());
        }

        [Test]
        public void NewGame_LocksAndPlannedAreNotListed()
        {
            // research-panel "Locked and planned projects are not listed", "T-bar card in a new game".
            var ids = ResearchPanel.ListOrder(new ResearchSystem()).Select(p => p.Id).ToList();
            CollectionAssert.Contains(ids, ResearchCatalogue.TripleChairLiftId);
            CollectionAssert.DoesNotContain(ids, "research.lifts.quad-chair");
            CollectionAssert.DoesNotContain(ids, "research.snow.grooming-basics");
            CollectionAssert.DoesNotContain(ids, "research.lifts.tbar");
            Assert.AreEqual(ResearchCatalogue.TripleChairLiftId, ids[0]);
        }

        [Test]
        public void EstimateTexts()
        {
            var r = new ResearchSystem();
            var today = new DateTime(2026, 11, 1);
            Assert.AreEqual(ResearchPanel.SwitchedOffText, ResearchPanel.EstimateText(r, ResearchCatalogue.TripleChairLiftId, today));
            r.SetOn(ResearchCatalogue.TripleChairLiftId, true);
            Assert.AreEqual(ResearchPanel.NoEstimateText, ResearchPanel.EstimateText(r, ResearchCatalogue.TripleChairLiftId, today), "budget None");
            r.SetBudget(ResearchBudget.Medium);
            Assert.AreEqual("Done by 7 Dec 2026", ResearchPanel.EstimateText(r, ResearchCatalogue.TripleChairLiftId, today));
        }

        [Test]
        public void Texts()
        {
            Assert.AreEqual("Medium · Tl 50,000 / month", ResearchPanel.BudgetText(ResearchBudget.Medium));
            Assert.AreEqual("High · Tl 120,000 / month", ResearchPanel.BudgetText(ResearchBudget.High));
            Assert.AreEqual("None · Tl 0 / month", ResearchPanel.BudgetText(ResearchBudget.None));
            Assert.AreEqual("0 %", ResearchPanel.PercentText(0, 60));
            Assert.AreEqual("25 %", ResearchPanel.PercentText(15, 60), "research-panel \"Progress as a percentage\"");
            Assert.AreEqual("19 %", ResearchPanel.PercentText(11.666, 60), "rounded down");
            Assert.AreEqual("100 %", ResearchPanel.PercentText(60, 60));
            Assert.AreEqual("Paused (not enough money)", ResearchPanel.StatusText(ResearchStatus.PausedNoMoney));
            Assert.AreEqual("Paused (no budget)", ResearchPanel.StatusText(ResearchStatus.PausedNoBudget));
            Assert.AreEqual("Idle (no project)", ResearchPanel.StatusText(ResearchStatus.Idle));
            Assert.AreEqual("Researching", ResearchPanel.StatusText(ResearchStatus.Researching));
            Assert.AreEqual("7 Dec 2026", ResearchPanel.DateText(new DateTime(2026, 12, 7)));
            Assert.AreEqual("Unlocks: Triple chairlift", ResearchPanel.UnlocksText(ResearchCatalogue.Tree.Find(ResearchCatalogue.TripleChairLiftId)));
        }
    }
}
