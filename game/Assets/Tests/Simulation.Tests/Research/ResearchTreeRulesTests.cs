using Mogul.Simulation.Research;
using NUnit.Framework;

namespace Mogul.Tests.Research
{
    /// <summary>
    /// Node states and the switching-on rules on the shipped tree (game-research-tree task 2.1;
    /// game-play-research-parallel-projects task 1.1, research-tree "Node states", "Planned nodes", "Prerequisites gate switching on").
    /// </summary>
    public sealed class ResearchTreeRulesTests
    {
        private const string Triple = "research.lifts.triple-chair";
        private const string Quad = "research.lifts.quad-chair";
        private const string DetQuad = "research.lifts.detachable-quad";
        private const string Gondola = "research.lifts.gondola";
        private const string Snowmaking = "research.snow.snowmaking";
        private const string GroomingBasics = "research.snow.grooming-basics";

        [Test]
        public void NewGame_States()
        {
            var r = new ResearchSystem();
            Assert.AreEqual(ResearchNodeState.Off, r.StateOf(Triple));
            Assert.AreEqual(ResearchNodeState.Locked, r.StateOf(Quad), "Locked without its prerequisite");
            Assert.AreEqual(ResearchNodeState.Locked, r.StateOf(DetQuad));
            Assert.AreEqual(ResearchNodeState.Locked, r.StateOf(Gondola), "a real node behind the Detachable Six");
            Assert.AreEqual(ResearchNodeState.ComingSoon, r.StateOf(Snowmaking));
            Assert.AreEqual(ResearchNodeState.Off, r.StateOf("research.hospitality.hotels"));
        }

        [Test]
        public void SwitchedOn_IsOn_AndInventedAfterwards()
        {
            var r = new ResearchSystem();
            Assert.IsTrue(r.SetOn(Triple, true));
            Assert.AreEqual(ResearchNodeState.On, r.StateOf(Triple));
            r.Invent(Triple);
            Assert.AreEqual(ResearchNodeState.Invented, r.StateOf(Triple));
            Assert.IsFalse(r.IsOn(Triple));
            Assert.AreEqual(ResearchNodeState.Off, r.StateOf(Quad), "a newly available node starts switched off");
        }

        [Test]
        public void AvailableAfterItsPrerequisite()
        {
            var r = new ResearchSystem();
            r.Invent(Triple);
            Assert.AreEqual(ResearchNodeState.Off, r.StateOf(Quad));
            Assert.IsTrue(r.IsAvailable(Quad));
        }

        [Test]
        public void LuxuryHotels_NeedBothNodes()
        {
            var r = new ResearchSystem();
            r.Invent("research.hospitality.hotels");
            Assert.AreEqual(ResearchNodeState.Locked, r.StateOf("research.hospitality.luxury-hotels"));
            r.Invent("research.hospitality.luxury-apartments");
            Assert.AreEqual(ResearchNodeState.Off, r.StateOf("research.hospitality.luxury-hotels"));
        }

        [Test]
        public void SwitchingOnANodeWithAMissingPrerequisite_IsRefused()
        {
            var r = new ResearchSystem();
            Assert.IsFalse(r.SetOn(Quad, true));
            Assert.AreEqual(0, r.SwitchedOn.Count);
            r.SetOn(Triple, true);
            Assert.IsFalse(r.SetOn(Quad, true), "a switched-on prerequisite is not enough");
            CollectionAssert.AreEqual(new[] { Triple }, r.SwitchedOn);
        }

        [Test]
        public void SwitchOn_AfterThePrerequisite()
        {
            var r = new ResearchSystem();
            r.Invent(Triple);
            Assert.IsTrue(r.SetOn(Quad, true));
            Assert.AreEqual(ResearchNodeState.On, r.StateOf(Quad));
        }

        [Test]
        public void PlannedNodes_CannotBeSwitchedOnOrInvented()
        {
            var r = new ResearchSystem();
            Assert.IsFalse(r.SetOn(Snowmaking, true));
            Assert.IsFalse(r.Invent(Snowmaking));
            Assert.AreEqual(ResearchNodeState.ComingSoon, r.StateOf(Snowmaking));
            Assert.IsFalse(r.IsAvailable("research.snow.terrain-park"), "a planned prerequisite never counts as invented");
            Assert.IsFalse(r.SetOn("research.snow.terrain-park", true));
        }

        [Test]
        public void GondolaAndCableCar_FollowTheDetachableSix()
        {
            var r = new ResearchSystem();
            foreach (var id in new[] { Triple, Quad, DetQuad, "research.lifts.detachable-six" })
            {
                Assert.IsTrue(r.Invent(id), id);
            }

            Assert.AreEqual(ResearchNodeState.Off, r.StateOf(Gondola));
            Assert.AreEqual(ResearchNodeState.Locked, r.StateOf("research.lifts.cable-car"));
            Assert.IsTrue(r.Invent(Gondola));
            Assert.AreEqual(ResearchNodeState.Off, r.StateOf("research.lifts.cable-car"));
        }
    }
}
