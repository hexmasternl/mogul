using Mogul.Simulation.Lighting;
using UnityEngine;

namespace Mogul.Presentation.Lighting
{
    /// <summary>
    /// Gives a built building its night-light class and seed (game-play-building-night-lights design D2): once, when it
    /// is spawned, every mesh renderer under it gets the packed renderer user value, which the palette and impostor
    /// shaders read. Nothing else is touched (no material instances or property blocks), so batching is unchanged.
    /// Previews, galleries and thumbnails never call this and stay at class None.
    /// </summary>
    public static class NightLightRenderers
    {
        /// <summary>Building families, so two registries' id 1 get different seeds.</summary>
        public const int ApartmentFamily = 1;
        public const int LodgingFamily = 2;
        public const int HotelFamily = 3;
        public const int VenueFamily = 4;

        /// <summary>Parking-lot lamps and bus-stop shelter lights (game-art-detail-infrastructure design D9).</summary>
        public const int ParkingLotFamily = 5;
        public const int BusStopFamily = 6;

        /// <summary>The packed user value of a built building.</summary>
        public static uint ValueOf(NightLightClass lightClass, int family, long stableId) =>
            NightLightRules.Pack(lightClass, NightLightRules.BuildingSeed(family, stableId));

        /// <summary>Sets <paramref name="userValue"/> on every mesh renderer under <paramref name="root"/>.</summary>
        public static void Apply(GameObject root, uint userValue)
        {
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.SetShaderUserValue(userValue);
            }
        }
    }
}
