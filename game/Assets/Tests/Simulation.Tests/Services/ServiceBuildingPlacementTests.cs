using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Services;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Accommodation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services
{
    /// <summary>The service-building-placement spec on synthetic height fields and regions (task 1.3).</summary>
    public sealed class ServiceBuildingPlacementTests
    {
        private const int Size = 301; // 600 m at 2 m
        private const float Spacing = 2f;
        private const float Floor = 1200f;
        private static readonly float2 At = new float2(300f, 300f);

        public sealed class Regions : IMapRegions
        {
            private readonly Func<float, float, MapRegion> _classify;

            public Regions(Func<float, float, MapRegion> classify) => _classify = classify;

            public MapRegion Classify(float x, float z) => _classify(x, z);
        }

        public static readonly IMapRegions AllValley = new Regions((x, z) => MapRegion.Valley);
        public static readonly IMapRegions AllMountain = new Regions((x, z) => MapRegion.Mountain);

        public static HeightField Field(Func<float, float, float> altitude) => ApartmentPlacementTests.Field(altitude, Size, Spacing);

        private static HeightField Flat() => Field((x, z) => Floor);

        private static ServiceBuildingDesign Garage => ServiceBuildingCatalogue.Get(ServiceBuildingKind.MaintenanceGarage);
        private static ServiceBuildingDesign Rescue => ServiceBuildingCatalogue.Get(ServiceBuildingKind.RescueStation);
        private static ServiceBuildingDesign Medical => ServiceBuildingCatalogue.Get(ServiceBuildingKind.MedicalCentre);

        private static ServiceBuildingPlacementResult Check(HeightField field, in ServiceBuildingDesign design, IMapRegions regions = null,
            float2? at = null, float yaw = 0f, IReadOnlyList<BuildingFootprint> built = null, TreeGridIndex trees = null) =>
            ServiceBuildingPlacement.Evaluate(field, regions ?? AllValley, design, at ?? At, yaw, built, trees);

        [Test]
        public void RescueStation_OnFlatEnoughMountainGround_IsValid()
        {
            var r = Check(Field((x, z) => Floor + z * 0.02f), Rescue, AllMountain);
            Assert.AreEqual(ServicePlacementIssue.None, r.Issue);
            Assert.IsTrue(r.IsValid);
            Assert.AreEqual(ServicePlacementIssue.None, Check(Flat(), Garage, AllMountain).Issue, "the garage may stand on the mountain too");
        }

        [Test]
        public void MedicalCentre_PartlyOnTheApron_IsOutsideTheValley()
        {
            // Valley west of x = 305; the Medical centre at x = 300 reaches 310.
            var regions = new Regions((x, z) => x < 305f ? MapRegion.Valley : MapRegion.Apron);
            var r = Check(Flat(), Medical, regions);
            Assert.AreEqual(ServicePlacementIssue.OutsideValley, r.Issue);
            Assert.IsFalse(r.IsValid);
            Assert.AreEqual(ServicePlacementIssue.None, Check(Flat(), Medical, regions, new float2(290f, 300f)).Issue);
            Assert.AreEqual(ServicePlacementIssue.OutsideValley, Check(Flat(), Medical, AllMountain).Issue);
        }

        [Test]
        public void MaintenanceGarage_PartlyOffTheMap_IsOutsideTheMap()
        {
            var r = Check(Flat(), Garage, at: new float2(5f, 300f));
            Assert.AreEqual(ServicePlacementIssue.OutsideMap, r.Issue);
            Assert.AreEqual(4, r.Outline.Length, "the outline is still returned for the preview");
            Assert.AreEqual(ServicePlacementIssue.OutsideMap, Check(Flat(), Garage, at: new float2(300f, 590f)).Issue);
            Assert.AreEqual(ServicePlacementIssue.None, Check(Flat(), Garage, at: new float2(300f, 590f), yaw: 90f).Issue,
                "turned 90°, its 26 m depth runs along X");
        }

        [Test]
        public void GentleGround_FourDegreesAndOneMetre_IsValid()
        {
            // 1.0 m over the garage's 16 m width: 3.6°.
            var r = Check(Field((x, z) => Floor + (x - At.x) * (1f / 16f)), Garage);
            Assert.AreEqual(ServicePlacementIssue.None, r.Issue);
            Assert.AreEqual(1f, r.FloorAltitude - r.MinGroundAltitude, 1e-3f);
        }

        [Test]
        public void TwelveDegreeBank_UnderPartOfIt_IsTooSteep()
        {
            // Flat up to x = 304, then a 12° bank: the station's right 2 m stand on it (0.43 m of relief).
            var r = Check(Field((x, z) => Floor + math.max(0f, x - 304f) * math.tan(math.radians(12f))), Rescue);
            Assert.AreEqual(ServicePlacementIssue.TooSteep, r.Issue);
        }

        [Test]
        public void EvenFiveDegreeSlope_AlongTheGaragesDepth_IsTooUneven()
        {
            var r = Check(Field((x, z) => Floor + z * math.tan(math.radians(5f))), Garage);
            Assert.AreEqual(ServicePlacementIssue.TooUneven, r.Issue);
            Assert.AreEqual(ServicePlacementIssue.None, Check(Field((x, z) => Floor + z * math.tan(math.radians(5f))), Medical).Issue,
                "16 m deep at 5° varies 1.4 m: just within");
        }

        [Test]
        public void TooSteep_TakesPriorityOverTooUneven()
        {
            var r = Check(Field((x, z) => Floor + z * math.tan(math.radians(10f))), Garage);
            Assert.AreEqual(ServicePlacementIssue.TooSteep, r.Issue);
        }

        [Test]
        public void SameSpotAsABuiltRescueStation_IsSpaceTaken()
        {
            var built = new List<BuildingFootprint> { ServiceBuildingPlacement.Footprint(Rescue, At, 0f) };
            var r = Check(Flat(), Rescue, built: built);
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken, r.Issue);
        }

        [Test]
        public void HalfAMetreBesideAnApartment_IsValid_AndOnIt_IsSpaceTaken()
        {
            var small = ApartmentCatalogue.Get(ApartmentSize.Small, ApartmentVariant.Regular);
            var beside = At + new float2(Medical.FootprintM.x * 0.5f + 0.5f + small.FootprintM.x * 0.5f, 0f);
            var built = new List<BuildingFootprint> { new BuildingFootprint(beside, 0f, small.FootprintM) };
            Assert.AreEqual(ServicePlacementIssue.None, Check(Flat(), Medical, built: built).Issue);

            var into = new List<BuildingFootprint> { new BuildingFootprint(beside - new float2(1f, 0f), 0f, small.FootprintM) };
            Assert.AreEqual(ServicePlacementIssue.SpaceTaken, Check(Flat(), Medical, built: into).Issue);
        }

        [Test]
        public void SpaceTaken_IsOnlyReported_WhenTheGroundPasses()
        {
            var built = new List<BuildingFootprint> { ServiceBuildingPlacement.Footprint(Garage, At, 0f) };
            Assert.AreEqual(ServicePlacementIssue.TooUneven,
                Check(Field((x, z) => Floor + z * math.tan(math.radians(5f))), Garage, built: built).Issue);
            Assert.AreEqual(ServicePlacementIssue.OutsideValley, Check(Flat(), Medical, AllMountain, built: built).Issue);
        }

        [Test]
        public void Floor_IsAtTheHighestPoint()
        {
            // 1,200.2 m at the left wall rising to 1,201.3 m at the right wall of the 20 m wide Medical centre.
            var left = At.x - 10f;
            var r = Check(Field((x, z) => 1200.2f + (x - left) * (1.1f / 20f)), Medical);
            Assert.IsTrue(r.IsValid, r.Issue.ToString());
            Assert.AreEqual(1201.3f, r.FloorAltitude, 1e-3f);
            Assert.AreEqual(1200.2f, r.MinGroundAltitude, 1e-3f);
        }

        [Test]
        public void Outline_StaysAboveTheGround_AndTheLowestPointIsReported()
        {
            // 1.2 m across the garage's width: the plinth runs from the floor down past MinGroundAltitude everywhere.
            var field = Field((x, z) => Floor + (x - At.x) * (1.2f / 16f));
            var r = Check(field, Garage, yaw: 0f);
            Assert.IsTrue(r.IsValid, r.Issue.ToString());
            for (var i = 0; i < r.Outline.Length; i++)
            {
                var a = r.Outline[i];
                var b = r.Outline[(i + 1) % r.Outline.Length];
                for (var t = 0f; t <= 1f; t += 0.05f)
                {
                    var p = math.lerp(a, b, t);
                    var ground = field.AltitudeAt(p.x, p.y);
                    Assert.LessOrEqual(ground, r.FloorAltitude + 1e-3f);
                    Assert.GreaterOrEqual(ground, r.MinGroundAltitude - 1e-3f);
                }
            }

            Assert.AreEqual(1.2f, r.FloorAltitude - r.MinGroundAltitude, 1e-3f);
        }

        [Test]
        public void TreesInTheFootprint_AreListed_AndOneJustOutsideIsNot()
        {
            var h = Rescue.FootprintM * 0.5f;
            var trees = new TreeGridIndex(new[]
            {
                At + new float2(1f, 2f),
                At + new float2(-h.x + 0.3f, -h.y + 0.3f),
                At + new float2(h.x + 0.2f, 0f),
            });
            var r = Check(Flat(), Rescue, trees: trees);
            Assert.IsTrue(r.IsValid);
            CollectionAssert.AreEqual(new[] { 0, 1 }, r.Trees);
        }

        [Test]
        public void TheSameCheckTwice_GivesTheSameResult()
        {
            var field = Field((x, z) => Floor + 0.5f * math.sin(x / 13f) + 0.3f * math.cos(z / 7f));
            var trees = new TreeGridIndex(new[] { At, At + new float2(3f, -4f) });
            var built = new List<BuildingFootprint> { new BuildingFootprint(At + new float2(30f, 0f), 20f, new float2(9f, 8f)) };
            foreach (var design in ServiceBuildingCatalogue.All)
            {
                var a = Check(field, design, yaw: 35f, built: built, trees: trees);
                var b = Check(field, design, yaw: 35f, built: built, trees: trees);
                Assert.AreEqual(a.Issue, b.Issue);
                Assert.AreEqual(a.FloorAltitude, b.FloorAltitude);
                Assert.AreEqual(a.MinGroundAltitude, b.MinGroundAltitude);
                CollectionAssert.AreEqual(a.Trees, b.Trees);
                CollectionAssert.AreEqual(a.Outline, b.Outline);
            }
        }
    }
}
