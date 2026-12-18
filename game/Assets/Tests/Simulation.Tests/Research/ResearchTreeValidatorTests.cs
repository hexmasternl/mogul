using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Research;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>The research tree check on small bad trees (game-research-tree task 1.2).</summary>
    public sealed class ResearchTreeValidatorTests
    {
        private static readonly string[] Items = { "item.a", "item.b", "item.c" };

        private static ResearchNode Node(string id, string[] needs = null, string[] unlocks = null, double points = 50,
            string branch = "lifts", ResearchEffect[] effects = null, bool planned = false,
            ResearchNodeSize size = ResearchNodeSize.Major, bool ownCost = true, string sizeId = null)
        {
            ResearchBranches.TryParse(branch, out var kind);
            return new ResearchNode(id, id, kind, branch, 1, points, needs, unlocks, null, null, effects, planned, size, ownCost, sizeId);
        }

        private static List<string> Check(params ResearchNode[] nodes) =>
            ResearchTreeValidator.Check(new ResearchTree(1, new[] { "item.a" }, nodes), Items, liftTypeIds: new[] { "item.c" });

        private static void AssertReports(List<string> problems, params string[] words)
        {
            Assert.IsTrue(problems.Any(p => words.All(p.Contains)), $"expected a problem naming {string.Join(", ", words)}; got: {string.Join(" | ", problems)}");
        }

        [Test]
        public void GoodTree_HasNoProblems()
        {
            var problems = Check(Node("n.b", unlocks: new[] { "item.b" }), Node("n.c", new[] { "n.b" }, new[] { "item.c" }),
                Node("n.later", new[] { "n.c" }, planned: true));
            CollectionAssert.IsEmpty(problems);
        }

        [Test]
        public void DuplicateId_IsReported()
        {
            AssertReports(Check(Node("n.b", unlocks: new[] { "item.b" }), Node("n.b", unlocks: new[] { "item.c" })), "Duplicate", "n.b");
        }

        [Test]
        public void UnknownPrerequisite_IsReported()
        {
            AssertReports(Check(Node("n.b", new[] { "n.ghost" }, new[] { "item.b", "item.c" })), "unknown node", "n.ghost", "n.b");
        }

        [Test]
        public void Cycle_IsReportedNamingBothNodes()
        {
            AssertReports(Check(Node("A", new[] { "B" }, new[] { "item.b" }), Node("B", new[] { "A" }, new[] { "item.c" })), "cycle", "A", "B");
        }

        [Test]
        public void UnknownUnlock_OnANodeThatIsNotPlanned_IsReported()
        {
            AssertReports(Check(Node("n.b", unlocks: new[] { "item.b", "item.c", "item.zz" })), "unknown item", "item.zz");
            CollectionAssert.IsEmpty(Check(Node("n.b", unlocks: new[] { "item.b", "item.c" }), Node("n.p", unlocks: new[] { "feature.later" }, planned: true)),
                "a planned node may name items that don't exist yet");
        }

        [Test]
        public void OrphanItem_IsReported()
        {
            AssertReports(Check(Node("n.b", unlocks: new[] { "item.b" })), "item.c", "not reachable");
        }

        [Test]
        public void ItemUnlockedTwice_IsReported()
        {
            AssertReports(Check(Node("n.b", unlocks: new[] { "item.b", "item.c" }), Node("n.c", unlocks: new[] { "item.c" })), "item.c", "twice");
            AssertReports(Check(Node("n.b", unlocks: new[] { "item.a", "item.b", "item.c" })), "item.a", "twice", "start set");
        }

        [Test]
        public void UnknownEffect_IsReported()
        {
            AssertReports(Check(Node("n.b", unlocks: new[] { "item.b", "item.c" }), Node("n.fx", effects: new[] { new ResearchEffect("lift.speed", 1.1) })),
                "unknown effect", "lift.speed", "n.fx");
        }

        [Test]
        public void ZeroCost_IsReported()
        {
            AssertReports(Check(Node("n.b", unlocks: new[] { "item.b", "item.c" }, points: 0)), "n.b", "cost");
        }

        [Test]
        public void SizedNodesWithoutOwnCost_AndMajorLiftNode_HaveNoProblems()
        {
            CollectionAssert.IsEmpty(Check(Node("n.b", unlocks: new[] { "item.b" }, size: ResearchNodeSize.Small, ownCost: false),
                Node("n.c", unlocks: new[] { "item.c" }), Node("n.m", size: ResearchNodeSize.Medium, ownCost: false, planned: true),
                Node("n.l", size: ResearchNodeSize.Large, ownCost: false, planned: true)));
        }

        [Test]
        public void MissingSize_IsReported()
        {
            AssertReports(Check(Node("n.b", unlocks: new[] { "item.b", "item.c" }), Node("n.x", size: ResearchNodeSize.Unknown, planned: true)),
                "n.x", "no size");
            AssertReports(Check(Node("n.b", unlocks: new[] { "item.b", "item.c" }), Node("n.x", size: ResearchNodeSize.Unknown, sizeId: "huge", planned: true)),
                "n.x", "unknown size", "huge");
        }

        [Test]
        public void SizedNodeWithItsOwnCost_IsReported()
        {
            AssertReports(Check(Node("research.lifts.extra-carriers", unlocks: new[] { "item.b" }, size: ResearchNodeSize.Small, ownCost: true),
                Node("n.c", unlocks: new[] { "item.c" })), "research.lifts.extra-carriers", "does not follow its size");
        }

        [Test]
        public void MajorNodeWithoutOwnCost_IsReported()
        {
            AssertReports(Check(Node("n.b", unlocks: new[] { "item.b", "item.c" }, ownCost: false)), "n.b", "Major", "no cost of its own");
        }

        [Test]
        public void LiftTypeThatIsNotMajor_IsReported()
        {
            AssertReports(Check(Node("n.b", unlocks: new[] { "item.b" }),
                Node("research.lifts.quad-chair", unlocks: new[] { "item.c" }, size: ResearchNodeSize.Medium, ownCost: false)),
                "research.lifts.quad-chair", "lift-type node must be Major");
        }

        [Test]
        public void ShippedLiftTypeIds_AreTheLiftCatalogues()
        {
            var lifts = ResearchItems.LiftTypeIds();
            CollectionAssert.Contains(lifts, "lift.chair.quad");
            CollectionAssert.Contains(lifts, "lift.gondola.8");
            CollectionAssert.DoesNotContain(lifts, "upgrade.lift.extra-carriers");
            CollectionAssert.DoesNotContain(lifts, "hotel.small.regular");
        }

        [Test]
        public void UnknownBranch_AndNodeWithNothingToGain_AreReported()
        {
            var problems = Check(Node("n.b", unlocks: new[] { "item.b", "item.c" }, branch: "space"), Node("n.empty"));
            AssertReports(problems, "n.b", "branch", "space");
            AssertReports(problems, "n.empty", "nothing");
        }
    }
}
