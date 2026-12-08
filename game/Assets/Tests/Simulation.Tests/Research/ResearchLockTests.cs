using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Research;
using Mogul.Simulation.Session;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Research
{
    /// <summary>Build commands refuse items whose research is not invented (game-play-research-panel task 2.1, spec research-locks).</summary>
    public sealed class ResearchLockTests
    {
        private static GameSession Session()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            return new GameSession(terrain, terrain.RemovedTrees);
        }

        [Test]
        public void TBarInANewGame_BuildsAndChargesNothing()
        {
            var session = Session();
            var before = session.BalanceTaler;
            var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, Base, TopFor(400f, 15f)).Execute(session);
            Assert.IsFalse(result.Built);
            Assert.AreEqual(AffordabilityKind.Locked, result.Affordability.Kind);
            Assert.AreEqual(0, session.Lifts.TowLifts.Count);
            Assert.AreEqual(before, session.BalanceTaler, "nothing is charged");
        }

        [Test]
        public void ButtonLiftInANewGame_NeedsNoResearch()
        {
            var session = Session();
            Assert.IsTrue(session.IsUnlocked(TowLiftCatalogue.ButtonId));
            Assert.IsTrue(new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base, TopFor(300f, 15f)).Execute(session).Built);
        }

        [Test]
        public void TBarAfterInvention_IsBuilt()
        {
            var session = Session();
            Assert.IsTrue(session.DebugInvent(ResearchCatalogue.TBarLiftId));
            var before = session.BalanceTaler;
            var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, Base, TopFor(400f, 15f)).Execute(session);
            Assert.IsTrue(result.Built, string.Join(", ", result.Plan.Issues));
            Assert.AreEqual(before - result.Quote.TotalTaler, session.BalanceTaler);
        }
    }
}
