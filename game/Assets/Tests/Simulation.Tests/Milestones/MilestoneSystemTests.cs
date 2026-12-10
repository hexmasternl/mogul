using System.Linq;
using Mogul.Simulation.Milestones;
using NUnit.Framework;

namespace Mogul.Tests.Milestones
{
    /// <summary>The milestone system's evaluation (game-play-milestones task 2.1).</summary>
    public sealed class MilestoneSystemTests
    {
        private sealed class World
        {
            public int Lifts;
            public int Slopes;
            public int Stars = 1;
            public int Visitors;
            public long Now = 1000;

            public MilestoneSystem System() => new MilestoneSystem(MilestoneCatalogue.All,
                new MilestoneContext(() => Lifts, () => Slopes, null, () => Stars, () => Visitors), () => Now);
        }

        [Test]
        public void NewGame_EveryMilestoneIsActiveOrUpcoming()
        {
            var system = new World().System();
            Assert.AreEqual(MilestoneStatus.Active, system.StatusOf(MilestoneCatalogue.FirstLiftId));
            Assert.AreEqual(MilestoneStatus.Active, system.StatusOf(MilestoneCatalogue.FirstSlopeId));
            Assert.AreEqual(MilestoneStatus.Upcoming, system.StatusOf(MilestoneCatalogue.Lifts3Id));
            Assert.AreEqual(0, system.UnclaimedCount);
        }

        [Test]
        public void AChain_AdvancesOneStepPerEvaluation()
        {
            var world = new World { Lifts = 1, Visitors = 1200 };
            var system = world.System();

            var first = system.Evaluate();
            CollectionAssert.AreEqual(new[] { MilestoneCatalogue.FirstLiftId }, first.Select(m => m.Id).ToArray());
            Assert.AreEqual(MilestoneStatus.Active, system.StatusOf(MilestoneCatalogue.Visitors100Id), "its prerequisite completed in that evaluation");

            var second = system.Evaluate();
            CollectionAssert.AreEqual(new[] { MilestoneCatalogue.Visitors100Id }, second.Select(m => m.Id).ToArray());
            Assert.AreEqual(MilestoneStatus.Active, system.StatusOf(MilestoneCatalogue.Visitors1000Id), "active but not completed");

            var third = system.Evaluate();
            CollectionAssert.AreEqual(new[] { MilestoneCatalogue.Visitors1000Id }, third.Select(m => m.Id).ToArray());
            CollectionAssert.IsEmpty(system.Evaluate());
        }

        [Test]
        public void ACompletedMilestone_StaysCompleted_AfterItsMetricFalls()
        {
            var world = new World { Lifts = 3 };
            var system = world.System();
            system.Evaluate();
            system.Evaluate();
            Assert.AreEqual(MilestoneStatus.Completed, system.StatusOf(MilestoneCatalogue.Lifts3Id));
            var completedAt = system.StateOf(MilestoneCatalogue.Lifts3Id).CompletedAt;

            world.Lifts = 2; // one lift demolished
            world.Now = 5000;
            system.Evaluate();
            Assert.AreEqual(MilestoneStatus.Completed, system.StatusOf(MilestoneCatalogue.Lifts3Id));
            Assert.AreEqual(completedAt, system.StateOf(MilestoneCatalogue.Lifts3Id).CompletedAt, "the date is kept");
        }

        [Test]
        public void TwoRunsOnTheSameState_GiveTheSameResult()
        {
            string[] Run()
            {
                var system = new World { Lifts = 4, Slopes = 2, Stars = 4, Visitors = 2000 }.System();
                return Enumerable.Range(0, 4).SelectMany(_ => system.Evaluate().Select(m => m.Id))
                    .Concat(MilestoneCatalogue.All.Select(m => m.Id + ":" + system.StatusOf(m.Id))).ToArray();
            }

            CollectionAssert.AreEqual(Run(), Run());
        }

        [Test]
        public void Evaluate_RaisesCompletedAndChanged_OnlyWhenSomethingCompleted()
        {
            var world = new World();
            var system = world.System();
            var changed = 0;
            var completed = 0;
            system.Changed += () => changed++;
            system.Completed += list => completed += list.Count;
            system.Evaluate();
            Assert.AreEqual(0, changed);
            world.Lifts = 1;
            world.Slopes = 1;
            system.Evaluate();
            Assert.AreEqual(1, changed);
            Assert.AreEqual(2, completed);
            Assert.AreEqual(2, system.UnclaimedCount);
        }
    }
}
