using System;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>
    /// A straight snowmobile ride over the terrain (design §3): the line from start to end on the map, projected on
    /// the height field and sampled every <see cref="SampleSpacing"/> m, with the 3D length along the ground.
    /// Positions and headings along it are read by distance travelled.
    /// </summary>
    public sealed class TerrainRoute
    {
        /// <summary>Distance between samples on the map (m).</summary>
        public const float SampleSpacing = 2f;

        private readonly float3[] _points;
        private readonly double[] _distance;
        private readonly HeightField _field;

        public TerrainRoute(HeightField field, float2 from, float2 to)
        {
            _field = field;
            var flat = math.distance(from, to);
            var segments = Math.Max(1, (int)math.ceil(flat / SampleSpacing));
            _points = new float3[segments + 1];
            _distance = new double[segments + 1];
            for (var i = 0; i <= segments; i++)
            {
                var p = math.lerp(from, to, i / (float)segments);
                _points[i] = new float3(p.x, field != null ? field.AltitudeAt(p.x, p.y) : 0f, p.y);
                if (i > 0)
                {
                    _distance[i] = _distance[i - 1] + math.distance(_points[i - 1], _points[i]);
                }
            }

            var d = to - from;
            Heading = math.lengthsq(d) > 1e-8f ? math.degrees(math.atan2(d.x, d.y)) : 0f;
        }

        /// <summary>Length along the ground (m).</summary>
        public double Length => _distance[_distance.Length - 1];

        /// <summary>Heading of the ride, degrees clockwise from +Z.</summary>
        public float Heading { get; }

        public float3 Start => _points[0];

        public float3 End => _points[_points.Length - 1];

        /// <summary>The point on the ground <paramref name="travelled"/> m along the route (clamped to its ends).</summary>
        public float3 PointAt(double travelled)
        {
            if (travelled <= 0)
            {
                return _points[0];
            }

            if (travelled >= Length)
            {
                return End;
            }

            var lo = 0;
            var hi = _distance.Length - 1;
            while (hi - lo > 1)
            {
                var mid = (lo + hi) / 2;
                if (_distance[mid] <= travelled)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }

            var span = _distance[hi] - _distance[lo];
            var t = span > 0 ? (float)((travelled - _distance[lo]) / span) : 0f;
            var p = math.lerp(_points[lo], _points[hi], t);
            if (_field != null)
            {
                p.y = _field.AltitudeAt(p.x, p.z); // exactly on the ground, not on the chord between samples
            }

            return p;
        }
    }
}
