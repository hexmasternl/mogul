using System.Linq;
using Mogul.Simulation.Services.FoodAndDrink;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services.FoodAndDrink
{
    /// <summary>The food-and-drink-catalogue spec (assets-restaurants-and-bars task 1.2).</summary>
    public sealed class VenueCatalogueTests
    {
        private static readonly string[] PinnedIds =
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
        public void Catalogue_HasElevenDesigns_FiveRestaurantsThreeBarsThreeDancings()
        {
            Assert.AreEqual(11, VenueCatalogue.All.Count);
            Assert.AreEqual(5, VenueCatalogue.All.Count(d => d.Kind == VenueKind.Restaurant));
            Assert.AreEqual(3, VenueCatalogue.All.Count(d => d.Kind == VenueKind.Bar));
            Assert.AreEqual(3, VenueCatalogue.All.Count(d => d.Kind == VenueKind.Dancing));
        }

        [Test]
        public void Ids_AreUniqueAndPinned()
        {
            var ids = VenueCatalogue.All.Select(d => d.Id).ToArray();
            CollectionAssert.AllItemsAreUnique(ids);
            CollectionAssert.AreEquivalent(PinnedIds, ids);
            foreach (var id in PinnedIds)
            {
                Assert.AreEqual(id, VenueCatalogue.Get(id).Id);
                StringAssert.StartsWith($"venue.{VenueCatalogue.Get(id).Kind.ToString().ToLowerInvariant()}.", id);
            }
        }

        [Test]
        public void MountainDesigns_AreExactlyHutPanoramaLodgeAndApresSkiDancing()
        {
            var mountain = VenueCatalogue.All.Where(d => d.PlacementClass == VenuePlacementClass.Mountain).Select(d => d.Id);
            CollectionAssert.AreEquivalent(
                new[] { "venue.restaurant.alpine-hut", "venue.restaurant.panorama", "venue.restaurant.mountain-lodge", "venue.dancing.apres-ski" },
                mountain);
            Assert.IsTrue(VenueCatalogue.All.Where(d => d.Kind == VenueKind.Bar).All(d => d.PlacementClass == VenuePlacementClass.Valley));
        }

        [Test]
        public void MountainDesigns_HaveATerraceWithPlaces()
        {
            foreach (var d in VenueCatalogue.All.Where(d => d.PlacementClass == VenuePlacementClass.Mountain))
            {
                Assert.IsTrue(d.HasTerrace, d.Id);
                Assert.Greater(d.TerracePlaces, 0, d.Id);
                Assert.Greater(d.FullFootprint.y, d.BuildingSize.y, d.Id);
            }
        }

        [Test]
        public void DesignsWithoutTerrace_HaveNoTerracePlaces()
        {
            foreach (var d in VenueCatalogue.All.Where(d => !d.HasTerrace))
            {
                Assert.AreEqual(0, d.TerracePlaces, d.Id);
                Assert.AreEqual(0f, d.TerraceWidth, d.Id);
                Assert.AreEqual(d.BuildingSize, d.FullFootprint, d.Id);
            }
        }

        [Test]
        public void FullFootprint_CoversBuildingAndTerrace_TerraceAtFront()
        {
            foreach (var d in VenueCatalogue.All)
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
                Assert.AreEqual(d.BuildingCentre.y + d.BuildingSize.y * 0.5f, d.TerraceCentre.y - d.TerraceDepth * 0.5f, 1e-4f,
                    d.Id + " terrace against the building");
                Assert.AreEqual(math.max(d.BuildingSize.x, d.TerraceWidth), d.FullFootprint.x, d.Id);
            }

            var dancing = VenueCatalogue.Get("venue.dancing.apres-ski");
            Assert.Greater(dancing.TerraceWidth, dancing.BuildingSize.x, "the Après-ski dancing's terrace is wider than its building");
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
