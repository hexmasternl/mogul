using System;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Research;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>The research catalogue and budget table (game-play-research-panel task 1.1).</summary>
    public sealed class ResearchCatalogueTests
    {
        [Test]
        public void Catalogue_HoldsTheTBarLiftProject()
        {
            Assert.AreSame(ResearchCatalogue.Tree.Nodes[0], ResearchCatalogue.All[0], "the catalogue is the research tree (game-research-tree)");
            var p = ResearchCatalogue.All[0];
            Assert.AreEqual("research.lifts.tbar", p.Id, "stable id: saves refer to it");
            Assert.AreEqual(ResearchCatalogue.TBarLiftId, p.Id);
            Assert.AreEqual("T-bar lift", p.Name);
            Assert.AreEqual("Lifts", p.Branch);
            Assert.AreEqual(60.0, p.Points);
            Assert.AreEqual(0, p.Prerequisites.Count);
            CollectionAssert.AreEqual(new[] { TowLiftCatalogue.TBarId }, p.Unlocks);
            Assert.AreEqual("T-bar", p.UnlocksText);
            Assert.AreSame(p, ResearchCatalogue.Find(ResearchCatalogue.All, "research.lifts.tbar"));
            Assert.IsNull(ResearchCatalogue.Find(ResearchCatalogue.All, "nope"));
        }

        [Test]
        public void Presets_MatchTheSpec()
        {
            Assert.AreEqual(0, ResearchBudgetPresets.MonthlyTaler(ResearchBudget.None));
            Assert.AreEqual(20_000, ResearchBudgetPresets.MonthlyTaler(ResearchBudget.Low));
            Assert.AreEqual(50_000, ResearchBudgetPresets.MonthlyTaler(ResearchBudget.Medium));
            Assert.AreEqual(120_000, ResearchBudgetPresets.MonthlyTaler(ResearchBudget.High));
            Assert.AreEqual(1000.0, ResearchBudgetPresets.TalerPerPoint);
            CollectionAssert.AreEqual(new[] { "None", "Low", "Medium", "High" },
                Array.ConvertAll(ResearchBudgetPresets.All, ResearchBudgetPresets.NameOf));
        }

        [Test]
        public void Instalment_NovemberAtMedium_HasTheRemainderOnTheLastDay()
        {
            Assert.AreEqual(1666, ResearchBudgetPresets.DailyInstalmentTaler(ResearchBudget.Medium, new DateTime(2026, 11, 1)));
            Assert.AreEqual(1666, ResearchBudgetPresets.DailyInstalmentTaler(ResearchBudget.Medium, new DateTime(2026, 11, 29)));
            Assert.AreEqual(1686, ResearchBudgetPresets.DailyInstalmentTaler(ResearchBudget.Medium, new DateTime(2026, 11, 30)));
            Assert.AreEqual(1612, ResearchBudgetPresets.DailyInstalmentTaler(ResearchBudget.Medium, new DateTime(2026, 12, 7)));
        }
    }
}
