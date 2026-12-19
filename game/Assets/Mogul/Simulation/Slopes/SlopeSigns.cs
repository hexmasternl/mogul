using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>One layered board of a direction sign: a slope's number, colour and the arrow along its first leg.</summary>
    public readonly struct SlopeSignBoard
    {
        public SlopeSignBoard(int slopeId, int number, PisteColour colour, int arrow)
        {
            SlopeId = slopeId;
            Number = number;
            Colour = colour;
            Arrow = arrow;
        }

        public int SlopeId { get; }

        /// <summary>The number the game uses for the slope ("Slope &lt;number&gt;").</summary>
        public int Number { get; }

        public PisteColour Colour { get; }

        /// <summary>The arrow in eighths of a turn clockwise from straight ahead (0 up, 2 right, 4 down, 6 left).</summary>
        public int Arrow { get; }
    }

    /// <summary>A direction-sign post at a slope start with its boards, top board first.</summary>
    public sealed class SlopeSign
    {
        public float2 Position;
        public float Altitude;

        /// <summary>The way the boards face: towards the skier arriving at the start (against the first slope's way).</summary>
        public float2 Facing;

        /// <summary>The start zone the slopes leave from.</summary>
        public int StartZoneId;

        public readonly List<SlopeSignBoard> Boards = new List<SlopeSignBoard>();
    }

    /// <summary>
    /// The direction signs at slope starts (slope-markers spec, game-art-detail-infrastructure design D8), as pure
    /// functions of the slope network: derived on every refresh and never saved.
    /// <list type="bullet">
    /// <item>Slopes are grouped by start zone; a zone shared by several slopes gets one sign for all of them.</item>
    /// <item>The post stands 1.5 m outside the strip edge of the group's lowest-numbered slope where it leaves its start
    /// zone, on the edge nearer the zone centre (tie: the left edge), moved down the slope until it is out of every
    /// start and end zone.</item>
    /// <item>One board per slope, sorted by number, at most <see cref="BoardsPerPost"/> per post; a seventh slope gets a
    /// second post 1 m beside the first.</item>
    /// <item>The arrow is the slope's first leg seen from the board, quantised to 8 directions.</item>
    /// </list>
    /// </summary>
    public static class SlopeSigns
    {
        public const int BoardsPerPost = 6;
        public const float EdgeOffset = 1.5f;
        public const float PostSpacing = 1f;

        /// <summary>The signs of every slope start of <paramref name="network"/>; altitudes from <paramref name="field"/>.</summary>
        public static List<SlopeSign> Place(SlopeNetwork network, HeightField field)
        {
            var signs = new List<SlopeSign>();
            if (network == null)
            {
                return signs;
            }

            var groups = new SortedDictionary<int, List<Slope>>();
            foreach (var slope in network.Slopes)
            {
                if (slope.ControlPoints.Count < 2)
                {
                    continue;
                }

                if (!groups.TryGetValue(slope.StartZoneId, out var list))
                {
                    list = new List<Slope>();
                    groups[slope.StartZoneId] = list;
                }

                list.Add(slope);
            }

            foreach (var group in groups)
            {
                var slopes = group.Value;
                slopes.Sort((a, b) => a.Id.CompareTo(b.Id));
                var zone = network.FindZone(group.Key);
                var first = slopes[0];
                var (start, dir) = StartOf(first, zone);
                var left = new float2(-dir.y, dir.x);
                var centre = zone?.Centre ?? start;
                var side = math.dot(centre - start, left) >= 0f ? left : -left;
                var anchor = start + side * (first.HalfWidth + EdgeOffset);
                anchor = OutOfZones(network, anchor, dir);
                for (var p = 0; p * BoardsPerPost < slopes.Count; p++)
                {
                    var position = anchor + side * (PostSpacing * p);
                    var sign = new SlopeSign
                    {
                        Position = position,
                        Altitude = field != null ? field.AltitudeAt(position.x, position.y) : 0f,
                        Facing = -dir,
                        StartZoneId = group.Key,
                    };
                    for (var k = p * BoardsPerPost; k < math.min(slopes.Count, (p + 1) * BoardsPerPost); k++)
                    {
                        var s = slopes[k];
                        var (_, leg) = StartOf(s, zone);
                        sign.Boards.Add(new SlopeSignBoard(s.Id, s.Id, s.Colour, Arrow(leg, sign.Facing)));
                    }

                    signs.Add(sign);
                }
            }

            return signs;
        }

        /// <summary>
        /// The arrow of a slope going <paramref name="leg"/> on a board facing <paramref name="facing"/>: straight ahead
        /// for the viewer (against the facing) is 0, then clockwise in eighths of a turn.
        /// </summary>
        public static int Arrow(float2 leg, float2 facing)
        {
            var ahead = -math.normalizesafe(facing, new float2(0f, 1f));
            var right = new float2(ahead.y, -ahead.x);
            var angle = math.atan2(math.dot(leg, right), math.dot(leg, ahead));
            var octant = (int)math.round(angle / (math.PI / 4f));
            return ((octant % 8) + 8) % 8;
        }

        /// <summary>Where a slope leaves its start zone along its control points, and the direction of that first leg.</summary>
        public static (float2 Start, float2 Direction) StartOf(Slope slope, SlopeZone zone)
        {
            var points = slope.ControlPoints;
            var radius = zone?.Radius ?? 0f;
            var centre = zone?.Centre ?? points[0];
            for (var i = 0; i + 1 < points.Count; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                var dir = math.normalizesafe(b - a);
                if (math.distance(b, centre) <= radius)
                {
                    continue;
                }

                // The first point of the leg a-b outside the zone.
                var t = 0f;
                if (math.distance(a, centre) < radius)
                {
                    var length = math.distance(a, b);
                    var lo = 0f;
                    var hi = length;
                    for (var k = 0; k < 20; k++)
                    {
                        var mid = (lo + hi) * 0.5f;
                        if (math.distance(a + dir * mid, centre) < radius)
                        {
                            lo = mid;
                        }
                        else
                        {
                            hi = mid;
                        }
                    }

                    t = hi;
                }

                return (a + dir * t, dir);
            }

            return (points[0], math.normalizesafe(points[points.Count - 1] - points[0], new float2(0f, -1f)));
        }

        private static float2 OutOfZones(SlopeNetwork network, float2 p, float2 dir)
        {
            for (var step = 0; step < 200; step++)
            {
                var inside = false;
                foreach (var z in network.Zones)
                {
                    if (math.distance(z.Centre, p) < z.Radius + 0.5f)
                    {
                        inside = true;
                        break;
                    }
                }

                if (!inside)
                {
                    return p;
                }

                p += dir * 0.5f;
            }

            return p;
        }
    }
}
