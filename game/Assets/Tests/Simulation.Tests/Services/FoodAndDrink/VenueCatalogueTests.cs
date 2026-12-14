using System.Linq;
using Mogul.Simulation.Services.FoodAndDrink;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services.FoodAndDrink
{
    /// <summary>The food-and-drink-catalogue spec (game-play-food-drink-catalogue-expansion task 1.1).</summary>
    public sealed class VenueCatalogueTests
    {
        /// <summary>The 11 ids of the previous game version (assets-restaurants-and-bars); they must keep resolving.</summary>
        private static readonly string[] PreviousIds =
        {
            "venue.restaurant.schnitzel-paradise",
            "venue.restaurant.regular",
            "venue.restaurant.alpine-hut",
            "venue.restaurant.panorama",
            "venue.restaurant.mountain-lodge",
            "venue.bar.village-pub",
            "venue.bar.lounge",
            "venue.bar.apres-ski",
            "venue.dancing.disco",
            "venue.dancing.nightclub",
            "venue.dancing.apres-ski",
        };

        [Test]
        public void Catalogue_HasTwentySixDesigns_TwentyFiveBuildable()
        {
            Assert.AreEqual(26, VenueCatalogue.All.Count);
            Assert.AreEqual(25, VenueCatalogue.Buildable.Count());
            Assert.AreEqual(1, VenueCatalogue.All.Count(d => d.IsLegacy));
            Assert.IsTrue(VenueCatalogue.Get(VenueCatalogue.LegacyApresSkiDancingId).IsLegacy);
        }

        [Test]
        public void PreviousIds_StillResolve_RegularIsGasthofZurPost()
        {
            foreach (var id in PreviousIds)
            {
                Assert.IsTrue(VenueCatalogue.TryGet(id, out var d), id);
                Assert.AreEqual(id, d.Id);
            }

            Assert.AreEqual("Gasthof zur Post", VenueCatalogue.Get("venue.restaurant.regular").Name);
        }

        [Test]
        public void Ids_AreUniqueAndFollowTheKind()
        {
            var ids = VenueCatalogue.All.Select(d => d.Id).ToArray();
            CollectionAssert.AllItemsAreUnique(ids);
            foreach (var d in VenueCatalogue.All)
            {
                StringAssert.StartsWith($"venue.{d.Kind.ToString().ToLowerInvariant()}.", d.Id);
            }
        }

        [Test]
        public void BuildGroups_AreTenTenAndFive()
        {
            Assert.AreEqual(10, VenueCatalogue.InGroup(VenueBuildGroup.Restaurants).Count());
            Assert.AreEqual(10, VenueCatalogue.InGroup(VenueBuildGroup.BarsAndClubs).Count());
            Assert.AreEqual(5, VenueCatalogue.InGroup(VenueBuildGroup.Mountain).Count());
            Assert.IsTrue(VenueCatalogue.Buildable.All(d => d.BuildGroup != VenueBuildGroup.None));
            Assert.AreEqual(VenueBuildGroup.None, VenueCatalogue.Get(VenueCatalogue.LegacyApresSkiDancingId).BuildGroup);
            Assert.IsTrue(VenueCatalogue.InGroup(VenueBuildGroup.Restaurants).All(d => d.Kind == VenueKind.Restaurant));
            Assert.AreEqual(8, VenueCatalogue.InGroup(VenueBuildGroup.BarsAndClubs).Count(d => d.Kind == VenueKind.Bar));
            Assert.AreEqual(2, VenueCatalogue.InGroup(VenueBuildGroup.BarsAndClubs).Count(d => d.Kind == VenueKind.Dancing));
        }

        [Test]
        public void PlacementClasses_AreAsSpecified()
        {
            CollectionAssert.AreEquivalent(
                new[] { "venue.restaurant.alpine-hut", "venue.restaurant.panorama", "venue.restaurant.mountain-lodge", "venue.dancing.apres-ski" },
                VenueCatalogue.All.Where(d => d.PlacementClass == VenuePlacementClass.Mountain).Select(d => d.Id));
            CollectionAssert.AreEquivalent(
                new[] { VenueCatalogue.PartyAlmId, VenueCatalogue.SnowLoungeId },
                VenueCatalogue.All.Where(d => d.PlacementClass == VenuePlacementClass.Slopeside).Select(d => d.Id));
            var bars = VenueCatalogue.All.Where(d => d.Kind == VenueKind.Bar).ToArray();
            Assert.AreEqual(8, bars.Length);
            Assert.IsTrue(bars.All(d => d.PlacementClass == VenuePlacementClass.Valley));
            Assert.AreEqual(VenueKind.Dancing, VenueCatalogue.Get(VenueCatalogue.PartyAlmId).Kind);
        }

        [Test]
        public void MountainDesigns_HaveAFrontTerraceWithPlaces()
        {
            foreach (var d in VenueCatalogue.All.Where(d => d.PlacementClass == VenuePlacementClass.Mountain))
            {
                Assert.AreEqual(VenueTerraceShape.Front, d.TerraceShape, d.Id);
                Assert.Greater(d.TerracePlaces, 0, d.Id);
                Assert.Greater(d.FullFootprint.y, d.BuildingSize.y, d.Id);
            }
        }

        [Test]
        public void SlopesideDesigns_HaveAWrapAroundTerrace_BuildingPlusTwiceTheRing()
        {
            foreach (var d in VenueCatalogue.All.Where(d => d.PlacementClass == VenuePlacementClass.Slopeside))
            {
                Assert.AreEqual(VenueTerraceShape.WrapAround, d.TerraceShape, d.Id);
                Assert.Greater(d.TerraceRingWidth, 0f, d.Id);
                Assert.AreEqual(d.BuildingSize + 2f * d.TerraceRingWidth, d.FullFootprint, d.Id);
                Assert.AreEqual(float2.zero, d.BuildingCentre, d.Id);
                Assert.IsTrue(d.IsOnTerrace(new float2(0f, d.FullFootprint.y * 0.5f - 0.5f)), d.Id + " front ring");
                Assert.IsTrue(d.IsOnTerrace(new float2(-d.FullFootprint.x * 0.5f + 0.5f, 0f)), d.Id + " side ring");
                Assert.IsFalse(d.IsOnTerrace(float2.zero), d.Id + " building");
            }

            var alm = VenueCatalogue.Get(VenueCatalogue.PartyAlmId);
            Assert.AreEqual(new float2(40f, 32f), alm.FullFootprint);
            Assert.AreEqual(new float2(32f, 26f), VenueCatalogue.Get(VenueCatalogue.SnowLoungeId).FullFootprint);
        }

        [Test]
        public void TerracePlaces_FollowTheTerrace()
        {
            foreach (var d in VenueCatalogue.All)
            {
                if (!d.HasTerrace)
                {
                    Assert.AreEqual(0, d.TerracePlaces, d.Id);
                    Assert.AreEqual(0f, d.TerraceWidth, d.Id);
                    Assert.AreEqual(d.BuildingSize, d.FullFootprint, d.Id);
                }

                if (d.PlacementClass != VenuePlacementClass.Valley)
                {
                    Assert.Greater(d.TerracePlaces, 0, d.Id);
                }

                Assert.AreEqual(d.IndoorPlaces + d.TerracePlaces, d.Capacity, d.Id);
            }
        }

        [Test]
        public void SlopesideTerraces_AreLargerThanAnyMountainTerrace()
        {
            var mostMountain = VenueCatalogue.All.Where(d => d.PlacementClass == VenuePlacementClass.Mountain).Max(d => d.TerracePlaces);
            foreach (var d in VenueCatalogue.All.Where(d => d.PlacementClass == VenuePlacementClass.Slopeside))
            {
                Assert.Greater(d.TerracePlaces, mostMountain, d.Id);
            }

            Assert.Greater(VenueCatalogue.Get(VenueCatalogue.SnowLoungeId).TerracePlaces,
                VenueCatalogue.Get("venue.restaurant.mountain-lodge").TerracePlaces);
        }

        [Test]
        public void FrontTerrace_FullFootprint_CoversBuildingAndTerrace_TerraceAtFront()
        {
            foreach (var d in VenueCatalogue.All.Where(d => d.TerraceShape != VenueTerraceShape.WrapAround))
            {
                var half = d.FullFootprint * 0.5f;
                AssertInside(d.BuildingCentre, d.BuildingSize, half, d.Id + " building");
                Assert.AreEqual(-half.y, d.BuildingCentre.y - d.BuildingSize.y * 0.5f, 1e-4f, d.Id + " building at the back");
                if (!d.HasTerrace)
                {
                    continue;
                }

                AssertInside(d.TerraceCentre, d.TerraceSize, half, d.Id + " terrace");
                Assert.Greater(d.TerraceCentre.y, d.BuildingCentre.y, d.Id + " terrace in front (+Z)");
                Assert.AreEqual(half.y, d.TerraceCentre.y + d.TerraceDepth * 0.5f, 1e-4f, d.Id + " terrace at the front edge");
                Assert.AreEqual(math.max(d.BuildingSize.x, d.TerraceWidth), d.FullFootprint.x, d.Id);
            }
        }

        [Test]
        public void Lodge_MatchesTheDesignTable()
        {
            var d = VenueCatalogue.Get("venue.restaurant.mountain-lodge");
            Assert.AreEqual(new float2(28f, 16f), d.BuildingSize);
            Assert.AreEqual(new float2(28f, 12f), d.TerraceSize);
            Assert.AreEqual(new float2(28f, 28f), d.FullFootprint);
            Assert.AreEqual(200, d.IndoorPlaces);
            Assert.AreEqual(200, d.TerracePlaces);
        }

        private static void AssertInside(float2 centre, float2 size, float2 half, string what)
        {
            Assert.GreaterOrEqual(centre.x - size.x * 0.5f, -half.x - 1e-4f, what);
            Assert.LessOrEqual(centre.x + size.x * 0.5f, half.x + 1e-4f, what);
            Assert.GreaterOrEqual(centre.y - size.y * 0.5f, -half.y - 1e-4f, what);
            Assert.LessOrEqual(centre.y + size.y * 0.5f, half.y + 1e-4f, what);
        }
    }
}
