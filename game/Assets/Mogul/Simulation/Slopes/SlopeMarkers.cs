using System.Collections.Generic;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>One marker pole beside a slope (slope-markers): where its foot stands and which way its disc faces.</summary>
    public readonly struct SlopeMarker
    {
        public SlopeMarker(float2 position, float altitude, float2 facing, int side, float along)
        {
            Position = position;
            Altitude = altitude;
            Facing = facing;
            Side = side;
            Along = along;
        }

        /// <summary>The pole's foot on the map (m).</summary>
        public float2 Position { get; }

        /// <summary>The ground altitude at the foot (m above sea level).</summary>
        public float Altitude { get; }

        /// <summary>The run's direction at the pole (unit, from start to end): the disc faces up and down the slope.</summary>
        public float2 Facing { get; }

        /// <summary>−1 left of the centre line looking down the run, +1 right.</summary>
        public int Side { get; }

        /// <summary>Distance along the centre line of the pair (m).</summary>
        public float Along { get; }
    }

    /// <summary>
    /// Where a slope's number marker poles stand (game-play-slope-snow-markers design §4): in pairs just outside both
    /// edges, about every <see cref="Spacing"/> metres along the run between the official start and end points, at
    /// least one pair per slope, none inside a zone, each on the ground. Derived from the slope, never saved.
    /// </summary>
    public static class SlopeMarkers
    {
        /// <summary>About this far apart along the run (m).</summary>
        public const float Spacing = 50f;

        /// <summary>Distance of a pole outside the strip's edge (m).</summary>
        public const float EdgeOffset = 1f;

        /// <summary>Pole height from the ground to the disc's centre (m).</summary>
        public const float PoleHeight = 2f;

        /// <summary>Pole thickness (m).</summary>
        public const float PoleDiameter = 0.06f;

        /// <summary>The round marker's diameter (m).</summary>
        public const float DiscDiameter = 0.6f;

        /// <summary>The round marker's thickness (m).</summary>
        public const float DiscThickness = 0.04f;

        /// <summary>Clear margin between a pole and a zone's edge (m).</summary>
        public const float ZoneMargin = 0.5f;

        /// <summary>The poles of a slope in a network: no pole stands in any of the network's zones.</summary>
        public static List<SlopeMarker> Place(SlopeNetwork network, Slope slope, HeightField field) =>
            Place(slope, network.SectionsOf(slope), field, network.Zones);

        /// <summary>
        /// The poles of <paramref name="slope"/> between the official points of <paramref name="sections"/>, kept out of
        /// <paramref name="zones"/> (the slope's own start and end zones, or all zones of the network).
        /// </summary>
        public static List<SlopeMarker> Place(Slope slope, SlopeSections sections, HeightField field, IReadOnlyList<SlopeZone> zones = null)
        {
            var markers = new List<SlopeMarker>();
            if (slope == null || sections == null || field == null)
            {
                return markers;
            }

            var profile = slope.Profile;
            var offset = slope.HalfWidth + EdgeOffset;

            bool Clear(float along)
            {
                if (zones == null)
                {
                    return true;
                }

                Pair(profile, along, offset, out var left, out var right, out _);
                foreach (var zone in zones)
                {
                    var r = zone.Radius + ZoneMargin;
                    if (math.distancesq(left, zone.Centre) <= r * r || math.distancesq(right, zone.Centre) <= r * r)
                    {
                        return false;
                    }
                }

                return true;
            }

            // The stretch of the run where both poles stand clear of every zone.
            var lo = sections.OfficialStart;
            var hi = sections.OfficialEnd;
            while (lo <= hi && !Clear(lo))
            {
                lo += 1f;
            }

            while (hi >= lo && !Clear(hi))
            {
                hi -= 1f;
            }

            var alongs = new List<float>();
            if (lo > hi)
            {
                alongs.Add((sections.OfficialStart + sections.OfficialEnd) * 0.5f); // at least one pair
            }
            else if (hi - lo < Spacing)
            {
                alongs.Add((lo + hi) * 0.5f);
            }
            else
            {
                var count = (int)math.round((hi - lo) / Spacing) + 1;
                var step = (hi - lo) / (count - 1);
                for (var i = 0; i < count; i++)
                {
                    alongs.Add(lo + step * i);
                }
            }

            foreach (var along in alongs)
            {
                if (alongs.Count > 1 && !Clear(along))
                {
                    continue; // a bend through a zone: skip this pair, keep the rest
                }

                Pair(profile, along, offset, out var left, out var right, out var facing);
                markers.Add(new SlopeMarker(left, field.AltitudeAt(left.x, left.y), facing, -1, along));
                markers.Add(new SlopeMarker(right, field.AltitudeAt(right.x, right.y), facing, 1, along));
            }

            return markers;
        }

        private static void Pair(SlopeProfile profile, float along, float offset, out float2 left, out float2 right, out float2 facing)
        {
            var p = profile.PointAt(along);
            facing = math.normalizesafe(profile.PointAt(along + 1f) - profile.PointAt(along - 1f), new float2(0f, -1f));
            var rightDir = new float2(facing.y, -facing.x);
            left = p - rightDir * offset;
            right = p + rightDir * offset;
        }
    }
}
