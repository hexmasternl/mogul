using Unity.Mathematics;

namespace Mogul.Simulation.Snow
{
    /// <summary>
    /// The natural snow depth at a height (map-overlays spec "Snow depth overlay", game-ui-map-overlays design §4): linear
    /// between the Valley depth at village height and the Top depth at Top height, clamped to that range. The depths are
    /// the weather's (<see cref="Mogul.Simulation.Weather.SnowDepths"/>), which already include new snow. #42's slope snow
    /// base, once it lands, should reuse this rule.
    /// </summary>
    public static class SnowDepthAtHeight
    {
        /// <summary>Upper bounds (cm, exclusive) of the bands Thin, Fair, Good and Deep; Very deep is 150 cm or more.</summary>
        public static readonly float[] BandLimits = { 30f, 60f, 100f, 150f };

        public const float ThinCm = 30f;

        public static float Depth(float height, float valleyHeight, float valleyCm, float topHeight, float topCm)
        {
            if (math.abs(topHeight - valleyHeight) < 1e-3f)
            {
                return valleyCm;
            }

            var t = math.saturate((height - valleyHeight) / (topHeight - valleyHeight));
            return math.lerp(valleyCm, topCm, t);
        }

        /// <summary>0 Thin (under 30 cm), 1 30–60, 2 60–100, 3 100–150, 4 150 cm or more.</summary>
        public static int BandOf(float cm)
        {
            for (var i = 0; i < BandLimits.Length; i++)
            {
                if (cm < BandLimits[i])
                {
                    return i;
                }
            }

            return BandLimits.Length;
        }

        /// <summary>Whole centimetres as a label shows them ("22 cm").</summary>
        public static int WholeCm(float cm) => (int)math.round(math.max(0f, cm));

        public static bool IsThin(float cm) => WholeCm(cm) < ThinCm;
    }
}
