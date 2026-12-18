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

        /// <summary>A tree with a size table (game-research-cost-tiers D1); {0} is the Medium months.</summary>
        private static string SizedTree(string mediumMonths) => @"{
  ""version"": 1,
  ""startSet"": [],
  ""sizes"": { ""small"": 0.5, ""medium"": " + mediumMonths + @", ""large"": 2 },
  ""nodes"": [
    { ""id"": ""n.small"", ""branch"": ""lifts"", ""name"": ""S"", ""size"": ""small"", ""prerequisites"": [], ""unlocks"": [""item.a""] },
    { ""id"": ""n.medium"", ""branch"": ""lifts"", ""name"": ""M"", ""size"": ""medium"", ""prerequisites"": [], ""unlocks"": [""item.b""] },
    { ""id"": ""n.large"", ""branch"": ""lifts"", ""name"": ""L"", ""size"": ""large"", ""prerequisites"": [], ""unlocks"": [""item.c""] },
    { ""id"": ""n.major"", ""branch"": ""lifts"", ""name"": ""X"", ""size"": ""major"", ""costMonths"": 8, ""prerequisites"": [], ""unlocks"": [""item.d""] },
    { ""id"": ""n.first"", ""branch"": ""lifts"", ""name"": ""F"", ""size"": ""major"", ""costMonths"": 1, ""costPoints"": 60, ""prerequisites"": [], ""unlocks"": [""item.e""] },
    { ""id"": ""n.none"", ""branch"": ""lifts"", ""name"": ""N"", ""costMonths"": 3, ""prerequisites"": [], ""unlocks"": [""item.f""] }
  ]
}";

        [Test]
        public void Parse_SizedNodes_CostTheirSizeFromTheTable()
        {
            var tree = ResearchTree.Parse(SizedTree("1"));
            Assert.AreEqual(25.0, tree.Find("n.small").Points, 1e-9, "Small node cost: 0.5 month at 50 points a month");
            Assert.AreEqual(50.0, tree.Find("n.medium").Points, 1e-9);
            Assert.AreEqual(100.0, tree.Find("n.large").Points, 1e-9);
            Assert.AreEqual(0.5, tree.Find("n.small").CostMonths, 1e-12);
            Assert.AreEqual(ResearchNodeSize.Small, tree.Find("n.small").Size);
            Assert.AreEqual(ResearchNodeSize.Medium, tree.Find("n.medium").Size);
            Assert.AreEqual(ResearchNodeSize.Large, tree.Find("n.large").Size);
            Assert.IsFalse(tree.Find("n.small").HasOwnCost);
            Assert.AreEqual(0.5, tree.SizeMonths[ResearchNodeSize.Small], 1e-12);
        }

        [Test]
        public void Parse_MajorNodes_KeepTheirOwnCost()
        {
            var tree = ResearchTree.Parse(SizedTree("1"));
            Assert.AreEqual(ResearchNodeSize.Major, tree.Find("n.major").Size);
            Assert.AreEqual(400.0, tree.Find("n.major").Points, 1e-9);
            Assert.AreEqual(60.0, tree.Find("n.first").Points, 1e-9, "costPoints still overrides the months");
            Assert.IsTrue(tree.Find("n.major").HasOwnCost);
            Assert.AreEqual(ResearchNodeSize.Unknown, tree.Find("n.none").Size, "a node without a size is Unknown, for the check to report");
            Assert.AreEqual(150.0, tree.Find("n.none").Points, 1e-9);
        }

        [Test]
        public void Parse_TuningASize_ChangesEveryNodeOfThatSize()
        {
            var tree = ResearchTree.Parse(SizedTree("1.5"));
            Assert.AreEqual(75.0, tree.Find("n.medium").Points, 1e-9, "Tuning a size: Medium at 1.5 months");
            Assert.AreEqual(25.0, tree.Find("n.small").Points, 1e-9);
        }

        [Test]
        public void Parse_RefusesText_ThatIsNotJson()
        {
            Assert.Throws<System.FormatException>(() => ResearchTree.Parse("not a tree"));
        }
    }
}
