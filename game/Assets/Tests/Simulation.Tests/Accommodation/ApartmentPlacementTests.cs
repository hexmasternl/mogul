using System;
using System.Diagnostics;
using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The apartment-placement spec on synthetic height fields (design §2–3).</summary>
    public sealed class ApartmentPlacementTests
    {
        private const int Size = 81;
        private const float Spacing = 1f;
        private static readonly float2 Centre = new float2(40f, 40f);

        private static ApartmentDesign Design(ApartmentSize size) => ApartmentCatalogue.Get(size, ApartmentVariant.Regular);

        internal static HeightField Field(Func<float, float, float> altitude, int size = Size, float spacing = Spacing)
        {
            var f = new HeightField(size, size, spacing);
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    f[x, z] = altitude(x * spacing, z * spacing);
                }
            }

            return f;
        }

        /// <summary>Even slope rising towards +X at the given angle.</summary>
        private static HeightField Slope(float degrees, float baseAltitude = 1400f) =>
            Field((x, z) => baseAltitude + (x - Centre.x) * math.tan(math.radians(degrees)));

        [Test]
        public void FlatGround_IsValid_WithHiddenPoles()
        {
            var r = ApartmentPlacement.Evaluate(Field((x, z) => 1500f), Design(ApartmentSize.Large), Centre, 0f);
            Assert.IsTrue(r.IsValid);
            Assert.AreEqual(1500f, r.FloorAltitude, 1e-4f);
            Assert.IsTrue(r.Poles.All(p => p.Hidden));
            Assert.IsTrue(r.Poles.All(p => math.abs(p.Length - ApartmentPlacement.PoleEmbedM) < 1e-4f));
        }

        [Test]
        public void EvenEightDegrees_SmallIsValid()
        {
            var r = ApartmentPlacement.Evaluate(Slope(8f), Design(ApartmentSize.Small), Centre, 0f);
            Assert.AreEqual(PlacementIssue.None, r.Issue);
        }

        [Test]
        public void ThirteenDegrees_LargeIsTooUneven()
        {
            // 15 m wide along the slope: drops 15 · tan 13° ≈ 3.46 m.
            var r = ApartmentPlacement.Evaluate(Slope(13f), Design(ApartmentSize.Large), Centre, 0f);
            Assert.AreEqual(PlacementIssue.TooUneven, r.Issue);
            Assert.Greater(r.FloorAltitude - r.MinGroundAltitude, 3.4f);
        }

        [Test]
        public void TwentyDegreeBankUnderOneCorner_IsTooSteep()
        {
            // A 20° bank rising diagonally beyond a line about 2 m inside the front-right corner.
            var corner = Centre + new float2(4.5f, -4f);
            var t = math.tan(math.radians(20f));
            var field = Field((x, z) =>
            {
                var d = ((x - corner.x) - (z - corner.y)) / math.SQRT2 + 2f;
                return 1400f + math.max(0f, d) * t;
            });
            var r = ApartmentPlacement.Evaluate(field, Design(ApartmentSize.Small), Centre, 0f);
            Assert.AreEqual(PlacementIssue.TooSteep, r.Issue);
        }

        [Test]
        public void TooSteep_TakesPriorityOverTooUneven()
        {
            var r = ApartmentPlacement.Evaluate(Slope(20f), Design(ApartmentSize.Large), Centre, 0f);
            Assert.AreEqual(PlacementIssue.TooSteep, r.Issue);
        }

        [Test]
        public void HollowInTheMiddle_FloorStaysAtTheHighestPoint()
        {
            var field = Field((x, z) =>
            {
                var d = math.distance(new float2(x, z), Centre);
                return 1413.8f - (d < 5.5f ? 0.8f * 0.5f * (1f + math.cos(math.PI * d / 5.5f)) : 0f);
            });
            var r = ApartmentPlacement.Evaluate(field, Design(ApartmentSize.Large), Centre, 0f);
            Assert.IsTrue(r.IsValid, r.Issue.ToString());
            Assert.AreEqual(1413.8f, r.FloorAltitude, 1e-3f);
            for (var z = -5.5f; z <= 5.5f; z += 0.5f)
            {
                for (var x = -7.5f; x <= 7.5f; x += 0.5f)
                {
                    Assert.LessOrEqual(field.AltitudeAt(Centre.x + x, Centre.y + z), r.FloorAltitude + 1e-4f);
                }
            }
        }

        [Test]
        public void FloorHeight_IsTheHighestTerrainPoint()
        {
            // Ground from 1,412.0 to 1,413.8 m under a 9 m Small.
            var field = Field((x, z) => 1412.9f + (x - Centre.x) * 1.8f / 9f);
            var r = ApartmentPlacement.Evaluate(field, Design(ApartmentSize.Small), Centre, 0f);
            Assert.IsTrue(r.IsValid);
            Assert.AreEqual(1413.8f, r.FloorAltitude, 1e-3f);
            Assert.AreEqual(1412.0f, r.MinGroundAltitude, 1e-3f);
        }

        [Test]
        public void OverTheMapEdge_IsOutsideMap()
        {
            var flat = Field((x, z) => 1400f);
            var r = ApartmentPlacement.Evaluate(flat, Design(ApartmentSize.Medium), new float2(3f, 40f), 0f);
            Assert.AreEqual(PlacementIssue.OutsideMap, r.Issue);
            Assert.IsFalse(r.IsValid);
            var rotated = ApartmentPlacement.Evaluate(flat, Design(ApartmentSize.Large), new float2(74f, 74f), 45f);
            Assert.AreEqual(PlacementIssue.OutsideMap, rotated.Issue);
        }

        [TestCase(ApartmentSize.Small, 10)]
        [TestCase(ApartmentSize.Medium, 12)]
        [TestCase(ApartmentSize.Double, 12)]
        [TestCase(ApartmentSize.Large, 14)]
        public void Poles_CountCornersAndSpacing(ApartmentSize size, int count)
        {
            var design = Design(size);
            var r = ApartmentPlacement.Evaluate(Slope(5f), design, Centre, 30f);
            Assert.AreEqual(count, r.Poles.Length);
            var h = design.FootprintM * 0.5f - ApartmentPlacement.PoleInsetM;
            foreach (var corner in new[] { new float2(-h.x, -h.y), new float2(h.x, -h.y), new float2(h.x, h.y), new float2(-h.x, h.y) })
            {
                Assert.IsTrue(r.Poles.Any(p => math.distance(p.LocalPosition, corner) < 1e-4f), $"corner {corner}");
            }

            for (var i = 0; i < r.Poles.Length; i++)
            {
                var next = r.Poles[(i + 1) % r.Poles.Length];
                Assert.LessOrEqual(math.distance(r.Poles[i].LocalPosition, next.LocalPosition), 4f + 1e-4f);
            }
        }

        [Test]
        public void Poles_DownhillLonger_FeetBelowTheGround()
        {
            var field = Slope(8f);
            var r = ApartmentPlacement.Evaluate(field, Design(ApartmentSize.Medium), Centre, 0f);
            var uphill = r.Poles.Where(p => p.LocalPosition.x > 0f).Max(p => p.Length);
            var downhill = r.Poles.Where(p => p.LocalPosition.x < 0f).Min(p => p.Length);
            Assert.Greater(downhill, uphill);
            foreach (var p in r.Poles)
            {
                var foot = r.FloorAltitude - p.Length;
                Assert.LessOrEqual(foot, field.AltitudeAt(p.WorldPosition.x, p.WorldPosition.y) + 1e-4f);
            }
        }

        [Test]
        public void RepeatedCalls_AreIdentical()
        {
            var field = Slope(7f);
            var design = Design(ApartmentSize.Double);
            var a = ApartmentPlacement.Evaluate(field, design, Centre + 0.37f, 17f);
            var b = ApartmentPlacement.Evaluate(field, design, Centre + 0.37f, 17f);
            Assert.AreEqual(a.Issue, b.Issue);
            Assert.AreEqual(a.FloorAltitude, b.FloorAltitude);
            CollectionAssert.AreEqual(a.Poles.Select(p => p.Length), b.Poles.Select(p => p.Length));
        }

        [Test]
        public void Performance_LargeUnderPointOneMillisecond()
        {
            var field = Slope(6f);
            var design = Design(ApartmentSize.Large);
            ApartmentPlacement.Evaluate(field, design, Centre, 10f);
            const int runs = 1000;
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < runs; i++)
            {
                ApartmentPlacement.Evaluate(field, design, Centre + new float2(i % 7, i % 5) * 0.1f, i % 90);
            }

            var meanMs = watch.Elapsed.TotalMilliseconds / runs;
            TestContext.WriteLine($"Large placement: {meanMs:F4} ms per call");
            Assert.Less(meanMs, 0.1);
        }
    }
}
