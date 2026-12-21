using System.Linq;
using Mogul.Simulation.Milestones;
using NUnit.Framework;

namespace Mogul.Tests.Milestones
{
    /// <summary>The milestone catalogue and its check (game-play-milestones task 1.1).</summary>
    public sealed class MilestoneCatalogueTests
    {
        [Test]
        public void Catalogue_HasTheStartingSet_AndPassesTheCheck()
        {
            CollectionAssert.IsEmpty(MilestoneCatalogue.Check(MilestoneCatalogue.All));
            Assert.AreEqual(8, MilestoneCatalogue.All.Count);
            CollectionAssert.AllItemsAreUnique(MilestoneCatalogue.All.Select(m => m.Id));
            foreach (var m in MilestoneCatalogue.All.Where(m => m.PrerequisiteId != null))
            {
                Assert.IsNotNull(MilestoneCatalogue.Find(m.PrerequisiteId), m.Id);
            }
        }

        [Test]
        public void Chairlift2200_IsLimitedToChairlifts()
        {
            var m = MilestoneCatalogue.Find(MilestoneCatalogue.Chairlift2200Id);
            Assert.AreEqual(MilestoneMetric.HighestTopStation, m.Metric);
            Assert.AreEqual(MilestoneLiftKind.Chairlift, m.LiftKind);
            Assert.AreEqual(2200, m.Target);
            Assert.AreEqual(MilestoneCatalogue.Lifts3Id, m.PrerequisiteId);
            Assert.AreEqual("Tl 250,000", m.Reward.Text);
        }

        [Test]
        public void DuplicateId_FailsTheCheck_NamingTheId()
        {
            var problems = MilestoneCatalogue.Check(new[]
            {
                new MilestoneDefinition("a", "A", MilestoneMetric.Lifts, 1, new TalerGrant(1)),
                new MilestoneDefinition("a", "A again", MilestoneMetric.Slopes, 1, new TalerGrant(1)),
            });
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("a", problems[0]);
            StringAssert.Contains("Duplicate", problems[0]);
        }

        [Test]
        public void Loop_FailsTheCheck_NamingTheIds()
        {
            var problems = MilestoneCatalogue.Check(new[]
            {
                new MilestoneDefinition("x", "X", MilestoneMetric.Lifts, 1, new TalerGrant(1), "y"),
                new MilestoneDefinition("y", "Y", MilestoneMetric.Lifts, 2, new TalerGrant(1), "x"),
                new MilestoneDefinition("z", "Z", MilestoneMetric.Lifts, 3, new TalerGrant(1), "x"),
            });
            Assert.AreEqual(1, problems.Count, string.Join("\n", problems));
            StringAssert.Contains("cycle", problems[0]);
            StringAssert.Contains("x", problems[0]);
            StringAssert.Contains("y", problems[0]);
            StringAssert.DoesNotContain("z", problems[0]);
        }

        [Test]
        public void UnknownPrerequisite_FailsTheCheck()
        {
            var problems = MilestoneCatalogue.Check(new[] { new MilestoneDefinition("a", "A", MilestoneMetric.Lifts, 1, new TalerGrant(1), "nope") });
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("nope", problems[0]);
        }

        [Test]
        public void ForAMap_TheChairliftMilestoneAsks1000mAboveTheValley_AtMostTheSummitBand()
        {
            Assert.AreSame(MilestoneCatalogue.All, MilestoneCatalogue.For(null));
            var onBase = MilestoneCatalogue.For(Mogul.Simulation.Terrain.MapProfile.Base);
            CollectionAssert.AreEqual(MilestoneCatalogue.All, onBase, "1,200 + 1,000 m = 2,200 m on the base map: the same definitions");

            var low = Mogul.Simulation.Terrain.MapProfile.Base.Clone();
            low.ValleyFloor = 800f;
            low.SummitBand = 1750f;
            low.Summit = 1950f;
            var list = MilestoneCatalogue.For(low);
            var m = list.First(d => d.Id == MilestoneCatalogue.Chairlift2200Id);
            Assert.AreEqual(1750, m.Target, "800 + 1,000 m is above the summit band: the band");
            Assert.AreEqual("Build a chairlift to 1,750 m", m.Title);
            Assert.AreEqual(MilestoneLiftKind.Chairlift, m.LiftKind);
            Assert.AreEqual(MilestoneCatalogue.Lifts3Id, m.PrerequisiteId);
            Assert.AreEqual(MilestoneCatalogue.All.Count, list.Count);
            CollectionAssert.IsEmpty(MilestoneCatalogue.Check(list));

            var high = Mogul.Simulation.Terrain.MapProfile.Base.Clone();
            high.ValleyFloor = 1600f;
            high.SummitBand = 3150f;
            Assert.AreEqual(2600, MilestoneCatalogue.For(high).First(d => d.Id == MilestoneCatalogue.Chairlift2200Id).Target);
        }
    }
}
