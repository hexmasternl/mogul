using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The lodging-placement spec on synthetic height fields (game-play-chalets-guesthouses-hostels task 2.1).</summary>
    public sealed class LodgingPlacementTests
    {
        private static readonly float2 Centre = new float2(40f, 40f);

        private sealed class Regions : IMapRegions
        {
            private readonly Func<float, float, MapRegion> _classify;

            public Regions(Func<float, float, MapRegion> classify) => _classify = classify;

            public MapRegion Classify(float x, float z) => _classify(x, z);
        }

        private static readonly IMapRegions AllValley = new Regions((x, z) => MapRegion.Valley);
        private static readonly IMapRegions AllMountain = new Regions((x, z) => MapRegion.Mountain);

        private static LodgingDesign D(LodgingType type, LodgingSize size) => LodgingCatalogue.Get(type, size);

        private static HeightField Flat(float altitude = 1500f) => ApartmentPlacementTests.Field((x, z) => altitude);

        /// <summary>Even slope rising towards +X.</summary>
        private static HeightField Slope(float degrees, float baseAltitude = 1400f) =>
            ApartmentPlacementTests.Field((x, z) => baseAltitude + (x - Centre.x) * math.tan(math.radians(degrees)));

        [Test]
        public void ChaletOnTheMountain_IsValid()
        {
            var r = LodgingPlacement.Evaluate(Slope(8f), AllMountain, D(LodgingType.Chalet, LodgingSize.Medium), Centre, 0f);
            Assert.AreEqual(PlacementIssue.None, r.Issue);
            Assert.LessOrEqual(r.FloorAltitude - r.MinGroundAltitude, 3f);
        }

        [Test]
        public void HostelOnTheMountain_IsOutsideTheValley()
        {
            var r = LodgingPlacement.Evaluate(Slope(8f), AllMountain, D(LodgingType.Hostel, LodgingSize.Small), Centre, 0f);
            Assert.AreEqual(PlacementIssue.OutsideValley, r.Issue);
        }

        [Test]
        public void GuesthouseReachingOutOfTheValley_IsOutsideTheValley()
        {
            // Guesthouse Small is 12 m wide: its right edge at x = 46 crosses a valley edge at x = 45.
            var regions = new Regions((x, z) => x < 45f ? MapRegion.Valley : MapRegion.Apron);
            var r = LodgingPlacement.Evaluate(Flat(), regions, D(LodgingType.Guesthouse, LodgingSize.Small), Centre, 0f);
            Assert.AreEqual(PlacementIssue.OutsideValley, r.Issue);
            var chalet = LodgingPlacement.Evaluate(Flat(), regions, D(LodgingType.Chalet, LodgingSize.Small), Centre, 0f);
            Assert.AreEqual(PlacementIssue.None, chalet.Issue, "chalets may stand outside the valley");
        }

        [Test]
        public void LargeHostelLongSideDownhill_IsTooUneven()
        {
            // 24 m along a 10° slope drops 24 · tan 10° ≈ 4.2 m.
            var r = LodgingPlacement.Evaluate(Slope(10f), AllValley, D(LodgingType.Hostel, LodgingSize.Large), Centre, 0f);
            Assert.AreEqual(PlacementIssue.TooUneven, r.Issue);
            Assert.AreEqual(4.2f, r.FloorAltitude - r.MinGroundAltitude, 0.1f);
        }

        [Test]
        public void SmallGuesthouseOnFiveDegrees_IsValid()
        {
            var r = LodgingPlacement.Evaluate(Slope(5f), AllValley, D(LodgingType.Guesthouse, LodgingSize.Small), Centre, 0f);
            Assert.AreEqual(PlacementIssue.None, r.Issue);
        }

        [Test]
        public void TwentyDegrees_IsTooSteep()
        {
            var r = LodgingPlacement.Evaluate(Slope(20f), AllMountain, D(LodgingType.Chalet, LodgingSize.Small), Centre, 0f);
            Assert.AreEqual(PlacementIssue.TooSteep, r.Issue);
        }

        [Test]
        public void ChaletOnASlope_FloorAtTheHighestPoint_DownhillPolesLonger()
        {
            // 10 m wide along X, rising 2.5 m: from 1,640.0 m to 1,642.5 m (14°).
            var field = ApartmentPlacementTests.Field((x, z) => 1640f + (x - (Centre.x - 5f)) * 0.25f);
            var r = LodgingPlacement.Evaluate(field, AllValley, D(LodgingType.Chalet, LodgingSize.Small), Centre, 0f);
            Assert.AreEqual(PlacementIssue.None, r.Issue);
            Assert.AreEqual(1642.5f, r.FloorAltitude, 0.01f);
            Assert.AreEqual(1640f, r.MinGroundAltitude, 0.01f);
            var downhill = r.Poles.Where(p => p.LocalPosition.x < 0f).Max(p => p.Length);
            var uphill = r.Poles.Where(p => p.LocalPosition.x > 0f).Min(p => p.Length);
            Assert.Greater(downhill, uphill);
            Assert.IsTrue(r.Poles.All(p => r.FloorAltitude - p.Length < p.GroundAltitude - 0.49f),
                "every pole reaches into the ground");
        }

        [TestCase("chalet.small")]
        [TestCase("guesthouse.large")]
        [TestCase("hostel.large")]
        public void Poles_AtTheCorners_AtMostFourMetresApart(string id)
        {
            var design = LodgingCatalogue.Get(id);
            var r = LodgingPlacement.Evaluate(Flat(), AllValley, design, Centre, 0f);
            var h = design.FootprintM * 0.5f - ApartmentPlacement.PoleInsetM;
            foreach (var corner in new[] { new float2(-h.x, -h.y), new float2(h.x, -h.y), new float2(h.x, h.y), new float2(-h.x, h.y) })
            {
                Assert.IsTrue(r.Poles.Any(p => math.distance(p.LocalPosition, corner) < 1e-3f), $"corner {corner}");
            }

            for (var i = 0; i < r.Poles.Length; i++)
            {
                var a = r.Poles[i].LocalPosition;
                var b = r.Poles[(i + 1) % r.Poles.Length].LocalPosition;
                Assert.LessOrEqual(math.distance(a, b), ApartmentPlacement.MaxPoleSpacingM + 1e-3f);
            }
        }

        [Test]
        public void OnTopOfAnApartment_IsSpaceTaken()
        {
            var apartment = ApartmentCatalogue.Get(ApartmentSize.Small, ApartmentVariant.Regular);
            var chalet = D(LodgingType.Chalet, LodgingSize.Small);
            // Apartment to the right; the chalet's right edge reaches 1 m into it.
            var apartmentCentre = Centre + new float2(chalet.FootprintM.x / 2f + apartment.FootprintM.x / 2f - 1f, 0f);
            var built = new List<BuildingFootprint> { new BuildingFootprint(apartmentCentre, 0f, apartment.FootprintM) };
            var r = LodgingPlacement.Evaluate(Flat(), AllValley, chalet, Centre, 0f, built, null);
            Assert.AreEqual(PlacementIssue.SpaceTaken, r.Issue);

            var touching = new List<BuildingFootprint>
            {
                new BuildingFootprint(Centre + new float2(chalet.FootprintM.x / 2f + apartment.FootprintM.x / 2f, 0f), 0f, apartment.FootprintM),
            };
            Assert.AreEqual(PlacementIssue.None, LodgingPlacement.Evaluate(Flat(), AllValley, chalet, Centre, 0f, touching, null).Issue,
                "touching edges do not overlap");
        }

        [Test]
        public void ReasonOrder_MapValleySteepUnevenSpace()
        {
            var hostel = D(LodgingType.Hostel, LodgingSize.Small);
            var built = new List<BuildingFootprint> { new BuildingFootprint(Centre, 0f, hostel.FootprintM) };
            // Outside the map wins over outside the valley.
            Assert.AreEqual(PlacementIssue.OutsideMap,
                LodgingPlacement.Evaluate(Flat(), AllMountain, hostel, new float2(3f, 40f), 0f, built, null).Issue);
            // Outside the valley wins over too steep and space taken.
            Assert.AreEqual(PlacementIssue.OutsideValley, LodgingPlacement.Evaluate(Slope(20f), AllMountain, hostel, Centre, 0f, built, null).Issue);
            // Too steep wins over space taken.
            Assert.AreEqual(PlacementIssue.TooSteep, LodgingPlacement.Evaluate(Slope(20f), AllValley, hostel, Centre, 0f, built, null).Issue);
            // Too uneven wins over space taken.
            var large = D(LodgingType.Hostel, LodgingSize.Large);
            Assert.AreEqual(PlacementIssue.TooUneven, LodgingPlacement.Evaluate(Slope(10f), AllValley, large, Centre, 0f, built, null).Issue);
            Assert.AreEqual(PlacementIssue.SpaceTaken, LodgingPlacement.Evaluate(Flat(), AllValley, hostel, Centre, 0f, built, null).Issue);
        }

        [Test]
        public void TreesInsideTheFootprint_AreListed_NoneRemovedByTheCheck()
        {
            var chalet = D(LodgingType.Chalet, LodgingSize.Small);
            var h = chalet.FootprintM * 0.5f;
            var positions = new[]
            {
                Centre + new float2(-h.x + 0.5f, -h.y + 0.5f),
                Centre + new float2(h.x - 0.5f, -h.y + 0.5f),
                Centre + new float2(h.x - 0.5f, h.y - 0.5f),
                Centre,
                Centre + new float2(h.x + 0.5f, 0f), // just outside
                new float2(5f, 5f),
            };
            var trees = new TreeGridIndex(positions);
            var removed = new HashSet<int>();
            var r = LodgingPlacement.Evaluate(Flat(), AllMountain, chalet, Centre, 0f, null, trees, removed);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, r.Trees);
            Assert.IsEmpty(removed);
        }

        [Test]
        public void RepeatCheck_GivesTheSameResult()
        {
            var design = D(LodgingType.Guesthouse, LodgingSize.Medium);
            var field = Slope(6f);
            var a = LodgingPlacement.Evaluate(field, AllValley, design, Centre, 37f);
            var b = LodgingPlacement.Evaluate(field, AllValley, design, Centre, 37f);
            Assert.AreEqual(a.Issue, b.Issue);
            Assert.AreEqual(a.FloorAltitude, b.FloorAltitude);
            CollectionAssert.AreEqual(a.Poles.Select(p => p.Length), b.Poles.Select(p => p.Length));
        }

        [Test]
        public void SameFootprint_GivesTheApartmentResult()
        {
            // Chalet Medium and apartment Medium share 12 × 9 m: the shared check must give identical numbers.
            var apartment = ApartmentCatalogue.Get(ApartmentSize.Medium, ApartmentVariant.Regular);
            var chalet = D(LodgingType.Chalet, LodgingSize.Medium);
            var field = Slope(9f);
            var a = ApartmentPlacement.Evaluate(field, apartment, Centre, 20f);
            var c = LodgingPlacement.Evaluate(field, AllValley, chalet, Centre, 20f);
            Assert.AreEqual(a.Issue, c.Issue);
            Assert.AreEqual(a.FloorAltitude, c.FloorAltitude);
            CollectionAssert.AreEqual(a.Poles.Select(p => p.Length), c.Poles.Select(p => p.Length));
        }
    }
}
