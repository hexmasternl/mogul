using System.Linq;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>The detachable catalogue (detachable task 2.1).</summary>
    public sealed class DetachableLiftCatalogueTests
    {
        [Test]
        public void ExactlyThreeTypes_WithPinnedIds()
        {
            CollectionAssert.AreEqual(new[] { "lift.detachable.quad", "lift.detachable.six", "lift.detachable.eight" },
                DetachableLiftCatalogue.All.Select(t => t.Id).ToArray());
            Assert.AreEqual(DetachableLiftCatalogue.QuadId, DetachableLiftCatalogue.Quad.Id);
            Assert.AreEqual(DetachableLiftCatalogue.SixId, DetachableLiftCatalogue.Six.Id);
            Assert.AreEqual(DetachableLiftCatalogue.EightId, DetachableLiftCatalogue.Eight.Id);
            Assert.IsTrue(DetachableLiftCatalogue.TryGet("lift.detachable.six", out var six));
            Assert.AreEqual(6, six.Seats);
            Assert.IsFalse(DetachableLiftCatalogue.TryGet("lift.chair.quad", out _));
        }

        [TestCase("lift.detachable.quad", 4, 30f, 5.6f)]
        [TestCase("lift.detachable.six", 6, 36f, 6.2f)]
        [TestCase("lift.detachable.eight", 8, 40f, 6.8f)]
        public void EveryTableValue(string id, int seats, float spacing, float gauge)
        {
            var t = DetachableLiftCatalogue.Get(id);
            Assert.AreEqual(seats, t.Seats);
            Assert.AreEqual(5.0f, t.MaxSpeed);
            Assert.AreEqual(1.0f, t.MinSpeed);
            Assert.AreEqual(0.2f, t.StationSpeedFactor);
            Assert.AreEqual(spacing, t.NominalSpacing);
            Assert.AreEqual(gauge, t.Gauge);
            Assert.AreEqual(800f, t.MinLength);
            Assert.AreEqual(3000f, t.MaxLength);
            Assert.AreEqual(45f, t.MaxGradientDeg);
            Assert.AreEqual(300f, t.MaxSpan);
            Assert.AreEqual(60f, t.ComfortOpen);
            Assert.AreEqual(80f, t.ComfortCovered);
            Assert.AreEqual(0.3f, t.CoveredExposure);
            Assert.Greater(t.ComfortCovered, t.ComfortOpen, "covers raise comfort");
        }

        [Test]
        public void EveryDetachable_IsFasterThanEveryFixedGripAndTowLift_AndSlowerThanAGondola()
        {
            var slower = ChairLiftCatalogue.All.Select(t => t.MaxSpeed).Concat(TowLiftCatalogue.All.Select(t => t.MaxSpeed)).Max();
            foreach (var t in DetachableLiftCatalogue.All)
            {
                Assert.Greater(t.MaxSpeed, slower, t.Id);
                Assert.Less(t.MaxSpeed, 6f, t.Id);
            }
        }
    }
}
