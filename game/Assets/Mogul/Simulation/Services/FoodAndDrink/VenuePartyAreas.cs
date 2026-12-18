using Unity.Mathematics;

namespace Mogul.Simulation.Services.FoodAndDrink
{
    /// <summary>
    /// The open dance areas of the party venues (game-art-detail-food-and-drink design 6), in the venue's local frame
    /// (origin at the full footprint centre, front +Z): the PartyArea_0 empties of the Blender models, mirrored here
    /// because the simulation cannot read models. VenuePrefabTests checks the two stay equal.
    /// </summary>
    public static class VenuePartyAreas
    {
        /// <summary>The dance area of <paramref name="designId"/> as (min x, min z, max x, max z); false for venues without one.</summary>
        public static bool TryGet(string designId, out float4 area)
        {
            switch (designId)
            {
                case VenueCatalogue.PartyAlmId:
                    area = new float4(-7.5f, 8.6f, 7.5f, 12.2f);
                    return true;
                case VenueCatalogue.SnowLoungeId:
                    area = new float4(-6f, 7.8f, 6f, 10f);
                    return true;
                case VenueCatalogue.LegacyApresSkiDancingId:
                    area = new float4(-10.6f, 9.8f, -5.4f, 12.7f);
                    return true;
                default:
                    area = default;
                    return false;
            }
        }
    }
}
