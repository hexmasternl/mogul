using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Viewing
{
    /// <summary>
    /// Fills the cells of a grid whose centres lie inside a polygon (even-odd rule, one scanline per cell row), so the
    /// overlays can mask the play area and colour areas without a point-in-polygon test per cell
    /// (game-ui-map-overlays design §2).
    /// </summary>
    public static class AreaRaster
    {
        /// <summary>
        /// Writes <paramref name="value"/> into <paramref name="target"/> (row-major, <paramref name="cellsX"/> wide) for
        /// every cell whose centre is inside <paramref name="polygon"/>. <paramref name="crossings"/> is scratch space.
        /// </summary>
        public static void Fill(IReadOnlyList<float2> polygon, float2 origin, float cellSize, int cellsX, int cellsZ, byte[] target, byte value,
            List<float> crossings)
        {
            if (polygon == null || polygon.Count < 3)
            {
                return;
            }

            var minZ = float.MaxValue;
            var maxZ = float.MinValue;
            for (var i = 0; i < polygon.Count; i++)
            {
                minZ = math.min(minZ, polygon[i].y);
                maxZ = math.max(maxZ, polygon[i].y);
            }

            var z0 = math.max(0, (int)math.floor((minZ - origin.y) / cellSize));
            var z1 = math.min(cellsZ - 1, (int)math.ceil((maxZ - origin.y) / cellSize));
            var n = polygon.Count;
            for (var z = z0; z <= z1; z++)
            {
                var y = origin.y + (z + 0.5f) * cellSize;
                crossings.Clear();
                for (var i = 0; i < n; i++)
                {
                    var a = polygon[i];
                    var b = polygon[(i + 1) % n];
                    if ((a.y > y) != (b.y > y))
                    {
                        crossings.Add(a.x + (y - a.y) / (b.y - a.y) * (b.x - a.x));
                    }
                }

                crossings.Sort();
                for (var i = 0; i + 1 < crossings.Count; i += 2)
                {
                    // Cells whose centre x lies in [left, right).
                    var x0 = math.max(0, (int)math.ceil((crossings[i] - origin.x) / cellSize - 0.5f));
                    var x1 = math.min(cellsX - 1, (int)math.ceil((crossings[i + 1] - origin.x) / cellSize - 0.5f) - 1);
                    var row = z * cellsX;
                    for (var x = x0; x <= x1; x++)
                    {
                        target[row + x] = value;
                    }
                }
            }
        }

        /// <summary>The play-area mask: 1 for cells inside a revealed area, 0 elsewhere.</summary>
        public static void PlayMask(PlayArea area, float2 origin, float cellSize, int cellsX, int cellsZ, byte[] mask, List<float> crossings)
        {
            System.Array.Clear(mask, 0, mask.Length);
            if (area == null)
            {
                System.Array.Fill(mask, (byte)1);
                return;
            }

            foreach (var a in area.Definition.Areas)
            {
                if (area.IsRevealed(a.Id))
                {
                    Fill(a.Outline, origin, cellSize, cellsX, cellsZ, mask, 1, crossings);
                }
            }
        }

        /// <summary>The middle of an area's outline (the mean of its corners), where its name label goes.</summary>
        public static float2 Centre(AreaDefinition area)
        {
            var sum = float2.zero;
            foreach (var p in area.Outline)
            {
                sum += p;
            }

            return area.Outline.Length > 0 ? sum / area.Outline.Length : sum;
        }
    }
}
