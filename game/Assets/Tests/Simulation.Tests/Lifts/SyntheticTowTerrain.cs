using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// Test terrain for the tow line solver (tow lift task 2.1): an altitude function plus shacks, rocks, trees and
    /// a road polyline. Builders give planes, humps, dips, ridges and steps along +Z.
    /// </summary>
    public sealed class SyntheticTowTerrain : ITowTerrain
    {
        private readonly Func<float, float, float> _altitude;

        public SyntheticTowTerrain(Func<float, float, float> altitude, float size = 2048f, float spacing = 2f)
        {
            _altitude = altitude;
            Size = new float2(size, size);
            Spacing = spacing;
        }

        public float2 Size { get; }

        public float Spacing { get; }

        public List<TowObstacle> Obstacles { get; } = new List<TowObstacle>();

        public List<float2> Road { get; } = new List<float2>();

        public float RoadWidth { get; set; } = 6f;

        public HashSet<int> RemovedTrees { get; } = new HashSet<int>();

        public float AltitudeAt(float x, float z) => _altitude(x, z);

        public float SteepnessAt(float x, float z, float baseline)
        {
            var h = baseline * 0.5f;
            var dx = (_altitude(x + h, z) - _altitude(x - h, z)) / baseline;
            var dz = (_altitude(x, z + h) - _altitude(x, z - h)) / baseline;
            return math.degrees(math.atan(math.sqrt(dx * dx + dz * dz)));
        }

        public void QueryObstacles(float2 min, float2 max, List<TowObstacle> into)
        {
            foreach (var o in Obstacles)
            {
                if (o.Kind == TowObstacleKind.Tree && RemovedTrees.Contains(o.Index))
                {
                    continue;
                }

                if (o.Position.x + o.Radius >= min.x && o.Position.x - o.Radius <= max.x
                    && o.Position.y + o.Radius >= min.y && o.Position.y - o.Radius <= max.y)
                {
                    into.Add(o);
                }
            }
        }

        public bool RoadWithin(float2 p, float radius)
        {
            for (var i = 0; i < Road.Count - 1; i++)
            {
                var a = Road[i];
                var ab = Road[i + 1] - a;
                var t = math.saturate(math.dot(p - a, ab) / math.max(math.lengthsq(ab), 1e-6f));
                if (math.distance(p, a + ab * t) <= radius + RoadWidth * 0.5f)
                {
                    return true;
                }
            }

            return false;
        }

        public SyntheticTowTerrain WithShack(float2 p) => With(TowObstacleKind.Shack, p, MapTowTerrain.ShackRadius);

        public SyntheticTowTerrain WithRock(float2 p, float scale = 1f) => With(TowObstacleKind.Rock, p, MapTowTerrain.RockRadiusPerScale * scale);

        public SyntheticTowTerrain WithTree(float2 p) => With(TowObstacleKind.Tree, p, 0f);

        private SyntheticTowTerrain With(TowObstacleKind kind, float2 p, float radius)
        {
            var index = 0;
            foreach (var o in Obstacles)
            {
                if (o.Kind == kind)
                {
                    index++;
                }
            }

            Obstacles.Add(new TowObstacle { Kind = kind, Index = index, Position = p, Radius = radius });
            return this;
        }

        // --- shapes: base altitude 1500 m, rising along +Z -----------------------------------------------------

        /// <summary>An even slope rising along +Z at <paramref name="degrees"/>.</summary>
        public static SyntheticTowTerrain Slope(float degrees)
        {
            var t = math.tan(math.radians(degrees));
            return new SyntheticTowTerrain((x, z) => 1500f + z * t);
        }

        /// <summary>A slope with a rounded bump (positive) or hollow (negative) across the line at <paramref name="atZ"/>.</summary>
        public static SyntheticTowTerrain SlopeWithBump(float degrees, float atZ, float height, float halfWidth)
        {
            var t = math.tan(math.radians(degrees));
            return new SyntheticTowTerrain((x, z) =>
            {
                var u = (z - atZ) / halfWidth;
                var bump = math.abs(u) < 1f ? height * 0.5f * (1f + math.cos(math.PI * u)) : 0f;
                return 1500f + z * t + bump;
            });
        }

        /// <summary>A slope with a step of <paramref name="stepDegrees"/> between <paramref name="fromZ"/> and <paramref name="toZ"/>.</summary>
        public static SyntheticTowTerrain SlopeWithStep(float degrees, float fromZ, float toZ, float stepDegrees)
        {
            var t = math.tan(math.radians(degrees));
            var s = math.tan(math.radians(stepDegrees));
            return new SyntheticTowTerrain((x, z) =>
            {
                var steep = math.clamp(z, fromZ, toZ) - fromZ;
                return 1500f + (z - steep) * t + steep * s;
            });
        }
    }
}
