using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>Cover to clear and the light smoothing (game-play-slope-creator task 3.1).</summary>
    public sealed class SlopeSmoothingTests
    {
        private static readonly float2 Top = new float2(600f, 1000f);
        private static readonly float2 Bottom = new float2(600f, 400f);
        private static readonly float2 HumpAt = new float2(600f, 700f);

        /// <summary>A 15° hill with a 1.5 m hump (Gaussian, σ 2 m) in the slope's path.</summary>
        internal static HeightField HumpyHill() =>
            TerrainFlattenTests.Field((x, z) => 1400f + (z - 200f) * math.tan(math.radians(15f))
                                                + 1.5f * math.exp(-math.distancesq(new float2(x, z), HumpAt) / (2f * 2f * 2f)), 601);

        private static SlopeOutline Outline(HeightField field) =>
            SlopePlanner.Plan(field, new SlopeRequest(Top, 60f, Bottom, 60f), null, null).Outline;

        [Test]
        public void SmoothMeadowIsUnchanged()
        {
            var field = FlattenCheckTests.Slope(15f);
            var smoothing = SlopeSmoothing.Plan(field, Outline(field));
            Assert.That(smoothing.IsEmpty, Is.True);
            Assert.That(smoothing.MaxChange, Is.LessThan(SlopeSmoothing.MovedThreshold));
            Assert.That(smoothing.ReshapedArea, Is.EqualTo(0f));
        }

        [Test]
        public void HumpIsLoweredWithinTheLimits()
        {
            var field = HumpyHill();
            var smoothing = SlopeSmoothing.Plan(field, Outline(field));
            var hx = (int)(HumpAt.x / field.Spacing);
            var hz = (int)(HumpAt.y / field.Spacing);
            Assert.That(smoothing.DeltaAt(hx, hz), Is.LessThan(-0.5f), "The hump's top comes down.");
            Assert.That(smoothing.MaxChange, Is.LessThanOrEqualTo(SlopeSmoothing.MaxChange));
            Assert.That(smoothing.ReshapedArea, Is.GreaterThan(0f));
            Assert.That(smoothing.EarthMoved, Is.GreaterThan(0f));
        }

        [Test]
        public void NoPointMovesMoreThanTwoMetres()
        {
            // A 6 m spike: the blur would move it further, the cap holds it at 2 m.
            var field = TerrainFlattenTests.Field((x, z) => 1400f + (z - 200f) * 0.27f
                                                            + 6f * math.exp(-math.distancesq(new float2(x, z), HumpAt) / 8f), 601);
            var smoothing = SlopeSmoothing.Plan(field, Outline(field));
            Assert.That(smoothing.MaxChange, Is.LessThanOrEqualTo(SlopeSmoothing.MaxChange + 1e-4f));
            Assert.That(smoothing.MaxChange, Is.GreaterThan(1.9f));
        }

        [Test]
        public void EdgesBlendWithoutAStep()
        {
            // Bumps all over the hill: the change fades out beyond the outline, so neighbouring samples never jump.
            var field = TerrainFlattenTests.Field((x, z) => 1400f + (z - 200f) * 0.27f + 1.2f * math.sin(x * 0.7f) * math.sin(z * 0.7f), 601);
            var outline = Outline(field);
            var smoothing = SlopeSmoothing.Plan(field, outline);
            Assert.That(smoothing.IsEmpty, Is.False);
            var r = smoothing.Region;
            var before = 0f;
            var after = 0f;
            for (var z = r.YMin; z < r.YMax; z++)
            {
                for (var x = r.XMin; x < r.XMax - 1; x++)
                {
                    before = math.max(before, math.abs(field[x + 1, z] - field[x, z]));
                    after = math.max(after, math.abs(field[x + 1, z] + smoothing.DeltaAt(x + 1, z) - field[x, z] - smoothing.DeltaAt(x, z)));
                }
            }

            Assert.That(after, Is.LessThanOrEqualTo(before + 0.05f), "Smoothing never makes a step steeper than the ground had.");
            // Beyond the band nothing changes.
            var outside = new float2(600f + outline.HalfWidth + SlopeSmoothing.BlendBand + 2f, 700f);
            Assert.That(smoothing.DeltaAt((int)(outside.x / field.Spacing), (int)(outside.y / field.Spacing)), Is.EqualTo(0f));
        }

        [Test]
        public void ColourIsTheSameAfterSmoothing()
        {
            var session = GameSession.FromMap(HumpyHill(), new MapCover());
            var plan = session.PlanSlope(new SlopeRequest(Top, 60f, Bottom, 60f));
            var smoothing = session.PlanSlopeSmoothing(plan);
            smoothing.ApplyTo(session.Field);
            var after = SlopeProfile.Measure(plan.ControlPoints, session.Field);
            Assert.That(after.Colour, Is.EqualTo(plan.Profile.Colour));
        }

        [Test]
        public void CoverInsideTheOutlineIsFound()
        {
            var cover = new MapCover();
            cover.Trees.Add(new TreePlacement { Position = new float2(605f, 700f), Scale = 1f });
            cover.Trees.Add(new TreePlacement { Position = new float2(590f, 500f), Scale = 1f });
            cover.Trees.Add(new TreePlacement { Position = new float2(640f, 700f), Scale = 1f });
            cover.Rocks.Add(new RockPlacement { Position = new float2(600f, 650f), Scale = 1f });
            cover.Rocks.Add(new RockPlacement { Position = new float2(700f, 650f), Scale = 1f });
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), cover);
            var (trees, rocks) = session.CoverToClear(session.PlanSlope(new SlopeRequest(Top, 60f, Bottom, 60f)).Outline);
            Assert.That(trees, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(rocks, Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void GroundUnderALiftStationInAZoneKeepsItsHeight()
        {
            // A 1.5 m hump inside the end zone, beside the strip, with a tow station standing on it.
            var humpAt = new float2(620f, 400f);
            var field = TerrainFlattenTests.Field((x, z) => 1400f + (z - 200f) * math.tan(math.radians(15f))
                                                            + 1.5f * math.exp(-math.distancesq(new float2(x, z), humpAt) / 8f), 601);
            var strip = Outline(field);
            var zones = new[] { (Top, 30f), (Bottom, 30f) };
            var station = new Mogul.Simulation.Lifts.OrientedRect(humpAt, new float2(0f, 1f), 4f, 3f);

            var free = SlopeSmoothing.Plan(field, new SlopeArea(strip, zones));
            var masked = SlopeSmoothing.Plan(field, new SlopeArea(strip, zones, new[] { station }));

            var hx = (int)math.round(humpAt.x / field.Spacing);
            var hz = (int)math.round(humpAt.y / field.Spacing);
            Assert.That(free.DeltaAt(hx, hz), Is.LessThan(-0.4f), "Without the station the hump in the zone is lowered.");
            for (var z = hz - 1; z <= hz + 1; z++)
            {
                for (var x = hx - 1; x <= hx + 1; x++)
                {
                    Assert.That(masked.DeltaAt(x, z), Is.EqualTo(0f), "The ground under the station keeps its height.");
                }
            }
        }
    }
}
