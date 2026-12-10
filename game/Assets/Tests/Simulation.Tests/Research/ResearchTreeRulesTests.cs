using Mogul.Simulation.Research;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>Node states and the start / queue rules on the shipped tree (game-research-tree task 2.1).</summary>
    public sealed class ResearchTreeRulesTests
    {
        private const string Triple = "research.lifts.triple-chair";
        private const string Quad = "research.lifts.quad-chair";
        private const string DetQuad = "research.lifts.detachable-quad";
        private const string Gondola = "research.lifts.gondola";

        [Test]
        public void NewGame_States()
        {
            var r = new ResearchSystem();
            Assert.AreEqual(ResearchNodeState.Available, r.StateOf(Triple));
            Assert.AreEqual(ResearchNodeState.Locked, r.StateOf(DetQuad));
            Assert.AreEqual(ResearchNodeState.Locked, r.StateOf(Gondola), "a real node behind the Detachable Six");
            Assert.AreEqual(ResearchNodeState.ComingSoon, r.StateOf("research.snow.grooming-basics"));
            Assert.AreEqual(ResearchNodeState.Available, r.StateOf("research.hospitality.hotels"));
        }

        [Test]
        public void States_FollowProgress()
        {
            var r = new ResearchSystem();
            r.Start(Triple);
            Assert.AreEqual(ResearchNodeState.InProgress, r.StateOf(Triple));
            Assert.IsTrue(r.Enqueue(Quad));
            Assert.AreEqual(ResearchNodeState.Queued, r.StateOf(Quad));
            r.Invent(Triple);
            Assert.AreEqual(ResearchNodeState.Invented, r.StateOf(Triple));
            Assert.AreEqual(ResearchNodeState.InProgress, r.StateOf(Quad), "the queued Quad starts once the Triple chairlift is invented");
        }

        [Test]
        public void AvailableAfterItsPrerequisite()
        {
            var r = new ResearchSystem();
            r.Invent(Triple);
            Assert.AreEqual(ResearchNodeState.Available, r.StateOf(Quad));
        }

        [Test]
        public void LuxuryHotels_NeedBothNodes()
        {
            var r = new ResearchSystem();
            r.Invent("research.hospitality.hotels");
            Assert.AreEqual(ResearchNodeState.Locked, r.StateOf("research.hospitality.luxury-hotels"));
            r.Invent("research.hospitality.luxury-apartments");
            Assert.AreEqual(ResearchNodeState.Available, r.StateOf("research.hospitality.luxury-hotels"));
        }

        [Test]
        public void QueueBehindTheActivePrerequisite()
        {
            var r = new ResearchSystem();
            r.Start(Triple);
            Assert.IsTrue(r.CanQueue(Quad));
            Assert.IsTrue(r.Enqueue(Quad));
            Assert.IsTrue(r.Enqueue(DetQuad), "behind the queued Quad");
            CollectionAssert.AreEqual(new[] { Quad, DetQuad }, r.Queue);
            Assert.IsFalse(r.MoveQueued(DetQuad, -1), "never ahead of its prerequisite");
            CollectionAssert.AreEqual(new[] { Quad, DetQuad }, r.Queue);
        }

        [Test]
        public void StartingANodeWithAMissingPrerequisite_IsRefused()
        {
            var r = new ResearchSystem();
            Assert.IsFalse(r.Start(DetQuad));
            Assert.IsNull(r.ActiveId);
            Assert.IsFalse(r.Enqueue(DetQuad), "nothing ahead of it either");
            Assert.IsNull(r.ActiveId);
            Assert.AreEqual(0, r.Queue.Count);
        }

        [Test]
        public void CancellingThePrerequisite_RemovesItsQueuedDependants()
        {
            var r = new ResearchSystem();
            r.Start(Triple);
            r.Enqueue(Quad);
            r.Enqueue(DetQuad);
            r.Enqueue("research.hospitality.hotels");
            Assert.IsTrue(r.Stop());
            CollectionAssert.DoesNotContain(r.Queue, Quad);
            CollectionAssert.DoesNotContain(r.Queue, DetQuad);
            Assert.AreEqual("research.hospitality.hotels", r.ActiveId, "the next independent project starts");
        }

        [Test]
        public void RemovingAQueuedPrerequisite_RemovesItsDependants()
        {
            var r = new ResearchSystem();
            r.Start(Triple);
            r.Enqueue(Quad);
            r.Enqueue(DetQuad);
            Assert.IsTrue(r.RemoveQueued(Quad));
            Assert.AreEqual(0, r.Queue.Count);
            Assert.AreEqual(Triple, r.ActiveId);
        }

        [Test]
        public void PlannedNodes_CannotBeStartedQueuedOrInvented()
        {
            var r = new ResearchSystem();
            const string Grooming = "research.snow.grooming-basics";
            r.Start("research.hospitality.hotels");
            Assert.IsFalse(r.Start(Grooming));
            Assert.IsFalse(r.Enqueue(Grooming));
            Assert.IsFalse(r.Invent(Grooming));
            Assert.AreEqual(ResearchNodeState.ComingSoon, r.StateOf(Grooming));
            Assert.IsFalse(r.CanQueue("research.snow.winch-groomer"), "a planned prerequisite never counts as invented");
        }

        [Test]
        public void GondolaAndCableCar_FollowTheDetachableSix()
        {
            // research-tree-view: the Gondola and Cable car nodes are no longer "Coming soon" (game-play-tbar-start-lift).
            var r = new ResearchSystem();
            foreach (var id in new[] { Triple, Quad, DetQuad, "research.lifts.detachable-six" })
            {
                Assert.IsTrue(r.Invent(id), id);
            }

            Assert.AreEqual(ResearchNodeState.Available, r.StateOf(Gondola));
            Assert.AreEqual(ResearchNodeState.Locked, r.StateOf("research.lifts.cable-car"));
            Assert.IsTrue(r.Invent(Gondola));
            Assert.AreEqual(ResearchNodeState.Available, r.StateOf("research.lifts.cable-car"));
        }
    }
}
