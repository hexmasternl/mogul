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

        /// <summary>
        /// The distance along the centre line, between <paramref name="fromAlong"/> and <paramref name="toAlong"/>, of the
        /// first point whose strip widened by <paramref name="clearance"/> overlaps <paramref name="rect"/>, or −1.
        /// </summary>
        public float FirstOverlap(in OrientedRect rect, float clearance, float fromAlong, float toAlong)
        {
            var (rMin, rMax) = rect.Bounds();
            if (rMax.x < Min.x - clearance || rMax.y < Min.y - clearance || rMin.x > Max.x + clearance || rMin.y > Max.y + clearance
                || toAlong < fromAlong)
            {
                return -1f;
            }

            var reach = HalfWidth + clearance;
            const float step = 2.5f;
            var walked = 0f;
            for (var i = 0; i < _points.Length - 1; i++)
            {
                var a = _points[i];
                var b = _points[i + 1];
                var len = math.distance(a, b);
                if (walked + len >= fromAlong && walked <= toAlong)
                {
                    var lo = math.max(0f, fromAlong - walked);
                    var hi = math.min(len, toAlong - walked);
                    var count = math.max(1, (int)math.ceil((hi - lo) / step));
                    for (var k = 0; k <= count; k++)
                    {
                        var d = lo + (hi - lo) * k / count;
                        var p = len > 1e-6f ? math.lerp(a, b, d / len) : a;
                        var n = len > 1e-6f ? new float2(b.y - a.y, a.x - b.x) / len : float2.zero;
                        if (SegmentOverlaps(rect, p - n * reach, p + n * reach))
                        {
                            return walked + d;
                        }
                    }
                }

                walked += len;
                if (walked > toAlong)
                {
                    break;
                }
            }

            return -1f;
        }

        /// <summary>Whether the segment a→b touches the rectangle (Liang–Barsky clip in the rectangle's own axes).</summary>
        public static bool SegmentOverlaps(in OrientedRect rect, float2 a, float2 b)
        {
            var la = rect.ToLocal(a);
            var lb = rect.ToLocal(b);
            var d = lb - la;
            var t0 = 0f;
            var t1 = 1f;
            return Clip(-d.x, la.x + rect.HalfWidth, ref t0, ref t1) && Clip(d.x, rect.HalfWidth - la.x, ref t0, ref t1)
                && Clip(-d.y, la.y + rect.HalfLength, ref t0, ref t1) && Clip(d.y, rect.HalfLength - la.y, ref t0, ref t1);
        }

        private static bool Clip(float p, float q, ref float t0, ref float t1)
        {
            if (math.abs(p) < 1e-9f)
            {
                return q >= 0f;
            }

            var r = q / p;
            if (p < 0f)
            {
                if (r > t1)
                {
                    return false;
                }

                t0 = math.max(t0, r);
            }
            else
            {
                if (r < t0)
                {
                    return false;
                }

                t1 = math.min(t1, r);
            }

            return true;
        }

        /// <summary>Whether a disc overlaps the strip (the centre line within the half width plus <paramref name="radius"/>).</summary>
        public bool OverlapsDisc(float2 centre, float radius) => Nearest(centre).Distance <= HalfWidth + radius;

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
