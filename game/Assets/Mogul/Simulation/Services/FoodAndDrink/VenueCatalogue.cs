using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.FoodAndDrink
{
    /// <summary>
    /// The 26 food and drink designs (game-play-food-drink-catalogue-expansion design §1): 10 valley restaurants, 10
    /// valley bars and clubs, 3 mountain restaurants, 2 slopeside après-ski venues and 1 legacy design. Ids are fixed
    /// once shipped: the 11 ids of assets-restaurants-and-bars all stay, the Regular restaurant is named Gasthof zur Post,
    /// and the Après-ski dancing is legacy (it loads but is no longer built).
    /// </summary>
    public static class VenueCatalogue
    {
        public const string PizzeriaId = "venue.restaurant.pizzeria";
        public const string VillagePubId = "venue.bar.village-pub";
        public const string IglooBarId = "venue.bar.igloo";
        public const string PartyAlmId = "venue.dancing.party-alm";
        public const string SnowLoungeId = "venue.dancing.snow-lounge";
        public const string LegacyApresSkiDancingId = "venue.dancing.apres-ski";

        private static readonly VenueDesign[] Designs =
        {
            // Restaurants (valley)
            Restaurant(PizzeriaId, "Pizzeria Bella Neve", 16f, 12f, 90),
            Restaurant("venue.restaurant.bierstube", "Bierstube", 18f, 12f, 120),
            Restaurant("venue.restaurant.schnitzel-paradise", "Schnitzel Paradise", 20f, 14f, 120),
            Restaurant("venue.restaurant.kaesestube", "Käsestube", 14f, 10f, 60),
            Restaurant("venue.restaurant.burger-shack", "Burger Shack", 12f, 10f, 60),
            Restaurant("venue.restaurant.regular", "Gasthof zur Post", 16f, 12f, 80),
            Restaurant("venue.restaurant.steakhouse", "Steakhouse Grill", 18f, 14f, 90),
            Restaurant("venue.restaurant.noodle-bar", "Asia Noodle Bar", 12f, 10f, 50),
            Restaurant("venue.restaurant.gourmet-edelweiss", "Gourmet Restaurant \"Edelweiss\"", 16f, 12f, 40),
            Restaurant("venue.restaurant.creperie", "Crêperie & Café", 10f, 8f, 40),

            // Bars & clubs (valley)
            Bar(VillagePubId, VenueKind.Bar, "Village Pub", 10f, 8f, 40),
            Bar("venue.bar.lounge", VenueKind.Bar, "Lounge Bar", 12f, 10f, 50),
            Bar("venue.bar.apres-ski", VenueKind.Bar, "Après-ski Bar", 14f, 10f, 80),
            Bar("venue.bar.schnapps-huette", VenueKind.Bar, "Schnapps Hütte", 6f, 5f, 20),
            Bar("venue.bar.vinothek", VenueKind.Bar, "Wine Bar \"Vinothek\"", 12f, 8f, 40),
            Bar("venue.bar.irish-pub", VenueKind.Bar, "Irish Pub", 14f, 10f, 70),
            Bar(IglooBarId, VenueKind.Bar, "Igloo Bar", 12f, 12f, 40),
            Bar("venue.bar.karaoke", VenueKind.Bar, "Karaoke Bar", 12f, 10f, 60),
            Bar("venue.dancing.disco", VenueKind.Dancing, "Disco", 18f, 14f, 200),
            Bar("venue.dancing.nightclub", VenueKind.Dancing, "Nightclub", 24f, 18f, 400),

            // Mountain
            Mountain("venue.restaurant.alpine-hut", VenueKind.Restaurant, "Alpine hut", 12f, 10f, 12f, 8f, 40, 60, false),
            Mountain("venue.restaurant.panorama", VenueKind.Restaurant, "Panorama restaurant", 20f, 14f, 20f, 10f, 120, 120, false),
            Mountain("venue.restaurant.mountain-lodge", VenueKind.Restaurant, "Mountain lodge", 28f, 16f, 28f, 12f, 200, 200, false),
            Slopeside(PartyAlmId, "Mountain Party Alm", 24f, 16f, 8f, 160, 400),
            Slopeside(SnowLoungeId, "Snow Lounge", 20f, 14f, 6f, 120, 300),

            // Legacy
            Mountain(LegacyApresSkiDancingId, VenueKind.Dancing, "Après-ski dancing", 16f, 12f, 24f, 14f, 150, 250, true),
        };

        /// <summary>All designs in catalogue order, legacy designs included.</summary>
        public static IReadOnlyList<VenueDesign> All => Designs;

        /// <summary>The designs the build tool offers, in catalogue order.</summary>
        public static IEnumerable<VenueDesign> Buildable
        {
            get
            {
                foreach (var d in Designs)
                {
                    if (d.IsBuildable)
                    {
                        yield return d;
                    }
                }
            }
        }

        /// <summary>The buildable designs of one build group, in catalogue order.</summary>
        public static IEnumerable<VenueDesign> InGroup(VenueBuildGroup group)
        {
            foreach (var d in Designs)
            {
                if (d.IsBuildable && d.BuildGroup == group)
                {
                    yield return d;
                }
            }
        }

        /// <summary>The design with this id; throws for an unknown id.</summary>
        public static VenueDesign Get(string id)
        {
            if (TryGet(id, out var design))
            {
                return design;
            }

            throw new ArgumentException($"Unknown venue design '{id}'.", nameof(id));
        }

        public static bool TryGet(string id, out VenueDesign design)
        {
            foreach (var d in Designs)
            {
                if (d.Id == id)
                {
                    design = d;
                    return true;
                }
            }

            design = default;
            return false;
        }

        private static VenueDesign Restaurant(string id, string name, float width, float depth, int indoor) =>
            new VenueDesign(id, VenueKind.Restaurant, VenuePlacementClass.Valley, VenueBuildGroup.Restaurants, false, name,
                new float2(width, depth), VenueTerraceShape.None, 0f, 0f, indoor, 0);

        private static VenueDesign Bar(string id, VenueKind kind, string name, float width, float depth, int indoor) =>
            new VenueDesign(id, kind, VenuePlacementClass.Valley, VenueBuildGroup.BarsAndClubs, false, name,
                new float2(width, depth), VenueTerraceShape.None, 0f, 0f, indoor, 0);

        private static VenueDesign Mountain(string id, VenueKind kind, string name, float width, float depth,
            float terraceWidth, float terraceDepth, int indoor, int terrace, bool legacy) =>
            new VenueDesign(id, kind, VenuePlacementClass.Mountain, VenueBuildGroup.Mountain, legacy, name,
                new float2(width, depth), VenueTerraceShape.Front, terraceWidth, terraceDepth, indoor, terrace);

        private static VenueDesign Slopeside(string id, string name, float width, float depth, float ring, int indoor, int terrace) =>
            new VenueDesign(id, VenueKind.Dancing, VenuePlacementClass.Slopeside, VenueBuildGroup.Mountain, false, name,
                new float2(width, depth), VenueTerraceShape.WrapAround, ring, ring, indoor, terrace);
    }
}
