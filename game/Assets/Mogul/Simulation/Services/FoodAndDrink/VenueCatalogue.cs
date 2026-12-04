using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.FoodAndDrink
{
    /// <summary>
    /// The 11 food and drink designs (assets-restaurants-and-bars design §1): 5 restaurants, 3 bars, 3 dancings.
    /// Ids are fixed once shipped; seat counts are provisional.
    /// </summary>
    public static class VenueCatalogue
    {
        private static readonly VenueDesign[] Designs =
        {
            Valley("venue.restaurant.schnitzel-paradise", VenueKind.Restaurant, "Schnitzel paradise", 20f, 14f, 120),
            Valley("venue.restaurant.regular", VenueKind.Restaurant, "Regular restaurant", 16f, 12f, 80),
            Mountain("venue.restaurant.alpine-hut", VenueKind.Restaurant, "Alpine hut", 12f, 10f, 12f, 8f, 40, 60),
            Mountain("venue.restaurant.panorama", VenueKind.Restaurant, "Panorama restaurant", 20f, 14f, 20f, 10f, 120, 120),
            Mountain("venue.restaurant.mountain-lodge", VenueKind.Restaurant, "Mountain lodge", 28f, 16f, 28f, 12f, 200, 200),
            Valley("venue.bar.village-pub", VenueKind.Bar, "Village pub", 10f, 8f, 40),
            Valley("venue.bar.lounge", VenueKind.Bar, "Lounge bar", 12f, 10f, 50),
            Valley("venue.bar.apres-ski", VenueKind.Bar, "Après-ski bar", 14f, 10f, 80),
            Valley("venue.dancing.disco", VenueKind.Dancing, "Disco", 18f, 14f, 200),
            Valley("venue.dancing.nightclub", VenueKind.Dancing, "Nightclub", 24f, 18f, 400),
            Mountain("venue.dancing.apres-ski", VenueKind.Dancing, "Après-ski dancing", 16f, 12f, 24f, 14f, 150, 250),
        };

        /// <summary>All designs in catalogue order.</summary>
        public static IReadOnlyList<VenueDesign> All => Designs;

        /// <summary>The design with this id; throws for an unknown id.</summary>
        public static VenueDesign Get(string id)
        {
            foreach (var d in Designs)
            {
                if (d.Id == id)
                {
                    return d;
                }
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

        private static VenueDesign Valley(string id, VenueKind kind, string name, float width, float depth, int indoor) =>
            new VenueDesign(id, kind, VenuePlacementClass.Valley, name, new float2(width, depth), 0f, 0f, indoor, 0);

        private static VenueDesign Mountain(string id, VenueKind kind, string name, float width, float depth,
            float terraceWidth, float terraceDepth, int indoor, int terrace) =>
            new VenueDesign(id, kind, VenuePlacementClass.Mountain, name, new float2(width, depth), terraceWidth, terraceDepth, indoor, terrace);
    }
}
