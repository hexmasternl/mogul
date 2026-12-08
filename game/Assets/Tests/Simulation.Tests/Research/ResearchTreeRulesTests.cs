using Mogul.Simulation.Research;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>Node states and the start / queue rules on the shipped tree (game-research-tree task 2.1).</summary>
    public sealed class ResearchTreeRulesTests
    {
        private const string TBar = "research.lifts.tbar";
        private const string Triple = "research.lifts.triple-chair";
        private const string Quad = "research.lifts.quad-chair";
        private const string Gondola = "research.lifts.gondola";

        [Test]
        public void NewGame_States()
        {
            var r = new ResearchSystem();
            Assert.AreEqual(ResearchNodeState.Available, r.StateOf(TBar));
            Assert.AreEqual(ResearchNodeState.Locked, r.StateOf(Quad));
            Assert.AreEqual(ResearchNodeState.ComingSoon, r.StateOf(Gondola));
            Assert.AreEqual(ResearchNodeState.Available, r.StateOf("research.hospitality.hotels"));
        }

        [Test]
        public void States_FollowProgress()
        {
            var r = new ResearchSystem();
            r.Start(TBar);
            Assert.AreEqual(ResearchNodeState.InProgress, r.StateOf(TBar));
            Assert.IsTrue(r.Enqueue(Triple));
            Assert.AreEqual(ResearchNodeState.Queued, r.StateOf(Triple));
            r.Invent(TBar);
            Assert.AreEqual(ResearchNodeState.Invented, r.StateOf(TBar));
            Assert.AreEqual(ResearchNodeState.InProgress, r.StateOf(Triple), "the queued Triple starts once the T-bar is invented");
        }

        [Test]
        public void AvailableAfterItsPrerequisite()
        {
            var r = new ResearchSystem();
            r.Invent(TBar);
            Assert.AreEqual(ResearchNodeState.Available, r.StateOf(Triple));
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
            r.Start(TBar);
            Assert.IsTrue(r.CanQueue(Triple));
            Assert.IsTrue(r.Enqueue(Triple));
            Assert.IsTrue(r.Enqueue(Quad), "behind the queued Triple");
            CollectionAssert.AreEqual(new[] { Triple, Quad }, r.Queue);
            Assert.IsFalse(r.MoveQueued(Quad, -1), "never ahead of its prerequisite");
            CollectionAssert.AreEqual(new[] { Triple, Quad }, r.Queue);
        }

        [Test]
        public void StartingANodeWithAMissingPrerequisite_IsRefused()
        {
            var r = new ResearchSystem();
            Assert.IsFalse(r.Start(Quad));
            Assert.IsNull(r.ActiveId);
            Assert.IsFalse(r.Enqueue(Quad), "nothing ahead of it either");
            Assert.IsNull(r.ActiveId);
            Assert.AreEqual(0, r.Queue.Count);
        }

        [Test]
        public void CancellingThePrerequisite_RemovesItsQueuedDependants()
        {
            var r = new ResearchSystem();
            r.Start(TBar);
            r.Enqueue(Triple);
            r.Enqueue(Quad);
            r.Enqueue("research.hospitality.hotels");
            Assert.IsTrue(r.Stop());
            CollectionAssert.DoesNotContain(r.Queue, Triple);
            CollectionAssert.DoesNotContain(r.Queue, Quad);
            Assert.AreEqual("research.hospitality.hotels", r.ActiveId, "the next independent project starts");
        }

        [Test]
        public void RemovingAQueuedPrerequisite_RemovesItsDependants()
        {
            var r = new ResearchSystem();
            r.Start(TBar);
            r.Enqueue(Triple);
            r.Enqueue(Quad);
            Assert.IsTrue(r.RemoveQueued(Triple));
            Assert.AreEqual(0, r.Queue.Count);
            Assert.AreEqual(TBar, r.ActiveId);
        }

        [Test]
        public void PlannedNodes_CannotBeStartedQueuedOrInvented()
        {
            var r = new ResearchSystem();
            foreach (var id in new[] { TBar, Triple, Quad, "research.lifts.detachable-quad", "research.lifts.detachable-six" })
            {
                Assert.IsTrue(r.Invent(id), id);
            }

            r.Start("research.hospitality.hotels");
            Assert.IsFalse(r.Start(Gondola));
            Assert.IsFalse(r.Enqueue(Gondola));
            Assert.IsFalse(r.Invent(Gondola));
            Assert.AreEqual(ResearchNodeState.ComingSoon, r.StateOf(Gondola));
            Assert.IsFalse(r.CanQueue("research.lifts.cable-car"), "a planned prerequisite never counts as invented");
        }
    }
}
