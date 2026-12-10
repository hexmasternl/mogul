using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Research;
using Mogul.Simulation.Session;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Research
{
    /// <summary>
    /// Build commands refuse items whose research is not invented (game-play-research-panel task 2.1, spec research-locks),
    /// with the start lifts of game-play-tbar-start-lift: Button lift, T-bar and Double chairlift.
    /// </summary>
    public sealed class ResearchLockTests
    {
        private static GameSession Session()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            return new GameSession(terrain, terrain.RemovedTrees);
        }

        [Test]
        public void TBarInANewGame_IsBuiltWithoutResearch()
        {
            // research-locks "T-bar in a new game".
            var session = Session();
            Assert.IsTrue(session.IsUnlocked(TowLiftCatalogue.TBarId));
            Assert.IsNull(session.Research.LockingProject(TowLiftCatalogue.TBarId));
            var before = session.BalanceTaler;
            var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, Base, TopFor(400f, 15f)).Execute(session);
            Assert.IsTrue(result.Built, string.Join(", ", result.Plan.Issues));
            Assert.AreEqual(before - result.Quote.TotalTaler, session.BalanceTaler);
        }

        [Test]
        public void ButtonLiftInANewGame_NeedsNoResearch()
        {
            var session = Session();
            Assert.IsTrue(session.IsUnlocked(TowLiftCatalogue.ButtonId));
            Assert.IsTrue(new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, Base, TopFor(300f, 15f)).Execute(session).Built);
        }

        [Test]
        public void NewGameAvailability_ThreeStartLifts_EveryOtherLiftLocked()
        {
            // research-tree "New game availability" and "Gondola locked in a new game".
            var session = Session();
            foreach (var id in new[] { TowLiftCatalogue.ButtonId, TowLiftCatalogue.TBarId, ChairLiftCatalogue.DoubleId })
            {
                Assert.IsTrue(session.IsLiftUnlocked(id), id + " is a start lift");
            }

            foreach (var id in new[]
                     {
                         ChairLiftCatalogue.TripleId, ChairLiftCatalogue.QuadId, DetachableLiftCatalogue.All[0].Id,
                         DetachableLiftCatalogue.All[1].Id, DetachableLiftCatalogue.All[2].Id,
                         GondolaLiftCatalogue.Gondola8Id, GondolaLiftCatalogue.Gondola10Id,
                         CableCarCatalogue.CableCar80Id, CableCarCatalogue.CableCar100Id, CableCarCatalogue.CableCar150Id,
                     })
            {
                Assert.IsFalse(session.IsLiftUnlocked(id), id + " needs research");
                Assert.IsNotNull(session.Research.LockingProject(id), id + " names its research");
            }

            Assert.AreEqual(GondolaLiftCatalogue.ResearchId, session.Research.LockingProject(GondolaLiftCatalogue.Gondola8Id).Id);
            Assert.AreEqual(CableCarCatalogue.ResearchId, session.Research.LockingProject(CableCarCatalogue.CableCar80Id).Id);
        }

        [Test]
        public void GondolaUnlockedByInvention()
        {
            // research-tree "Gondola unlocked by invention", gondola-catalogue "Research node unlocks the type".
            var session = Session();
            Assert.IsTrue(session.DebugInvent(GondolaLiftCatalogue.ResearchId));
            Assert.IsTrue(session.IsLiftUnlocked(GondolaLiftCatalogue.Gondola8Id));
            Assert.IsTrue(session.IsLiftUnlocked(GondolaLiftCatalogue.Gondola10Id));
            Assert.IsFalse(session.IsLiftUnlocked(CableCarCatalogue.CableCar80Id), "the cable car has its own node");
        }

        [Test]
        public void CableCarUnlockedByInvention()
        {
            // cable-car-catalogue "Research node unlocks the type".
            var session = Session();
            Assert.IsTrue(session.DebugInvent(CableCarCatalogue.ResearchId));
            foreach (var id in new[] { CableCarCatalogue.CableCar80Id, CableCarCatalogue.CableCar100Id, CableCarCatalogue.CableCar150Id })
            {
                Assert.IsTrue(session.IsLiftUnlocked(id), id);
            }
        }

        [Test]
        public void TripleAfterInvention_IsUnlocked_AndQuadBecomesAvailable()
        {
            var session = Session();
            Assert.IsFalse(session.IsUnlocked(ChairLiftCatalogue.TripleId));
            Assert.IsTrue(session.DebugInvent(ResearchCatalogue.TripleChairLiftId));
            Assert.IsTrue(session.IsUnlocked(ChairLiftCatalogue.TripleId));
            Assert.IsTrue(session.Research.IsAvailable("research.lifts.quad-chair"));
        }
    }
}
