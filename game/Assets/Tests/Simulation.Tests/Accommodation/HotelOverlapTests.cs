using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The hotel-placement delta "No overlap with other buildings" (game-play-hotel-build-tool task 1.2).</summary>
    public sealed class HotelOverlapTests
    {
        private const float Floor = 1200f;
        private static readonly float2 At = new float2(300f, 300f);

        private sealed class Regions : IMapRegions
        {
            private readonly Func<float, float, MapRegion> _classify;

            public Regions(Func<float, float, MapRegion> classify) => _classify = classify;

            public MapRegion Classify(float x, float z) => _classify(x, z);
        }

        private static readonly IMapRegions AllValley = new Regions((x, z) => MapRegion.Valley);

        private static HeightField Flat() => ApartmentPlacementTests.Field((x, z) => Floor, 301, 2f);

        private static HotelLayout Small(HotelShape shape, int left, int right) =>
            new HotelLayout(HotelCatalogue.Get(HotelSize.Small, HotelVariant.Regular), shape, left, right);

        private static HotelPlacementResult Check(HeightField field, in HotelLayout layout, IReadOnlyList<BuildingFootprint> built,
            IMapRegions regions = null) =>
            HotelPlacement.Evaluate(field, regions ?? AllValley, layout, At, 0f, built, null);

        [Test]
        public void WingOverAChalet_IsSpaceTaken()
        {
            // Small Straight, 1 right section: the right end cap spans x = 314–322 behind the front line.
            var chalet = new BuildingFootprint(At + new float2(322f - 300f, -8f), 0f, LodgingCatalogue.Get("chalet.small").FootprintM);
            var r = Check(Flat(), Small(HotelShape.Straight, 0, 1), new[] { chalet });
            Assert.AreEqual(HotelPlacementIssue.SpaceTaken, r.Issue);
            Assert.AreEqual(HotelPlacementIssue.None, Check(Flat(), Small(HotelShape.Straight, 0, 1), Array.Empty<BuildingFootprint>()).Issue);
        }

        [Test]
        public void ApartmentBesideAnAngledHotel_OverlappingOnlyTheLeftWing_IsSpaceTaken()
        {
            var layout = Small(HotelShape.Angled, 2, 2);
            var hotel = HotelFootprint.For(layout, At, 0f);
            var leftCap = hotel[0];
            var design = ApartmentCatalogue.Get(ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular));
            var r = ApartmentPlacement.Evaluate(Flat(), design, leftCap.Centre, 0f, hotel, null);
            Assert.AreEqual(PlacementIssue.SpaceTaken, r.Issue);

            // In front of the bend the wedge an Angled hotel's bounding box would block is free.
            var inFront = ApartmentPlacement.Evaluate(Flat(), design, At + new float2(0f, design.FootprintM.y * 0.5f + 0.5f), 0f, hotel, null);
            Assert.AreEqual(PlacementIssue.None, inFront.Issue);
        }

        [Test]
        public void NextToEachOther_IsNotRefusedForSpace()
        {
            var layout = Small(HotelShape.Straight, 0, 0); // x from 286 to 314, z from 284 to 300
            var design = ApartmentCatalogue.Get(ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular));
            var apartment = new BuildingFootprint(new float2(314f + design.FootprintM.x * 0.5f, 292f), 0f, design.FootprintM);
            Assert.AreEqual(HotelPlacementIssue.None, Check(Flat(), layout, new[] { apartment }).Issue);
        }

        [Test]
        public void ReasonPriority_ValleyBeforeSpace_SpaceBeforeSteep()
        {
            var layout = Small(HotelShape.Straight, 0, 0);
            var blocker = new[] { new BuildingFootprint(At + new float2(0f, -8f), 0f, new float2(4f, 4f)) };
            var apron = new Regions((x, z) => MapRegion.Apron);
            Assert.AreEqual(HotelPlacementIssue.OutsideValley, Check(Flat(), layout, blocker, apron).Issue);
            var steep = ApartmentPlacementTests.Field((x, z) => Floor + x * math.tan(math.radians(10f)), 301, 2f);
            Assert.AreEqual(HotelPlacementIssue.SpaceTaken, Check(steep, layout, blocker).Issue);
            Assert.AreEqual(HotelPlacementIssue.TooSteep, Check(steep, layout, Array.Empty<BuildingFootprint>()).Issue);
        }

        [Test]
        public void GameSession_BuildingFootprints_IncludeStandingHotels()
        {
            var session = BuildLodgingCommandTests.Session();
            session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, new float2(60f, 80f));
            Assert.AreEqual(3, session.Hotels.Footprints.Count);
            var all = session.BuildingFootprints();
            foreach (var f in session.Hotels.Footprints)
            {
                CollectionAssert.Contains(all, f);
            }

            var chalet = session.CheckLodging(LodgingCatalogue.Get("chalet.small"), new float2(60f, 75f), 0f);
            Assert.AreEqual(PlacementIssue.SpaceTaken, chalet.Issue, "a chalet on the entrance block");
        }
    }
}
