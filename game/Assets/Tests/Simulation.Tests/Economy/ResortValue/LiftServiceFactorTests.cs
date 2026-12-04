using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>Lift service (resort-value.md §3; game-resort-value task 3.2).</summary>
    public sealed class LiftServiceFactorTests
    {
        private static readonly VisitorSegment Anyone = Factors.Segment(SkillProfile.Intermediate);

        [Test]
        public void NoLifts_ScoresZero_ButIsAvailable()
        {
            var provider = new LiftServiceProvider(new LiftRegistrySupply(new LiftRegistry()));
            Assert.IsTrue(provider.IsAvailable);
            Assert.AreEqual(0f, Factors.Score(provider, 270f, Anyone));
        }

        [Test]
        public void ABuiltButtonLift_ScoresAsTheStarterExample()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            var session = new GameSession(terrain, terrain.RemovedTrees);
            var plan = session.PlanTowLine(TowLiftCatalogue.Button, Base, TopFor(300f, 15f));
            Assert.IsTrue(plan.IsValid);
            var lift = session.Lifts.Add(plan);
            var provider = new LiftServiceProvider(new LiftRegistrySupply(session.Lifts));
            var score = Factors.Score(provider, 270f, Anyone);
            Assert.AreEqual(lift.Capacity / 648f, provider.CapacityRatio, 1e-4f);
            Assert.That(score, Is.InRange(70f, 73f)); // the built line's spacing gives a little under the nominal 643 pph
            lift.Stop();
            Assert.AreEqual(0f, Factors.Score(provider, 270f, Anyone), "a stopped lift carries nobody");
            // The doc's example uses the nominal Button lift capacity: 1 × 3600 × 2.5 / 14.
            Assert.AreEqual(72.87f, Factors.Score(new LiftServiceProvider(new FixedLifts(3600f * 2.5f / 14f, 0.6f)), 270f, Anyone), 0.01f);
        }

        [Test]
        public void MoreCapacity_RaisesTheScore()
        {
            var lifts = new FixedLifts(600f, 0.6f);
            var provider = new LiftServiceProvider(lifts);
            var before = Factors.Score(provider, 400f, Anyone);
            lifts.Pph = 1200f;
            Assert.Greater(Factors.Score(provider, 400f, Anyone), before);
        }

        [Test]
        public void DetachableLifts_BeatDragLifts_AtEqualCapacity()
        {
            var drag = Factors.Score(new LiftServiceProvider(new FixedLifts(800f, 0.6f)), 400f, Anyone);
            var detachable = Factors.Score(new LiftServiceProvider(new FixedLifts(800f, 1f)), 400f, Anyone);
            Assert.Greater(detachable, drag);
        }

        [Test]
        public void HugeCapacity_StaysAtMostHundred()
        {
            Assert.AreEqual(100f, Factors.Score(new LiftServiceProvider(new FixedLifts(1e7f, 1f)), 10f, Anyone), 1e-4f);
        }
    }
}
