using System.Linq;
using Mogul.Simulation.Slopes;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>The centre line, zones and outline (game-play-slope-creator task 1.1).</summary>
    public sealed class SlopeCentreLineTests
    {
        [Test]
        public void StraightLineHasTheChordLength()
        {
            var a = new float2(100f, 400f);
            var b = new float2(400f, 0f);
            Assert.That(SlopeCentreLine.Length(new[] { a, b }), Is.EqualTo(500f).Within(0.05f));
            var points = SlopeCentreLine.Sample(new[] { a, b }, 1f);
            Assert.That(points.First(), Is.EqualTo(a));
            Assert.That(points.Last(), Is.EqualTo(b));
            Assert.That(points.Length, Is.EqualTo(501));
        }

        [Test]
        public void CurvePassesThroughEveryControlPoint()
        {
            var controls = new[] { new float2(0f, 0f), new float2(80f, 150f), new float2(-40f, 300f), new float2(30f, 520f) };
            var points = SlopeCentreLine.Sample(controls, 1f);
            foreach (var c in controls)
            {
                var nearest = points.Min(p => math.distance(p, c));
                Assert.That(nearest, Is.LessThan(0.6f), $"The line misses control point {c}.");
            }

            Assert.That(SlopeCentreLine.Length(controls), Is.GreaterThan(math.distance(controls[0], controls[3])));
        }

        [Test]
        public void SamplesAreEvenlySpacedAlongTheCurve()
        {
            var controls = new[] { new float2(0f, 0f), new float2(60f, 100f), new float2(0f, 200f) };
            var points = SlopeCentreLine.Sample(controls, 1f);
            for (var i = 1; i < points.Length; i++)
            {
                Assert.That(math.distance(points[i - 1], points[i]), Is.EqualTo(1f).Within(0.05f));
            }
        }

        [Test]
        public void DrapedLineFollowsTheGround()
        {
            var field = FlattenCheckTests.Slope(10f);
            var points = SlopeCentreLine.Sample(new[] { new float2(300f, 900f), new float2(300f, 300f) }, 1f);
            var heights = SlopeCentreLine.Drape(points, field);
            for (var i = 0; i < points.Length; i += 50)
            {
                Assert.That(heights[i], Is.EqualTo(field.AltitudeAt(points[i].x, points[i].y)).Within(1e-3f));
            }
        }

        [Test]
        public void ZoneSizesStepAndClamp()
        {
            Assert.That(SlopeLimits.StepZone(SlopeLimits.ZoneDefault, 1), Is.EqualTo(70f));
            Assert.That(SlopeLimits.StepZone(60f, -3), Is.EqualTo(40f));
            Assert.That(SlopeLimits.StepZone(160f, 1), Is.EqualTo(160f));
            Assert.That(SlopeLimits.StepWidth(SlopeLimits.WidthDefault, 2), Is.EqualTo(40f));
            Assert.That(SlopeLimits.StepWidth(15f, -1), Is.EqualTo(15f));
            Assert.That(SlopeLimits.StepWidth(80f, 1), Is.EqualTo(80f));
        }

        [Test]
        public void ZoneContainsPointsWithinItsRadius()
        {
            var zone = new SlopeZone(1, new float2(100f, 100f), 60f);
            Assert.That(zone.Contains(new float2(129f, 100f)), Is.True);
            Assert.That(zone.Contains(new float2(131f, 100f)), Is.False);
        }

        [Test]
        public void OutlineCoversHalfTheWidthEachSide()
        {
            var points = SlopeCentreLine.Sample(new[] { new float2(0f, 0f), new float2(0f, 200f) }, 1f);
            var outline = new SlopeOutline(points, 15f);
            Assert.That(outline.Contains(new float2(14f, 100f)), Is.True);
            Assert.That(outline.Contains(new float2(-14f, 50f)), Is.True);
            Assert.That(outline.Contains(new float2(16f, 100f)), Is.False);
            Assert.That(outline.Contains(new float2(500f, 100f)), Is.False);
            Assert.That(outline.Nearest(new float2(10f, 120f)).Along, Is.EqualTo(120f).Within(0.01f));
        }
    }
}
