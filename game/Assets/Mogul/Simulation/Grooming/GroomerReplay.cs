using Mogul.Simulation.Slopes;
using Unity.Mathematics;

namespace Mogul.Simulation.Grooming
{
    /// <summary>
    /// Where a groomer is at a moment of its night run (groomer-visuals "Groomers drive their night run"): straight from
    /// its forecourt spot to the slope's start zone, along the slope's centre line to its end zone, on to the next slope
    /// and straight back home. Pure: positions follow only from the planned legs and the time, so drawing can
    /// interpolate between simulation steps.
    /// </summary>
    public static class GroomerReplay
    {
        /// <summary>
        /// The groomer's map position and heading (degrees clockwise from +Z) at <paramref name="seconds"/>; false while
        /// it stands on its parking spot (before it leaves, after it is home, or with no slope tonight).
        /// </summary>
        public static bool PoseAt(GroomerRoute route, double seconds, SlopeNetwork network, out float2 position, out float headingDegrees)
        {
            position = route.Groomer.Home;
            headingDegrees = 0f;
            if (route.Legs.Count == 0 || seconds < route.Legs[0].DepartSeconds || seconds >= route.HomeAtSeconds)
            {
                return false;
            }

            position = PositionAt(route, seconds, network);
            var ahead = PositionAt(route, seconds + 2.0, network);
            var behind = PositionAt(route, seconds - 2.0, network);
            var dir = math.lengthsq(ahead - position) > 1e-6f ? ahead - position : position - behind;
            headingDegrees = math.lengthsq(dir) > 1e-8f ? math.degrees(math.atan2(dir.x, dir.y)) : 0f;
            return true;
        }

        /// <summary>The map position at <paramref name="seconds"/>, clamped to the run.</summary>
        public static float2 PositionAt(GroomerRoute route, double seconds, SlopeNetwork network)
        {
            if (route.Legs.Count == 0 || seconds <= route.Legs[0].DepartSeconds)
            {
                return route.Groomer.Home;
            }

            foreach (var leg in route.Legs)
            {
                if (seconds < leg.ArriveSeconds)
                {
                    return Lerp(leg.From, leg.Start, leg.DepartSeconds, leg.ArriveSeconds, seconds);
                }

                if (seconds < leg.GroomEndSeconds)
                {
                    var slope = network?.FindSlope(leg.SlopeId);
                    var f = Fraction(leg.ArriveSeconds, leg.GroomEndSeconds, seconds);
                    return slope != null ? slope.Profile.PointAt(f * slope.Length) : math.lerp(leg.Start, leg.End, f);
                }
            }

            var last = route.Legs[route.Legs.Count - 1];
            return Lerp(last.End, route.Groomer.Home, route.ReturnStartSeconds, route.HomeAtSeconds, seconds);
        }

        private static float2 Lerp(float2 a, float2 b, double from, double to, double t) => math.lerp(a, b, Fraction(from, to, t));

        private static float Fraction(double from, double to, double t) => to > from ? (float)math.clamp((t - from) / (to - from), 0.0, 1.0) : 1f;
    }
}
