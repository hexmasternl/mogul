using Unity.Mathematics;

namespace Mogul.Simulation.Services.FoodAndDrink
{
    /// <summary>
    /// Where and how partygoers are drawn on a venue's terrace (game-play-food-drink-catalogue-expansion design §7,
    /// task 6.3): a seeded spot on the terrace deck per visitor, and a looping dancing or drinking pose. Pure: the
    /// same visitor always stands on the same spot in the same pose, and partygoers carry no gear.
    /// </summary>
    public static class VenueTerraceSpots
    {
        public const string DancePose = "Party_Dance";
        public const string DrinkPose = "Party_Drink";

        /// <summary>Share of partygoers dancing; the rest stand with a drink.</summary>
        public const float DanceShare = 0.6f;

        /// <summary>Kept clear of the building walls and the deck edge, in metres.</summary>
        private const float Margin = 0.6f;

        /// <summary>Kept clear of the dance area's edges, in metres.</summary>
        private const float AreaMargin = 0.4f;

        /// <summary>The terrace pose of visitor <paramref name="visitorId"/>.</summary>
        public static string PoseOf(int visitorId) => Random(visitorId, 17u).NextFloat() < DanceShare ? DancePose : DrinkPose;

        /// <summary>A spot on the terrace in the venue's local frame (origin at the centre of the full footprint, front +Z).</summary>
        public static float2 LocalSpot(in VenueDesign design, int visitorId)
        {
            var rng = Random(visitorId, 1u);
            if (VenuePartyAreas.TryGet(design.Id, out var area)) // the open dance area of the model (game-art-detail-food-and-drink 5.3)
            {
                var m = AreaMargin;
                return new float2(rng.NextFloat(area.x + m, area.z - m), rng.NextFloat(area.y + m, area.w - m));
            }

            var full = design.FullFootprint * 0.5f - Margin;
            if (design.TerraceShape == VenueTerraceShape.WrapAround)
            {
                var house = design.BuildingSize * 0.5f + Margin;
                for (var i = 0; i < 32; i++)
                {
                    var p = rng.NextFloat2(-full, full);
                    if (math.abs(p.x) > house.x || math.abs(p.y) > house.y)
                    {
                        return p;
                    }
                }

                return new float2(0f, full.y); // the front of the ring
            }

            if (design.TerraceShape == VenueTerraceShape.Front)
            {
                var half = design.TerraceWidth * 0.5f - Margin;
                var front = design.FullFootprint.y * 0.5f - Margin;
                var back = design.FullFootprint.y * 0.5f - design.TerraceDepth + Margin;
                return new float2(rng.NextFloat(-half, half), rng.NextFloat(back, math.max(back, front)));
            }

            return new float2(0f, design.FullFootprint.y * 0.5f); // no terrace: by the front door
        }

        /// <summary>The spot of <see cref="LocalSpot"/> on the map for a venue at <paramref name="centre"/> turned by <paramref name="yawDegrees"/>.</summary>
        public static float2 Spot(in VenueDesign design, float2 centre, float yawDegrees, int visitorId) =>
            VenuePlacement.ToWorld(centre, yawDegrees, LocalSpot(design, visitorId));

        /// <summary>The yaw (radians, as the visitor renderer) a partygoer faces: towards the venue's centre, so the crowd faces the DJ.</summary>
        public static float FacingYaw(float2 spot, float2 centre)
        {
            var d = centre - spot;
            return math.lengthsq(d) < 1e-6f ? 0f : math.atan2(d.x, d.y);
        }

        private static Random Random(int visitorId, uint salt) =>
            new Random(math.max(1u, math.hash(new uint2((uint)visitorId, salt))));
    }
}
