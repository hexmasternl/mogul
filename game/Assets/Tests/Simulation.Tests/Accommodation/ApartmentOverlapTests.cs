using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The apartment-placement delta of game-play-build-appartments: no overlap, trees under the footprint.</summary>
    public sealed class ApartmentOverlapTests
    {
        private static readonly float2 Centre = new float2(60f, 60f);

        private static HeightField Flat() => ApartmentPlacementTests.Field((x, z) => 1500f, 121);

        private static ApartmentDesign Design(ApartmentSize size) => ApartmentCatalogue.Get(size, ApartmentVariant.Regular);

        private static List<BuildingFootprint> Built(ApartmentDesign design, float2 centre, float yaw = 0f) =>
            new List<BuildingFootprint> { new BuildingFootprint(centre, yaw, design.FootprintM) };

        [Test]
        public void SameSpotTwice_IsSpaceTaken()
        {
            var small = Design(ApartmentSize.Small);
            var r = ApartmentPlacement.Evaluate(Flat(), small, Centre, 0f, Built(small, Centre), null);
            Assert.AreEqual(PlacementIssue.SpaceTaken, r.Issue);
            Assert.IsFalse(r.IsValid);
        }

        [Test]
        public void Rotated45_CornerOneMetreIn_IsSpaceTaken_HalfAMetreOut_IsValid()
        {
            var medium = Design(ApartmentSize.Medium);
            var h = medium.FootprintM * 0.5f;
            var reach = (h.x + h.y) / math.sqrt(2f); // how far the rotated footprint reaches along X
            var into = new float2(Centre.x + h.x - 1f + reach, Centre.y);
            var apart = new float2(Centre.x + h.x + 0.5f + reach, Centre.y);
            var built = Built(medium, Centre);

            Assert.AreEqual(PlacementIssue.SpaceTaken, ApartmentPlacement.Evaluate(Flat(), medium, into, 45f, built, null).Issue);
            Assert.AreEqual(PlacementIssue.None, ApartmentPlacement.Evaluate(Flat(), medium, apart, 45f, built, null).Issue);
        }

        [Test]
        public void SideBySide_HalfAMetreApart_IsValid_AndTouchingEdgesDoNotOverlap()
        {
            var small = Design(ApartmentSize.Small);
            var built = Built(small, Centre);
            var gap = new float2(Centre.x + small.FootprintM.x + 0.5f, Centre.y);
            var touching = new float2(Centre.x + small.FootprintM.x, Centre.y);
            var into = new float2(Centre.x + small.FootprintM.x - 0.1f, Centre.y);

            Assert.AreEqual(PlacementIssue.None, ApartmentPlacement.Evaluate(Flat(), small, gap, 0f, built, null).Issue);
            Assert.AreEqual(PlacementIssue.None, ApartmentPlacement.Evaluate(Flat(), small, touching, 0f, built, null).Issue);
            Assert.AreEqual(PlacementIssue.SpaceTaken, ApartmentPlacement.Evaluate(Flat(), small, into, 0f, built, null).Issue);
        }

        [Test]
        public void ThreeTreesInside_OneJustOutside_ListsTheThree()
        {
            var small = Design(ApartmentSize.Small);
            var h = small.FootprintM * 0.5f;
            var trees = new TreeGridIndex(new[]
            {
                new float2(5f, 5f), // far away
                Centre,
                Centre + new float2(h.x - 0.2f, h.y - 0.2f),
                Centre + new float2(-h.x + 0.2f, 0f),
                Centre + new float2(h.x + 0.1f, 0f), // just outside
            });

            var r = ApartmentPlacement.Evaluate(Flat(), small, Centre, 0f, null, trees);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, r.Trees);
        }

        [Test]
        public void TreesFollowTheRotation()
        {
            var large = Design(ApartmentSize.Large);
            var h = large.FootprintM * 0.5f; // wider (X) than deep (Z)
            var alongX = Centre + new float2(h.x - 0.5f, 0f);
            var trees = new TreeGridIndex(new[] { alongX });

            Assert.AreEqual(1, ApartmentPlacement.Evaluate(Flat(), large, Centre, 0f, null, trees).Trees.Length);
            Assert.AreEqual(0, ApartmentPlacement.Evaluate(Flat(), large, Centre, 90f, null, trees).Trees.Length);
        }

        [Test]
        public void RemovedTrees_AreNotListed()
        {
            var small = Design(ApartmentSize.Small);
            var trees = new TreeGridIndex(new[] { Centre, Centre + new float2(1f, 0f) });
            var r = ApartmentPlacement.Evaluate(Flat(), small, Centre, 0f, null, trees, new HashSet<int> { 0 });
            CollectionAssert.AreEqual(new[] { 1 }, r.Trees);
        }

        [Test]
        public void SlopeReasons_ComeBeforeSpaceTaken()
        {
            var small = Design(ApartmentSize.Small);
            var steep = ApartmentPlacementTests.Field((x, z) => 1400f + x * math.tan(math.radians(20f)), 121);
            var built = Built(small, Centre);
            Assert.AreEqual(PlacementIssue.TooSteep, ApartmentPlacement.Evaluate(steep, small, Centre, 0f, built, null).Issue);

            var uneven = ApartmentPlacementTests.Field((x, z) => 1400f + x * math.tan(math.radians(13f)), 121);
            var large = Design(ApartmentSize.Large);
            Assert.AreEqual(PlacementIssue.TooUneven,
                ApartmentPlacement.Evaluate(uneven, large, Centre, 0f, Built(large, Centre), null).Issue);

            var edge = new float2(1f, 60f);
            Assert.AreEqual(PlacementIssue.OutsideMap, ApartmentPlacement.Evaluate(Flat(), small, edge, 0f, Built(small, edge), null).Issue);
        }

        [Test]
        public void OldOverload_ListsNoTrees_AndIgnoresOverlap()
        {
            var r = ApartmentPlacement.Evaluate(Flat(), Design(ApartmentSize.Small), Centre, 0f);
            Assert.AreEqual(PlacementIssue.None, r.Issue);
            Assert.AreEqual(0, r.Trees.Length);
        }
    }
}
