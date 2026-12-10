using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Session;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>The cable car catalogue (cable car task 1.1, specs/cable-car-catalogue).</summary>
    public sealed class CableCarCatalogueTests
    {
        [Test]
        public void ExactlyThreeTypes_WithPinnedIdsAndCabins()
        {
            CollectionAssert.AreEqual(new[] { "lift.cablecar.80", "lift.cablecar.100", "lift.cablecar.150" }, CableCarCatalogue.All.Select(t => t.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "Cable car 80", "Cable car 100", "Cable car 150" }, CableCarCatalogue.All.Select(t => t.DisplayName).ToArray());
            CollectionAssert.AreEqual(new[] { 80, 100, 150 }, CableCarCatalogue.All.Select(t => t.CabinSize).ToArray());
            Assert.IsTrue(CableCarCatalogue.TryGet("lift.cablecar.100", out var hundred));
            Assert.AreEqual(100, hundred.CabinSize);
            Assert.IsFalse(CableCarCatalogue.TryGet("lift.gondola.10", out _));
        }

        [TestCase("lift.cablecar.80")]
        [TestCase("lift.cablecar.100")]
        [TestCase("lift.cablecar.150")]
        public void EverySharedValue(string id)
        {
            var t = CableCarCatalogue.Get(id);
            Assert.AreEqual(12.0f, t.MaxSpeed);
            Assert.AreEqual(2.0f, t.MinSpeed);
            Assert.AreEqual(0.5f, t.Acceleration);
            Assert.AreEqual(120f, t.DwellSeconds);
            Assert.AreEqual(1000f, t.MinLength);
            Assert.AreEqual(3500f, t.MaxLength);
            Assert.AreEqual(60f, t.MaxGradientDeg);
            Assert.AreEqual(0, t.MinTowers);
            Assert.AreEqual(3, t.MaxTowers);
            Assert.AreEqual(2500f, t.MaxSpan);
            Assert.AreEqual(15, t.MinTowerHeight);
            Assert.AreEqual(60, t.MaxTowerHeight);
            Assert.AreEqual(5, t.TowerHeightStep);
            Assert.AreEqual(85f, t.Comfort);
            Assert.AreEqual(0.1f, t.Exposure, 1e-6f);
            Assert.AreEqual(80f, t.WindLimitKmh);
            Assert.IsTrue(t.RidesUpOnly);
            Assert.IsFalse(t.RidesBothWays);
        }

        [Test]
        public void TowerHeights_Are15To60mIn5mSteps()
        {
            CollectionAssert.AreEqual(new[] { 15, 20, 25, 30, 35, 40, 45, 50, 55, 60 }, CableCarCatalogue.TowerHeights().ToArray());
        }

        [Test]
        public void CableCar_AgainstACoveredEight_IsMoreComfortableAndLessExposed()
        {
            var car = CableCarCatalogue.CableCar100;
            var eight = DetachableLiftCatalogue.Eight;
            Assert.AreEqual(85f, car.Comfort);
            Assert.AreEqual(80f, eight.ComfortCovered);
            Assert.AreEqual(0.1f, car.Exposure, 1e-6f);
            Assert.AreEqual(0.3f, eight.CoveredExposure, 1e-6f);
        }

        [Test]
        public void AllThree_CarryTheSameResearchNode()
        {
            var ids = CableCarCatalogue.All.Select(t => t.ResearchId).Distinct().ToArray();
            CollectionAssert.AreEqual(new[] { "research.lifts.cable-car" }, ids);
        }

        [Test]
        public void NewGame_HasAllThreeLocked_UntilTheCableCarIsInvented()
        {
            // cable-car-catalogue "Research node unlocks the type" (game-play-tbar-start-lift).
            var session = new GameSession(SyntheticTowTerrain.Slope(10f), new System.Collections.Generic.HashSet<int>());
            foreach (var type in CableCarCatalogue.All)
            {
                Assert.IsFalse(session.IsLiftUnlocked(type.Id), type.Id);
                Assert.IsFalse(new SessionLiftUnlocks(session).IsUnlocked(type.Id), type.Id);
                Assert.IsTrue(AllLiftsUnlocked.Instance.IsUnlocked(type.Id), type.Id);
                Assert.AreEqual(CableCarCatalogue.ResearchId, session.Research.LockingProject(type.Id).Id, type.Id);
            }

            Assert.IsTrue(session.DebugInvent(CableCarCatalogue.ResearchId));
            foreach (var type in CableCarCatalogue.All)
            {
                Assert.IsTrue(session.IsLiftUnlocked(type.Id), type.Id);
                Assert.IsTrue(new SessionLiftUnlocks(session).IsUnlocked(type.Id), type.Id);
            }
        }
    }
}
