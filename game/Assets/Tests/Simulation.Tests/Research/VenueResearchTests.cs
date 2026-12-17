using System.IO;
using System.Linq;
using Mogul.Simulation.Research;
using Mogul.Simulation.Services.FoodAndDrink;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>Venue research nodes (game-play-food-drink-catalogue-expansion task 1.3, design §9).</summary>
    public sealed class VenueResearchTests
    {
        private const string RegionalCuisine = "research.hospitality.regional-cuisine";
        private const string FineDining = "research.hospitality.fine-dining";

        private static ResearchTree FromDisk() =>
            ResearchTree.Parse(File.ReadAllText("Assets/Mogul/Content/Resources/Research/research-tree.json"));

        [Test]
        public void ShippedTree_PassesTheValidator()
        {
            CollectionAssert.IsEmpty(ResearchTreeValidator.Check(FromDisk()));
        }

        [Test]
        public void EveryBuildableVenue_IsInTheStartSetOrUnlockedByExactlyOneNode()
        {
            var tree = FromDisk();
            foreach (var d in VenueCatalogue.Buildable)
            {
                var inStart = tree.StartSet.Contains(d.Id) ? 1 : 0;
                var nodes = tree.Nodes.Count(n => n.Unlocks.Contains(d.Id));
                Assert.AreEqual(1, inStart + nodes, d.Id);
            }

            CollectionAssert.Contains(tree.StartSet, "venue.restaurant.regular");
        }

        [Test]
        public void NewNodes_HaveTheirCostsAndPrerequisites()
        {
            var tree = FromDisk();
            var regional = tree.Find(RegionalCuisine);
            var fine = tree.Find(FineDining);
            Assert.IsNotNull(regional);
            Assert.IsNotNull(fine);
            // game-research-cost-tiers D3: Regional cuisine is Medium (1 month), Fine dining Large (2 months).
            Assert.AreEqual(1.0, regional.CostMonths, 1e-9);
            Assert.AreEqual(2.0, fine.CostMonths, 1e-9);
            Assert.AreEqual(ResearchNodeSize.Medium, regional.Size);
            Assert.AreEqual(ResearchNodeSize.Large, fine.Size);
            CollectionAssert.AreEqual(new[] { "research.hospitality.village-dining" }, regional.Prerequisites);
            CollectionAssert.AreEqual(new[] { RegionalCuisine }, fine.Prerequisites);
        }

        [Test]
        public void FineDining_IsLockedUntilRegionalCuisineIsInvented()
        {
            var r = new ResearchSystem();
            r.Invent("research.hospitality.village-dining");
            Assert.AreEqual(ResearchNodeState.Locked, r.StateOf(FineDining));
            r.Invent(RegionalCuisine);
            Assert.AreEqual(ResearchNodeState.Off, r.StateOf(FineDining));
        }

        [Test]
        public void TripleChairlift_IsStillTheCheapestNonPlannedMajorNode()
        {
            // game-research-cost-tiers D2: the venue nodes are Small/Medium/Large and may cost less.
            var tree = FromDisk();
            var triple = tree.Find(ResearchCatalogue.TripleChairLiftId);
            foreach (var n in tree.Nodes.Where(n => !n.Planned && n != triple && n.Size == ResearchNodeSize.Major))
            {
                Assert.Greater(n.Points, triple.Points, n.Id);
            }
        }
    }
}
