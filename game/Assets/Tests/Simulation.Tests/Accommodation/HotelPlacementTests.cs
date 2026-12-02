using System;
using System.Diagnostics;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The hotel-placement spec on synthetic height fields and regions (design §5).</summary>
    public sealed class HotelPlacementTests
    {
        private const int Size = 301; // 600 m at 2 m
        private const float Spacing = 2f;
        private const float Floor = 1200f;
        private static readonly float2 At = new float2(300f, 300f);

        private sealed class Regions : IMapRegions
        {
            private readonly Func<float, float, MapRegion> _classify;

            public Regions(Func<float, float, MapRegion> classify) => _classify = classify;

            public MapRegion Classify(float x, float z) => _classify(x, z);
        }

        private static readonly IMapRegions AllValley = new Regions((x, z) => MapRegion.Valley);

        private static HeightField Field(Func<float, float, float> altitude) => ApartmentPlacementTests.Field(altitude, Size, Spacing);

        private static HotelLayout Layout(HotelSize size, HotelShape shape, int left, int right) =>
            new HotelLayout(HotelCatalogue.Get(size, HotelVariant.Regular), shape, left, right);

        private static HotelPlacementResult Check(HeightField field, in HotelLayout layout, IMapRegions regions = null, float2? at = null, float yaw = 0f) =>
            HotelPlacement.Evaluate(field, regions ?? AllValley, layout, at ?? At, yaw);

        [Test]
        public void FlatValley_IsValid()
        {
            var r = Check(Field((x, z) => Floor), Layout(HotelSize.Medium, HotelShape.Straight, 3, 3));
            Assert.AreEqual(HotelPlacementIssue.None, r.Issue);
            Assert.IsTrue(r.IsValid);
            Assert.AreEqual(Floor, r.FloorAltitude, 1e-3f);
        }

        [Test]
        public void TwoDegreesWith08mRelief_IsValid()
        {
            // 0.4 m amplitude over an 80 m wavelength: at most 1.8° steep, 0.8 m from crest to trough.
            var field = Field((x, z) => Floor + 0.4f * math.sin(2f * math.PI * x / 80f));
            foreach (var shape in new[] { HotelShape.Straight, HotelShape.Angled })
            {
                var r = Check(field, Layout(HotelSize.Medium, shape, 2, 2));
                Assert.AreEqual(HotelPlacementIssue.None, r.Issue, shape.ToString());
                Assert.Greater(r.FloorAltitude - r.MinGroundAltitude, 0.6f, "most of the 0.8 m relief is under the footprint");
            }
        }

        [Test]
        public void EndCapOnTheApron_IsOutsideTheValley()
        {
            // Valley west of x = 325; the right end cap of a Small with 2 right sections reaches 300 + 6 + 16 + 8 = 330.
            var regions = new Regions((x, z) => x < 325f ? MapRegion.Valley : MapRegion.Apron);
            var layout = Layout(HotelSize.Small, HotelShape.Straight, 0, 2);
            var r = Check(Field((x, z) => Floor), layout, regions);
            Assert.AreEqual(HotelPlacementIssue.OutsideValley, r.Issue);
            Assert.AreEqual(HotelPlacementIssue.None, Check(Field((x, z) => Floor), layout.WithSections(HotelSide.Right, -2, out _), regions).Issue);
        }

        [Test]
        public void WingOffTheMap_IsOutsideTheMap()
        {
            var r = Check(Field((x, z) => Floor), Layout(HotelSize.Large, HotelShape.Straight, 8, 0), at: new float2(60f, 300f));
            Assert.AreEqual(HotelPlacementIssue.OutsideMap, r.Issue);
            Assert.IsFalse(r.IsValid);
            Assert.Greater(r.Outline.Length, 0, "the outline is still returned for the preview");
        }

        [Test]
        public void OutsideMap_WinsOverOutsideValley()
        {
            var r = Check(Field((x, z) => Floor), Layout(HotelSize.Large, HotelShape.Straight, 8, 0),
                new Regions((x, z) => MapRegion.Mountain), new float2(60f, 300f));
            Assert.AreEqual(HotelPlacementIssue.OutsideMap, r.Issue);
        }

        [Test]
        public void EightDegreeBankUnderOneWing_IsTooSteep()
        {
            // An 8° bank east of x = 330 under the right wing of a Medium with 3 sections (right end at 338).
            var tan8 = math.tan(math.radians(8f));
            var field = Field((x, z) => Floor + math.max(0f, x - 330f) * tan8);
            var r = Check(field, Layout(HotelSize.Medium, HotelShape.Straight, 3, 3));
            Assert.AreEqual(HotelPlacementIssue.TooSteep, r.Issue);
        }

        [Test]
        public void TooSteep_WinsOverTooUneven_AndValleyWinsOverBoth()
        {
            var tan8 = math.tan(math.radians(8f));
            var field = Field((x, z) => Floor + (x - 200f) * tan8);
            var layout = Layout(HotelSize.Large, HotelShape.Straight, 8, 8);
            Assert.AreEqual(HotelPlacementIssue.TooSteep, Check(field, layout).Issue);
            Assert.AreEqual(HotelPlacementIssue.OutsideValley, Check(field, layout, new Regions((x, z) => x < 360f ? MapRegion.Valley : MapRegion.Apron)).Issue);
        }

        [Test]
        public void WideLargeOnEvenThreeDegreesDropping25m_IsTooUneven()
        {
            // A 3° ramp 47.7 m long (2.5 m of drop), level on either side, under a Large with 8 + 8 sections (156 m).
            var tan3 = math.tan(math.radians(3f));
            var run = 2.5f / tan3;
            var field = Field((x, z) => Floor + math.clamp(x - 280f, 0f, run) * tan3);
            var r = Check(field, Layout(HotelSize.Large, HotelShape.Straight, 8, 8));
            Assert.AreEqual(HotelPlacementIssue.TooUneven, r.Issue);
            Assert.AreEqual(2.5f, r.FloorAltitude - r.MinGroundAltitude, 0.01f);
        }

        [Test]
        public void SteepPatchOnlyTheAngledWingReaches_AngledTooSteep_StraightValid()
        {
            // 8° rising toward +Z beyond 6 m in front of the entrance line: a Straight hotel ends at the front line,
            // the bent wings of an Angled Large with 8 + 8 sections reach about 20 m forward.
            var tan8 = math.tan(math.radians(8f));
            var field = Field((x, z) => Floor + math.max(0f, z - (At.y + 6f)) * tan8);
            var straight = Layout(HotelSize.Large, HotelShape.Straight, 8, 8);
            Assert.AreEqual(HotelPlacementIssue.None, Check(field, straight).Issue);
            Assert.AreEqual(HotelPlacementIssue.TooSteep, Check(field, straight.WithShape(HotelShape.Angled)).Issue);
        }

        [Test]
        public void AddingASectionOntoASlope_TurnsInvalid_RemovingRestores()
        {
            // Right end of a Small at 300 with R sections: 300 + 6 + 8R + 8. Flat up to x = 342, 8° beyond.
            var tan8 = math.tan(math.radians(8f));
            var field = Field((x, z) => Floor + math.max(0f, x - 342f) * tan8);
            var three = Layout(HotelSize.Small, HotelShape.Straight, 1, 3);
            Assert.AreEqual(HotelPlacementIssue.None, Check(field, three).Issue);
            var four = three.WithSections(HotelSide.Right, 1, out var changed);
            Assert.IsTrue(changed);
            Assert.AreEqual(HotelPlacementIssue.TooSteep, Check(field, four).Issue);
            Assert.AreEqual(HotelPlacementIssue.None, Check(field, four.WithSections(HotelSide.Right, -1, out _)).Issue);
        }

        [Test]
        public void Floor_IsTheHighestSample_WithNothingAbove()
        {
            // Smooth bumps between 1,200.2 and 1,201.1 m.
            Func<float, float, float> ground = (x, z) => Floor + 0.65f + 0.45f * math.sin(x / 13f) * math.cos(z / 9f);
            var field = Field(ground);
            var layout = Layout(HotelSize.Medium, HotelShape.Angled, 3, 2);
            var r = Check(field, layout, yaw: 25f);
            Assert.IsTrue(r.IsValid, r.Issue.ToString());
            Assert.LessOrEqual(r.FloorAltitude, Floor + 1.1f + 1e-3f);
            Assert.GreaterOrEqual(r.MinGroundAltitude, Floor + 0.2f - 1e-3f);

            var highest = float.MinValue;
            foreach (var m in HotelGeometry.Build(layout).Modules)
            {
                for (var v = 0f; v <= 1f; v += 0.05f)
                {
                    for (var u = 0f; u <= 1f; u += 0.05f)
                    {
                        var local = math.lerp(math.lerp(m.FrontLeft, m.FrontRight, u), math.lerp(m.BackLeft, m.BackRight, u), v);
                        var p = HotelPlacement.ToWorld(At, 25f, local);
                        highest = math.max(highest, field.AltitudeAt(p.x, p.y));
                    }
                }
            }

            Assert.AreEqual(highest, r.FloorAltitude, 0.02f, "floor at the highest point; no fine sample more than 2 cm above it");
        }

        [Test]
        public void Outline_IsTheLayoutOutlineOnTheMap()
        {
            var layout = Layout(HotelSize.Small, HotelShape.Angled, 1, 1);
            var r = Check(Field((x, z) => Floor), layout, yaw: 90f);
            var local = HotelGeometry.Build(layout).Outline;
            Assert.AreEqual(local.Length, r.Outline.Length);
            for (var i = 0; i < local.Length; i++)
            {
                Assert.That(math.distance(HotelPlacement.ToWorld(At, 90f, local[i]), r.Outline[i]), Is.LessThan(1e-3f));
            }

            // Yaw 90 turns the front (+Z) to +X.
            Assert.AreEqual(At.x, r.Outline[2].x, 1e-3f, "entrance front-left on the front line");
            Assert.AreEqual(At.y + 6f, r.Outline[2].y, 1e-3f);
        }

        [Test]
        public void TwoIdenticalCalls_AreEqual()
        {
            var field = Field((x, z) => Floor + 0.3f * math.sin(x / 7f + z / 11f));
            var layout = Layout(HotelSize.Large, HotelShape.Angled, 6, 4);
            var a = Check(field, layout, yaw: 33f);
            var b = Check(field, layout, yaw: 33f);
            Assert.AreEqual(a.Issue, b.Issue);
            Assert.AreEqual(a.FloorAltitude, b.FloorAltitude);
            Assert.AreEqual(a.MinGroundAltitude, b.MinGroundAltitude);
            CollectionAssert.AreEqual(a.Outline, b.Outline);
        }

        [Test]
        public void Performance_WidestLargeUnder03Milliseconds()
        {
            // The real region classifier (valley edge noise), on a gently rolling valley floor.
            var regions = new MapRegions(new BaseMapSettings());
            var field = ApartmentPlacementTests.Field((x, z) => Floor + 0.3f * math.sin(x / 17f) * math.cos(z / 23f), 1201, Spacing);
            var at = new float2(1000f, 300f);
            var layout = Layout(HotelSize.Large, HotelShape.Angled, 8, 8);
            var geometry = HotelGeometry.Build(layout);
            Assert.IsTrue(HotelPlacement.Evaluate(field, regions, geometry, at, 10f).IsValid, "inside the valley");
            const int runs = 1000;
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < runs; i++)
            {
                HotelPlacement.Evaluate(field, regions, layout, at + new float2(i % 7, i % 5) * 0.1f, i % 90);
            }

            var meanMs = watch.Elapsed.TotalMilliseconds / runs;
            TestContext.WriteLine($"Widest Large placement: {meanMs:F4} ms per call");
            Assert.Less(meanMs, 0.3);
        }
    }
}
