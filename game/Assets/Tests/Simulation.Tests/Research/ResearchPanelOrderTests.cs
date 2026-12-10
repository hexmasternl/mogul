using System;
using System.Linq;
using Mogul.Simulation.Research;
using Mogul.UI.Hud;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>The Research panel's card order and texts (game-play-research-panel task 4.1, spec research-panel).</summary>
    public sealed class ResearchPanelOrderTests
    {
        [Test]
        public void Order_ActiveThenQueuedNumbered_ThenAvailable_ThenLocked()
        {
            var r = ResearchProjectsTests.Abcde();
            r.Start("A");
            r.Enqueue("B");
            r.Enqueue("C");
            var order = ResearchPanel.CardOrder(r);
            CollectionAssert.AreEqual(new[] { "A", "B", "C", "D", "E", "N" }, order.Select(e => e.Project.Id).ToArray());
            Assert.AreEqual(ResearchCardKind.Active, order[0].Kind);
            Assert.AreEqual((ResearchCardKind.Queued, 1), (order[1].Kind, order[1].QueuePosition));
            Assert.AreEqual((ResearchCardKind.Queued, 2), (order[2].Kind, order[2].QueuePosition));
            Assert.AreEqual(ResearchCardKind.Available, order[3].Kind);
            Assert.AreEqual(ResearchCardKind.Locked, order[5].Kind, "N needs A");
        }

        [Test]
        public void InventedProjects_HaveNoCard()
        {
            var r = ResearchProjectsTests.Abcde();
            r.Invent("A");
            Assert.IsFalse(ResearchPanel.CardOrder(r).Any(e => e.Project.Id == "A"));
            Assert.AreEqual(ResearchCardKind.Available, ResearchPanel.CardOrder(r).First(e => e.Project.Id == "N").Kind);
        }

        [Test]
        public void LockedCard_NamesTheMissingPrerequisites()
        {
            var r = new ResearchSystem(new[]
            {
                ResearchCatalogue.Tree.Find(ResearchCatalogue.TripleChairLiftId),
                new ResearchProject("research.test.after", "After Triple", "Lifts", 10, new[] { ResearchCatalogue.TripleChairLiftId }, null),
            });
            Assert.AreEqual("Requires: Triple chairlift", ResearchPanel.RequiresText(r, "research.test.after"));
        }

        [Test]
        public void Texts()
        {
            Assert.AreEqual("Medium · Tl 50,000 / month", ResearchPanel.BudgetText(ResearchBudget.Medium));
            Assert.AreEqual("High · Tl 120,000 / month", ResearchPanel.BudgetText(ResearchBudget.High));
            Assert.AreEqual("None · Tl 0 / month", ResearchPanel.BudgetText(ResearchBudget.None));
            Assert.AreEqual("0 / 60 RP", ResearchPanel.PointsText(0, 60));
            Assert.AreEqual("11.6 / 60 RP", ResearchPanel.PointsText(11.666, 60));
            Assert.AreEqual("Paused (not enough money)", ResearchPanel.StatusText(ResearchStatus.PausedNoMoney));
            Assert.AreEqual("Paused (no budget)", ResearchPanel.StatusText(ResearchStatus.PausedNoBudget));
            Assert.AreEqual("Idle (no project)", ResearchPanel.StatusText(ResearchStatus.Idle));
            Assert.AreEqual("Researching", ResearchPanel.StatusText(ResearchStatus.Researching));
            Assert.AreEqual("7 December 2026", ResearchPanel.DateText(new DateTime(2026, 12, 7)));
        }
    }
}
