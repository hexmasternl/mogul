using System;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Accommodation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services.FoodAndDrink
{
    /// <summary>The food-and-drink-placement spec on synthetic height fields and regions (assets-restaurants-and-bars task 2.1).</summary>
    public sealed class VenuePlacementTests
    {
        internal const int Size = 301; // 600 m at 2 m
        internal const float Spacing = 2f;
        internal const float Floor = 1200f;
        internal const float High = 2400f;
        internal static readonly float2 At = new float2(300f, 300f);

        internal sealed class Regions : IMapRegions
        {
            private readonly Func<float, float, MapRegion> _classify;

            public Regions(Func<float, float, MapRegion> classify) => _classify = classify;

            public MapRegion Classify(float x, float z) => _classify(x, z);
        }

        internal static readonly IMapRegions AllValley = new Regions((x, z) => MapRegion.Valley);
        internal static readonly IMapRegions AllMountain = new Regions((x, z) => MapRegion.Mountain);

        internal static HeightField Field(Func<float, float, float> altitude) => ApartmentPlacementTests.Field(altitude, Size, Spacing);

        /// <summary>An even slope falling towards +Z, so a venue at yaw 0 has its terrace facing downhill.</summary>
        internal static HeightField Slope(float degrees) => Field((x, z) => High - z * math.tan(math.radians(degrees)));

        internal static VenuePlacementResult Check(string id, HeightField field, IMapRegions regions = null, float2? at = null, float yaw = 0f) =>
            VenuePlacement.Evaluate(field, regions ?? AllValley, VenueCatalogue.Get(id), at ?? At, yaw);

        [Test]
        public void VillagePub_OnFlatValley_IsValid()
        {
            var r = Check("venue.bar.village-pub", Field((x, z) => Floor));
            Assert.AreEqual(VenuePlacementIssue.None, r.Issue);
            Assert.IsTrue(r.IsValid);
            Assert.AreEqual(Floor, r.FloorAltitude, 1e-3f);
            Assert.AreEqual(4, r.Outline.Length);
            Assert.AreEqual(0, r.Poles.Length, "valley venues stand on a plinth, not poles");
            Assert.AreEqual(Floor - VenuePlacement.PlinthEmbedM, r.PlinthBottomAltitude, 1e-3f);
        }

        [Test]
        public void Disco_PartlyOnTheApron_IsOutsideTheValley()
        {
            // The Disco is 18 m wide: centred at x = 300 it reaches x = 309; the valley ends at x = 305.
            var regions = new Regions((x, z) => x < 305f ? MapRegion.Valley : MapRegion.Apron);
            var r = Check("venue.dancing.disco", Field((x, z) => Floor), regions);
            Assert.AreEqual(VenuePlacementIssue.OutsideValley, r.Issue);
            Assert.AreEqual(VenuePlacementIssue.None, Check("venue.dancing.disco", Field((x, z) => Floor), regions, new float2(280f, 300f)).Issue);
        }

        [Test]
        public void Nightclub_WithAn8DegreeBank_IsTooSteep()
        {
            // Flat up to x = 305, then 8° up; the Nightclub (24 m wide) reaches x = 312, so the drop stays under 1.5 m.
            var field = Field((x, z) => Floor + math.max(0f, x - 305f) * math.tan(math.radians(8f)));
            var r = Check("venue.dancing.nightclub", field);
            Assert.AreEqual(VenuePlacementIssue.TooSteep, r.Issue);
            Assert.Less(r.FloorAltitude - r.MinGroundAltitude, VenuePlacement.ValleyMaxDropM);
        }

        [Test]
        public void RegularRestaurant_On2DegreesWith08mRelief_IsValid()
        {
            // A 2° plane falling along the diagonal: about 0.7 m from the highest to the lowest corner.
            var g = math.tan(math.radians(2f)) / math.SQRT2;
            var r = Check("venue.restaurant.regular", Field((x, z) => Floor + g * (x + z)));
            Assert.AreEqual(VenuePlacementIssue.None, r.Issue);
            Assert.Greater(r.FloorAltitude - r.MinGroundAltitude, 0.6f);
        }

        [Test]
        public void ValleyVenue_TooUneven_WhenTheDropExceeds1_5m()
        {
            // 4° (allowed) over the Nightclub's 24 m width: 1.7 m drop.
            var r = Check("venue.dancing.nightclub", Field((x, z) => Floor + x * math.tan(math.radians(4f))));
            Assert.AreEqual(VenuePlacementIssue.TooUneven, r.Issue);
        }

        [Test]
        public void AlpineHut_OnAnEven30DegreeSlope_FacingDownhill_IsValid()
        {
            var r = Check("venue.restaurant.alpine-hut", Slope(30f), AllMountain);
            Assert.AreEqual(VenuePlacementIssue.None, r.Issue);
            Assert.AreEqual(High - (At.y - 9f) * math.tan(math.radians(30f)), r.FloorAltitude, 0.01f, "floor at the uphill edge");
            Assert.Greater(r.Poles.Length, 0);
        }

        [Test]
        public void Panorama_OnFlatValley_IsValid()
        {
            var r = Check("venue.restaurant.panorama", Field((x, z) => Floor), AllValley);
            Assert.AreEqual(VenuePlacementIssue.None, r.Issue);
        }

        [Test]
        public void TerraceOverA40DegreeCliff_IsTooSteep()
        {
            // The Alpine hut's full footprint runs z = 291..309, the terrace from z = 301; the cliff starts at z = 303.
            var field = Field((x, z) => High - math.max(0f, z - 303f) * math.tan(math.radians(40f)));
            var r = Check("venue.restaurant.alpine-hut", field, AllMountain);
            Assert.AreEqual(VenuePlacementIssue.TooSteep, r.Issue);
            Assert.Less(r.FloorAltitude - r.MinGroundAltitude, VenuePlacement.MountainMaxDropM, "only the steepness fails");
        }

        [Test]
        public void MountainLodge_On30Degrees_FacingDownhill_IsTooUneven()
        {
            var r = Check("venue.restaurant.mountain-lodge", Slope(30f), AllMountain);
            Assert.AreEqual(VenuePlacementIssue.TooUneven, r.Issue);
            Assert.Greater(r.FloorAltitude - r.MinGroundAltitude, 16f, "28 m deep at 30° drops about 16 m");
        }

        [Test]
        public void FootprintOverTheMapEdge_IsOutsideTheMap()
        {
            foreach (var id in new[] { "venue.restaurant.mountain-lodge", "venue.bar.village-pub" })
            {
                var r = Check(id, Field((x, z) => Floor), at: new float2(3f, 300f));
                Assert.AreEqual(VenuePlacementIssue.OutsideMap, r.Issue, id);
                Assert.AreEqual(4, r.Outline.Length, "the outline is still returned for the preview");
            }
        }

        [Test]
        public void OutsideMap_TakesPriorityOverOutsideValley()
        {
            var r = Check("venue.bar.village-pub", Field((x, z) => Floor), AllMountain, new float2(1f, 300f));
            Assert.AreEqual(VenuePlacementIssue.OutsideMap, r.Issue);
        }

        [Test]
        public void MountainDesign_IgnoresRegions()
        {
            var r = Check("venue.dancing.apres-ski", Field((x, z) => Floor), AllMountain, yaw: 37f);
            Assert.AreEqual(VenuePlacementIssue.None, r.Issue);
        }

        [Test]
        public void Rotation_TurnsTheOutline()
        {
            var d = VenueCatalogue.Get("venue.restaurant.alpine-hut");
            var r = Check(d.Id, Field((x, z) => Floor), yaw: 90f);
            // Yaw 90° turns the front (+Z) towards +X: the front-left corner (-6, +9) lands at (+9, +6) from the centre.
            Assert.AreEqual(At.x + d.FullFootprint.y * 0.5f, r.Outline[0].x, 1e-3f);
            Assert.AreEqual(At.y + d.FullFootprint.x * 0.5f, r.Outline[0].y, 1e-3f);
        }

        [Test]
        public void TwoIdenticalCalls_GiveIdenticalResults()
        {
            var field = Field((x, z) => High - z * 0.4f + 2f * math.sin(x / 13f));
            var a = Check("venue.restaurant.panorama", field, AllMountain, new float2(311.3f, 287.9f), 23f);
            var b = Check("venue.restaurant.panorama", field, AllMountain, new float2(311.3f, 287.9f), 23f);
            Assert.AreEqual(a.Issue, b.Issue);
            Assert.AreEqual(a.FloorAltitude, b.FloorAltitude);
            Assert.AreEqual(a.MinGroundAltitude, b.MinGroundAltitude);
            CollectionAssert.AreEqual(a.Outline, b.Outline);
            Assert.AreEqual(a.Poles.Length, b.Poles.Length);
            for (var i = 0; i < a.Poles.Length; i++)
            {
                Assert.AreEqual(a.Poles[i].Position, b.Poles[i].Position);
                Assert.AreEqual(a.Poles[i].FootAltitude, b.Poles[i].FootAltitude);
                Assert.AreEqual(a.Poles[i].Hidden, b.Poles[i].Hidden);
                Assert.AreEqual(a.Poles[i].BraceTo, b.Poles[i].BraceTo);
            }
        }
    }
}
