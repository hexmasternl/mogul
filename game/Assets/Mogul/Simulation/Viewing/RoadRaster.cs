using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Viewing
{
    /// <summary>
    /// Marks the cells of a grid a road covers (game-ui-roads-overlay design §3, map-overlays spec "Road cells"): a cell is a
    /// road cell when its centre lies within half the road's width of the centre line, and every cell the centre line
    /// passes through counts as well, so a thin or diagonal road never breaks up. Pure, no allocation; nothing outside the
    /// grid is written.
    /// </summary>
    public static class RoadRaster
    {
        /// <summary>
        /// Writes <paramref name="value"/> into <paramref name="target"/> (row-major, <paramref name="cellsX"/> wide) for every
        /// cell of the polyline <paramref name="line"/> at <paramref name="width"/> metres.
        /// </summary>
        public static void Mark(IReadOnlyList<float2> line, float width, float2 origin, float cellSize, int cellsX, int cellsZ, byte[] target,
            byte value)
        {
            if (line == null || line.Count == 0)
            {
                return;
            }

            var half = math.max(0f, width * 0.5f);
            if (line.Count == 1)
            {
                Segment(line[0], line[0], half, origin, cellSize, cellsX, cellsZ, target, value);
                return;
            }

            for (var i = 0; i + 1 < line.Count; i++)
            {
                Segment(line[i], line[i + 1], half, origin, cellSize, cellsX, cellsZ, target, value);
            }
        }

        /// <summary>Whether the cell centred at <paramref name="centre"/> lies within <paramref name="half"/> of segment a–b.</summary>
        public static bool Within(float2 a, float2 b, float2 centre, float half) => DistanceSq(a, b, centre) <= half * half;

        private static void Segment(float2 a, float2 b, float half, float2 origin, float cellSize, int cellsX, int cellsZ, byte[] target, byte value)
        {
            // Cells whose centre lies within the half-width: the segment's bounding box grown by it.
            var lo = (math.min(a, b) - half - origin) / cellSize - 0.5f;
            var hi = (math.max(a, b) + half - origin) / cellSize - 0.5f;
            var x0 = math.max(0, (int)math.ceil(lo.x));
            var z0 = math.max(0, (int)math.ceil(lo.y));
            var x1 = math.min(cellsX - 1, (int)math.floor(hi.x));
            var z1 = math.min(cellsZ - 1, (int)math.floor(hi.y));
            var halfSq = half * half;
            for (var z = z0; z <= z1; z++)
            {
                var row = z * cellsX;
                var cz = origin.y + (z + 0.5f) * cellSize;
                for (var x = x0; x <= x1; x++)
                {
                    var centre = new float2(origin.x + (x + 0.5f) * cellSize, cz);
                    if (DistanceSq(a, b, centre) <= halfSq)
                    {
                        target[row + x] = value;
                    }
                }
            }

            CentreLine(a, b, origin, cellSize, cellsX, cellsZ, target, value);
        }

        /// <summary>Every cell the segment a–b passes through (a grid walk, one cell per step).</summary>
        private static void CentreLine(float2 a, float2 b, float2 origin, float cellSize, int cellsX, int cellsZ, byte[] target, byte value)
        {
            var p = (a - origin) / cellSize;
            var q = (b - origin) / cellSize;
            var x = (int)math.floor(p.x);
            var z = (int)math.floor(p.y);
            var xEnd = (int)math.floor(q.x);
            var zEnd = (int)math.floor(q.y);
            var d = q - p;
            var stepX = d.x > 0f ? 1 : -1;
            var stepZ = d.y > 0f ? 1 : -1;
            var tMaxX = d.x != 0f ? ((stepX > 0 ? x + 1 : x) - p.x) / d.x : float.PositiveInfinity;
            var tMaxZ = d.y != 0f ? ((stepZ > 0 ? z + 1 : z) - p.y) / d.y : float.PositiveInfinity;
            var tDeltaX = d.x != 0f ? math.abs(1f / d.x) : float.PositiveInfinity;
            var tDeltaZ = d.y != 0f ? math.abs(1f / d.y) : float.PositiveInfinity;
            var steps = math.abs(xEnd - x) + math.abs(zEnd - z);
            for (var i = 0; ; i++)
            {
                if (x >= 0 && z >= 0 && x < cellsX && z < cellsZ)
                {
                    target[z * cellsX + x] = value;
                }

                if (i >= steps)
                {
                    break;
                }

                if (tMaxX < tMaxZ)
                {
                    x += stepX;
                    tMaxX += tDeltaX;
                }
                else
                {
                    z += stepZ;
                    tMaxZ += tDeltaZ;
                }
            }
        }

        private static float DistanceSq(float2 a, float2 b, float2 p)
        {
            var ab = b - a;
            var len = math.lengthsq(ab);
            var t = len > 0f ? math.saturate(math.dot(p - a, ab) / len) : 0f;
            return math.distancesq(p, a + ab * t);
        }
    }
}
