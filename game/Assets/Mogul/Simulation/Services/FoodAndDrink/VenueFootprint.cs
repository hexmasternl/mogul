using Mogul.Simulation.Lifts;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.FoodAndDrink
{
    /// <summary>A venue's full footprint on the map (game-play-food-drink-catalogue-expansion design §6).</summary>
    public static class VenueFootprint
    {
        /// <summary>
        /// The full footprint of <paramref name="design"/> centred on <paramref name="centre"/> and turned by
        /// <paramref name="yawDegrees"/> (clockwise from above, as <see cref="VenuePlacement.ToWorld"/>): local +Z (the
        /// front) points along the rectangle's Z axis.
        /// </summary>
        public static OrientedRect Rect(in VenueDesign design, float2 centre, float yawDegrees)
        {
            math.sincos(math.radians(yawDegrees), out var sin, out var cos);
            var size = design.FullFootprint;
            return new OrientedRect(centre, new float2(sin, cos), size.y * 0.5f, size.x * 0.5f);
        }
    }
}
