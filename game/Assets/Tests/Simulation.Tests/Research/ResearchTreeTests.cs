using System.Linq;
using Mogul.Simulation.Research;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>The research tree data and loader (game-research-tree task 1.1).</summary>
    public sealed class ResearchTreeTests
    {
        internal const string SmallTree = @"{
  ""version"": 1,
  ""startSet"": [""item.a""],
  ""nodes"": [
    { ""id"": ""research.ops.first"", ""branch"": ""operations"", ""name"": ""First"", ""description"": ""The first."",
      ""costMonths"": 2, ""prerequisites"": [], ""unlocks"": [], ""effects"": [ { ""key"": ""lift.wear-rate"", ""multiplier"": 0.9 } ] },
    { ""id"": ""research.lifts.one"", ""branch"": ""lifts"", ""name"": ""One"", ""costMonths"": 1, ""costPoints"": 60,
      ""prerequisites"": [], ""unlocks"": [""item.b""], ""unlocksText"": ""B"" },
    { ""id"": ""research.lifts.two"", ""branch"": ""lifts"", ""name"": ""Two"", ""costMonths"": 1.5,
      ""prerequisites"": [""research.lifts.one""], ""unlocks"": [""item.c"", ""item.d""] },
    { ""id"": ""research.snow.later"", ""branch"": ""snow"", ""name"": ""Later"", ""costMonths"": 3,
      ""prerequisites"": [""research.lifts.two""], ""unlocks"": [], ""planned"": true }
  ]
}";

        [Test]
        public void Branches_AreTheFiveInOrder()
        {
            CollectionAssert.AreEqual(new[] { "Lifts", "Pistes & Snow", "Hospitality", "Infrastructure", "Operations" },
                ResearchBranches.All.Select(ResearchBranches.NameOf).ToArray());
        }

        [Test]
        public void Parse_ReadsNodesPrerequisitesUnlocksAndEffects()
        {
            var tree = ResearchTree.Parse(SmallTree);
            Assert.AreEqual(1, tree.Version);
            CollectionAssert.AreEqual(new[] { "item.a" }, tree.StartSet);
            CollectionAssert.AreEqual(new[] { "research.ops.first", "research.lifts.one", "research.lifts.two", "research.snow.later" },
                tree.Nodes.Select(n => n.Id).ToArray());

            var two = tree.Find("research.lifts.two");
            Assert.AreEqual(ResearchBranch.Lifts, two.BranchKind);
            Assert.AreEqual("Lifts", two.Branch);
            CollectionAssert.AreEqual(new[] { "research.lifts.one" }, two.Prerequisites);
            CollectionAssert.AreEqual(new[] { "item.c", "item.d" }, two.Unlocks);
            Assert.IsFalse(two.Planned);

            var first = tree.Find("research.ops.first");
            Assert.AreEqual(ResearchBranch.Operations, first.BranchKind);
            Assert.AreEqual("The first.", first.Description);
            Assert.AreEqual(1, first.Effects.Count);
            Assert.AreEqual("lift.wear-rate", first.Effects[0].Key);
            Assert.AreEqual(0.9, first.Effects[0].Multiplier, 1e-12);

            Assert.IsTrue(tree.Find("research.snow.later").Planned);
            Assert.AreEqual(ResearchBranch.PistesAndSnow, tree.Find("research.snow.later").BranchKind);
            CollectionAssert.AreEqual(new[] { "research.lifts.one", "research.lifts.two" }, tree.NodesIn(ResearchBranch.Lifts).Select(n => n.Id).ToArray());
            Assert.IsNull(tree.Find("nope"));
        }

        [Test]
        public void Parse_ConvertsMonthsAtTheMediumRate_UnlessPointsAreGiven()
        {
            Assert.AreEqual(50.0, ResearchTree.PointsPerMonthAtMedium, 1e-12, "Tl 50,000 a month at Tl 1,000 per point");
            var tree = ResearchTree.Parse(SmallTree);
            Assert.AreEqual(100.0, tree.Find("research.ops.first").Points, 1e-9);
            Assert.AreEqual(75.0, tree.Find("research.lifts.two").Points, 1e-9);
            Assert.AreEqual(60.0, tree.Find("research.lifts.one").Points, 1e-9, "costPoints overrides the months");
            Assert.AreEqual(1.5, tree.Find("research.lifts.two").CostMonths, 1e-12);

            var tuned = ResearchTree.Parse(SmallTree, 10);
            Assert.AreEqual(20.0, tuned.Find("research.ops.first").Points, 1e-9, "one rate change rebalances the tree");
        }

        [Test]
        public void Parse_RefusesText_ThatIsNotJson()
        {
            Assert.Throws<System.FormatException>(() => ResearchTree.Parse("not a tree"));
        }
    }
}
