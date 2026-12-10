using System.Linq;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>Tower heights, heads and Fill in towers for chairlifts (game-play-chairlift-build-and-lift-picker 3.3).</summary>
    public sealed class ChairTowerDesignTests
    {
        private static readonly float2 Base = new float2(1000f, 200f);

        private static float2 At(float along) => Base + new float2(0f, along);

        [Test]
        public void TowersStayInTheTypesRange_AndRiseOverABump()
        {
            foreach (var spec in new[] { ChairLineSpec.From(ChairLiftCatalogue.Double), ChairLineSpec.From(DetachableLiftCatalogue.Quad) })
            {
                var flat = ChairLineChecker.Check(spec, Base, At(1000f), new[] { 40f, 250f, 500f, 750f, 960f }, ChairLineCheckTests.Flat());
                var bump = new SyntheticTowTerrain((x, z) => 1500f + 6f * math.max(0f, 1f - math.abs(z - 700f) / 60f), 6000f, 4f);
                var raised = ChairLineChecker.Check(spec, Base, At(1000f), new[] { 40f, 250f, 500f, 750f, 960f }, bump);
                Assert.IsTrue(raised.IsValid, spec + ": " + string.Join(", ", raised.Issues));
                foreach (var t in raised.Towers)
                {
                    Assert.That(t.Height, Is.InRange(spec.MinTowerHeight, spec.MaxTowerHeight));
                }

                Assert.IsTrue(flat.IsValid, spec + ": " + string.Join(", ", flat.Issues));
                Assert.Greater(raised.Towers[2].Height + raised.Towers[3].Height, 2 * spec.MinTowerHeight, spec + ": the towers either side of the bump are raised");
            }
        }

        [Test]
        public void ATowerInAHollow_GetsACompressionHead()
        {
            var spec = ChairLineSpec.From(ChairLiftCatalogue.Double);
            // A valley: down to the middle, up again; the cable bends upward over the middle tower.
            var valley = new SyntheticTowTerrain((x, z) => 1500f + math.abs(z - 700f) * 0.3f, 6000f, 4f);
            var plan = ChairLineChecker.Check(spec, Base, At(1000f), new[] { 250f, 500f, 750f }, valley);
            Assert.AreEqual(ChairTowerHead.Compression, plan.Towers[1].Head, string.Join(", ", plan.Towers.Select(t => t.Head)));
        }

        [Test]
        public void FillInTowers_SplitsA400mLastSpan()
        {
            // chair-lift-build-tool "Fill in towers": a 400 m last span of a Double chairlift.
            var spec = ChairLineSpec.From(ChairLiftCatalogue.Double);
            var terrain = ChairLineCheckTests.Slope(12f);
            var before = ChairLineChecker.Check(spec, Base, At(900f), new[] { 250f, 500f }, terrain);
            Assert.IsTrue(before.Issues.Any(i => i.Kind == GondolaIssueKind.SpanTooLong));
            var towers = ChairLineChecker.FillInTowers(spec, Base, At(900f), new[] { 250f, 500f }, terrain);
            Assert.IsNotNull(towers);
            Assert.Greater(towers.Count, 2);
            CollectionAssert.IsSubsetOf(new[] { 250f, 500f }, towers, "the placed towers are kept");
            var after = ChairLineChecker.Check(spec, Base, At(900f), towers, terrain);
            Assert.IsTrue(after.IsValid, string.Join(", ", after.Issues));
        }

        [Test]
        public void FillInTowers_FixesAnEmptyDetachableLine()
        {
            var spec = ChairLineSpec.From(DetachableLiftCatalogue.Six);
            var terrain = ChairLineCheckTests.Slope(10f);
            var towers = ChairLineChecker.FillInTowers(spec, Base, At(1500f), new float[0], terrain);
            Assert.IsNotNull(towers);
            Assert.IsTrue(ChairLineChecker.Check(spec, Base, At(1500f), towers, terrain).IsValid);
            Assert.IsTrue(towers.All(t => !ChairLineChecker.InStation(spec, 1500f, t)));
        }

        [Test]
        public void ACheckedLine_BuildsARealCablePath()
        {
            var field = GondolaTestLines.Slope(12f);
            var terrain = new SyntheticTowTerrain((x, z) => 1000f + z * math.tan(math.radians(12f)), 6000f, 4f);
            var chair = ChairLineChecker.Check(ChairLineSpec.From(ChairLiftCatalogue.Double), Base, At(900f), new[] { 40f, 250f, 450f, 700f, 860f }, terrain);
            Assert.DoesNotThrow(() => ChairCablePath.Build((ChairLiftLine)chair.Line(), field));
            var detachable = ChairLineChecker.Check(ChairLineSpec.From(DetachableLiftCatalogue.Quad), Base, At(1200f), new[] { 40f, 250f, 500f, 750f, 1000f, 1160f }, terrain);
            Assert.DoesNotThrow(() => DetachableCablePath.Build((DetachableLiftLine)detachable.Line(), field));
        }
    }
}
