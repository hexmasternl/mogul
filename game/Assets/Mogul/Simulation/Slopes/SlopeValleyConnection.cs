using System.Collections.Generic;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>
    /// Which slopes run all the way down to the valley (game-play-food-drink-catalogue-expansion design §6): from a slope,
    /// follow the slopes that start in its end zone (shared zones only, never lifts). The slope reaches the valley when
    /// some slope of that chain, itself included, ends in a zone whose centre lies in the valley region. Pure queries,
    /// no state: callers cache the result.
    /// </summary>
    public static class SlopeValleyConnection
    {
        /// <summary>The ids of every slope of <paramref name="network"/> that reaches the valley.</summary>
        public static HashSet<int> SlopesReachingValley(SlopeNetwork network, IMapRegions regions)
        {
            var result = new HashSet<int>();
            if (network == null || regions == null)
            {
                return result;
            }

            // Zones whose centre is in the valley, then walk the slope graph backwards: a slope reaches the valley
            // when its end zone is a valley zone or the start of a slope that reaches the valley.
            var reaching = new HashSet<int>();
            var queue = new Queue<int>();
            foreach (var zone in network.Zones)
            {
                if (regions.Classify(zone.Centre.x, zone.Centre.y) == MapRegion.Valley && reaching.Add(zone.Id))
                {
                    queue.Enqueue(zone.Id);
                }
            }

            while (queue.Count > 0)
            {
                var zoneId = queue.Dequeue();
                foreach (var slope in network.Slopes)
                {
                    if (slope.EndZoneId != zoneId || !result.Add(slope.Id))
                    {
                        continue;
                    }

                    // Every slope that ends where this one starts reaches the valley through it.
                    if (reaching.Add(slope.StartZoneId))
                    {
                        queue.Enqueue(slope.StartZoneId);
                    }

                    // A junction zone on this slope reaches the valley through it (game-play-slope-merging design D4).
                    foreach (var junction in network.JunctionZonesOn(slope.Id))
                    {
                        if (reaching.Add(junction.Id))
                        {
                            queue.Enqueue(junction.Id);
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>Whether <paramref name="slope"/> reaches the valley.</summary>
        public static bool ReachesValley(SlopeNetwork network, IMapRegions regions, Slope slope) =>
            slope != null && SlopesReachingValley(network, regions).Contains(slope.Id);

        /// <summary>
        /// The distance in metres from the edge of <paramref name="slope"/>'s strip (centre line ± half width) to the
        /// nearest point of <paramref name="rect"/>; 0 or less when they overlap.
        /// </summary>
        public static float EdgeDistance(Slope slope, in OrientedRect rect)
        {
            var outline = slope.Outline;
            if (outline.FirstOverlap(rect) >= 0f)
            {
                return 0f;
            }

            var best = float.PositiveInfinity;
            var centre = rect.Centre;
            var ax = rect.AxisX * rect.HalfWidth;
            var az = rect.AxisZ * rect.HalfLength;
            var corners = new[] { centre - ax - az, centre + ax - az, centre + ax + az, centre - ax + az };
            for (var i = 0; i < 4; i++)
            {
                var a = corners[i];
                var b = corners[(i + 1) % 4];
                var n = math.max(1, (int)math.ceil(math.distance(a, b) / SampleStepM));
                for (var k = 0; k <= n; k++)
                {
                    best = math.min(best, outline.Nearest(math.lerp(a, b, k / (float)n)).Distance);
                }
            }

            return best - outline.HalfWidth;
        }

        /// <summary>Spacing of the footprint edge samples for <see cref="EdgeDistance"/>.</summary>
        public const float SampleStepM = 1f;

        /// <summary>
        /// The slopes that reach the valley and whose strip edge lies within <paramref name="maxDistanceM"/> of
        /// <paramref name="rect"/> (design §6: a venue's party slopes), in id order.
        /// </summary>
        public static List<Slope> SlopesNear(SlopeNetwork network, IMapRegions regions, in OrientedRect rect, float maxDistanceM,
            HashSet<int> reaching = null)
        {
            var result = new List<Slope>();
            if (network == null)
            {
                return result;
            }

            reaching ??= SlopesReachingValley(network, regions);
            var reach = rect.HalfLength + rect.HalfWidth + maxDistanceM;
            foreach (var slope in network.Slopes)
            {
                if (!reaching.Contains(slope.Id))
                {
                    continue;
                }

                var o = slope.Outline;
                var grow = reach + o.HalfWidth;
                if (rect.Centre.x < o.Min.x - grow || rect.Centre.x > o.Max.x + grow || rect.Centre.y < o.Min.y - grow
                    || rect.Centre.y > o.Max.y + grow)
                {
                    continue;
                }

                if (EdgeDistance(slope, rect) <= maxDistanceM)
                {
                    result.Add(slope);
                }
            }

            result.Sort((a, b) => a.Id.CompareTo(b.Id));
            return result;
        }

        /// <summary>The first slope whose strip overlaps <paramref name="rect"/>, or null.</summary>
        public static Slope Overlapping(SlopeNetwork network, in OrientedRect rect)
        {
            if (network == null)
            {
                return null;
            }

            foreach (var slope in network.Slopes)
            {
                var o = slope.Outline;
                var grow = rect.HalfLength + rect.HalfWidth + o.HalfWidth;
                if (rect.Centre.x < o.Min.x - grow || rect.Centre.x > o.Max.x + grow || rect.Centre.y < o.Min.y - grow
                    || rect.Centre.y > o.Max.y + grow)
                {
                    continue;
                }

                if (o.FirstOverlap(rect) >= 0f)
                {
                    return slope;
                }
            }

            return null;
        }
    }
}
