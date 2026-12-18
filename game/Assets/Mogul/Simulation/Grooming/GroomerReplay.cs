using Mogul.Simulation.Slopes;
using Unity.Mathematics;

namespace Mogul.Simulation.Grooming
{
    /// <summary>
    /// Where a groomer is at a moment of its night run (groomer-visuals "Groomers drive their night run"): straight from
    /// its forecourt spot to the slope's start zone, along the slope's centre line to its end zone, on to the next slope
    /// and straight back home. A groomer sharing a slope drives the centre of its own lane, parallel to the centre line
    /// (game-play-grooming-order design D6). Pure: positions follow only from the planned legs and the time, so drawing
    /// can interpolate between simulation steps.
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

            for (var i = 0; i < route.Legs.Count; i++)
            {
                var leg = route.Legs[i];
                if (seconds < leg.ArriveSeconds)
                {
                    var from = i > 0 && route.Legs[i - 1].Shared ? AlongLane(route.Legs[i - 1], 1f, network) : leg.From;
                    var to = leg.Shared ? AlongLane(leg, 0f, network) : leg.Start;
                    return Lerp(from, to, leg.DepartSeconds, leg.ArriveSeconds, seconds);
                }

                if (seconds < leg.GroomEndSeconds)
                {
                    return AlongLane(leg, Fraction(leg.ArriveSeconds, leg.GroomEndSeconds, seconds), network);
                }
            }

            var last = route.Legs[route.Legs.Count - 1];
            var lastEnd = last.Shared ? AlongLane(last, 1f, network) : last.End;
            return Lerp(lastEnd, route.Groomer.Home, route.ReturnStartSeconds, route.HomeAtSeconds, seconds);
        }

        /// <summary>
        /// The point a fraction <paramref name="f"/> along the leg's lane: on the centre line when alone, else offset to
        /// the right of the direction of travel by ((lane + 0.5) / laneCount − 0.5) × the slope's width.
        /// </summary>
        public static float2 AlongLane(GroomingLeg leg, float f, SlopeNetwork network)
        {
            var slope = network?.FindSlope(leg.SlopeId);
            float2 centre, ahead;
            if (slope != null)
            {
                var s = f * slope.Length;
                centre = slope.Profile.PointAt(s);
                var a = slope.Profile.PointAt(math.min(slope.Length, s + 1f));
                var b = slope.Profile.PointAt(math.max(0f, s - 1f));
                ahead = a - b;
            }
            else
            {
                centre = math.lerp(leg.Start, leg.End, f);
                ahead = leg.End - leg.Start;
            }

            if (!leg.Shared || math.lengthsq(ahead) < 1e-8f)
            {
                return centre;
            }

            var width = slope?.Width ?? 0f;
            var offset = ((leg.Lane + 0.5f) / leg.LaneCount - 0.5f) * width;
            var dir = math.normalize(ahead);
            return centre + new float2(dir.y, -dir.x) * offset;
        }

        private static float2 Lerp(float2 a, float2 b, double from, double to, double t) => math.lerp(a, b, Fraction(from, to, t));

        private static float Fraction(double from, double to, double t) => to > from ? (float)math.clamp((t - from) / (to - from), 0.0, 1.0) : 1f;
    }
}
