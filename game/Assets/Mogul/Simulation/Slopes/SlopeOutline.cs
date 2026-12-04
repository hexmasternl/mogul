using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Lifts;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>
    /// The area a slope covers (design §3): every point within half the width of its centre line. Point tests use a
    /// bucket grid of the line's pieces, so testing thousands of trees against a long slope stays cheap.
    /// </summary>
    public sealed class SlopeOutline
    {
        private const float CellSize = 16f;

        /// <summary>Distances are exact up to this far beyond the half width (covers the smoothing blend band).</summary>
        public const float ExactBeyond = 8f;

        private readonly float2[] _points;
        private readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>();

        public SlopeOutline(IReadOnlyList<float2> centrePoints, float halfWidth)
        {
            if (centrePoints == null || centrePoints.Count < 2)
            {
                throw new ArgumentException("An outline needs a centre line of at least two points.", nameof(centrePoints));
            }

            _points = new float2[centrePoints.Count];
            for (var i = 0; i < centrePoints.Count; i++)
            {
                _points[i] = centrePoints[i];
            }

            HalfWidth = halfWidth;
            Min = new float2(float.MaxValue);
            Max = new float2(float.MinValue);
            foreach (var p in _points)
            {
                Min = math.min(Min, p);
                Max = math.max(Max, p);
            }

            Min -= halfWidth;
            Max += halfWidth;
            for (var i = 0; i < _points.Length - 1; i++)
            {
                var lo = math.min(_points[i], _points[i + 1]) - (halfWidth + ExactBeyond);
                var hi = math.max(_points[i], _points[i + 1]) + (halfWidth + ExactBeyond);
                for (var cz = Cell(lo.y); cz <= Cell(hi.y); cz++)
                {
                    for (var cx = Cell(lo.x); cx <= Cell(hi.x); cx++)
                    {
                        var key = Key(cx, cz);
                        if (!_cells.TryGetValue(key, out var list))
                        {
                            list = new List<int>();
                            _cells[key] = list;
                        }

                        list.Add(i);
                    }
                }
            }
        }

        /// <summary>The centre line the outline is built around.</summary>
        public IReadOnlyList<float2> CentrePoints => _points;

        public float HalfWidth { get; }

        /// <summary>Map-space bounds of the outline.</summary>
        public float2 Min { get; }

        public float2 Max { get; }

        /// <summary>Whether a map point lies on the slope.</summary>
        public bool Contains(float2 p) => Distance(p) <= HalfWidth;

        /// <summary>Distance (metres) from a map point to the centre line; infinity when far from it.</summary>
        public float Distance(float2 p)
        {
            if (!_cells.TryGetValue(Key(Cell(p.x), Cell(p.y)), out var pieces))
            {
                return float.PositiveInfinity;
            }

            var best = float.PositiveInfinity;
            foreach (var i in pieces)
            {
                best = math.min(best, DistanceToPiece(p, _points[i], _points[i + 1]));
            }

            return best;
        }

        /// <summary>
        /// The distance from a map point to the centre line and how far along the line its nearest point lies,
        /// searched over the whole line (no bucket limit).
        /// </summary>
        public (float Distance, float Along) Nearest(float2 p)
        {
            var best = float.PositiveInfinity;
            var along = 0f;
            var walked = 0f;
            for (var i = 0; i < _points.Length - 1; i++)
            {
                var a = _points[i];
                var b = _points[i + 1];
                var ab = b - a;
                var len = math.length(ab);
                var t = len > 1e-6f ? math.saturate(math.dot(p - a, ab) / (len * len)) : 0f;
                var d = math.distance(p, a + ab * t);
                if (d < best)
                {
                    best = d;
                    along = walked + t * len;
                }

                walked += len;
            }

            return (best, along);
        }

        /// <summary>
        /// The distance along the centre line of the first point whose strip overlaps <paramref name="rect"/>, or −1.
        /// </summary>
        public float FirstOverlap(in OrientedRect rect)
        {
            var (rMin, rMax) = rect.Bounds();
            if (rMax.x < Min.x || rMax.y < Min.y || rMin.x > Max.x || rMin.y > Max.y)
            {
                return -1f;
            }

            var walked = 0f;
            for (var i = 0; i < _points.Length; i++)
            {
                if (i > 0)
                {
                    walked += math.distance(_points[i - 1], _points[i]);
                }

                if (rect.Overlaps(_points[i], HalfWidth))
                {
                    return walked;
                }

                // Between two points further apart than the half width, test the middle too.
                if (i < _points.Length - 1 && math.distance(_points[i], _points[i + 1]) > HalfWidth)
                {
                    var mid = (_points[i] + _points[i + 1]) * 0.5f;
                    if (rect.Overlaps(mid, HalfWidth))
                    {
                        return walked + math.distance(_points[i], mid);
                    }
                }
            }

            return -1f;
        }

        /// <summary>The distance along the centre line where the strip first overlaps a building footprint, or −1.</summary>
        public float FirstOverlap(in BuildingFootprint footprint) =>
            FirstOverlap(new OrientedRect(footprint.Centre, Heading(footprint.YawDegrees), footprint.SizeM.y * 0.5f, footprint.SizeM.x * 0.5f));

        /// <summary>The unit map direction of a yaw (degrees clockwise from north, +Z).</summary>
        private static float2 Heading(float yawDegrees)
        {
            var r = math.radians(yawDegrees);
            return new float2(math.sin(r), math.cos(r));
        }

        private static float DistanceToPiece(float2 p, float2 a, float2 b)
        {
            var ab = b - a;
            var lenSq = math.lengthsq(ab);
            var t = lenSq > 1e-12f ? math.saturate(math.dot(p - a, ab) / lenSq) : 0f;
            return math.distance(p, a + ab * t);
        }

        private static int Cell(float v) => (int)math.floor(v / CellSize);

        private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
    }
}
