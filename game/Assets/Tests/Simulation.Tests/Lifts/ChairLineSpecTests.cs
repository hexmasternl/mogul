using System.Linq;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The chairlift line spec built from either catalogue (game-play-chairlift-build-and-lift-picker 3.1).</summary>
    public sealed class ChairLineSpecTests
    {
        [Test]
        public void FixedGrip_UsesTheChairCatalogueLimits()
        {
            var spec = ChairLineSpec.From(ChairLiftCatalogue.Triple);
            Assert.IsFalse(spec.IsDetachable);
            Assert.AreEqual(ChairLiftCatalogue.TripleId, spec.TypeId);
            Assert.AreEqual(300f, spec.MinLength);
            Assert.AreEqual(2000f, spec.MaxLength);
            Assert.AreEqual(250f, spec.MaxSpan);
            Assert.AreEqual(45f, spec.MaxGradientDeg);
            Assert.AreEqual(3, spec.Seats);
            Assert.AreEqual(ChairLiftCatalogue.Triple.Gauge, spec.Gauge);
            Assert.AreEqual(ChairTower.MaxHeight, spec.MaxTowerHeight);
            Assert.IsInstanceOf<ChairLiftLine>(spec.Line(new float2(0, 0), new float2(0, 500), new ChairTower[0]));
        }

        [Test]
        public void Detachable_UsesTheDetachableCatalogueLimits()
        {
            var spec = ChairLineSpec.From(DetachableLiftCatalogue.Six);
            Assert.IsTrue(spec.IsDetachable);
            Assert.AreEqual(800f, spec.MinLength);
            Assert.AreEqual(3000f, spec.MaxLength);
            Assert.AreEqual(300f, spec.MaxSpan);
            Assert.AreEqual(6, spec.Seats);
            Assert.AreEqual(DetachableLiftCatalogue.MaxTowerHeight, spec.MaxTowerHeight);
            Assert.Greater(spec.TerminalLength, 0f);
            Assert.IsInstanceOf<DetachableLiftLine>(spec.Line(new float2(0, 0), new float2(0, 900), new ChairTower[0]));
        }

        [Test]
        public void Of_FindsTheSixTypes_AndNothingElse()
        {
            Assert.AreEqual(6, ChairLineSpec.All().Count());
            Assert.AreEqual(DetachableLiftCatalogue.EightId, ChairLineSpec.Of(DetachableLiftCatalogue.EightId).TypeId);
            Assert.IsNull(ChairLineSpec.Of("lift.tow.tbar"));
        }
    }
}
