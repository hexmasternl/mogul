using System;
using System.Collections.Generic;
using Mogul.Simulation.Terrain.Generation;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Apartments
{
    /// <summary>
    /// The map's tree trunk points in coarse grid buckets (game-play-build-appartments design §2), built once per
    /// game so a placement check only looks at the trees near its footprint. Indices are those of
    /// <c>MapCover.Trees</c>. Read-only once built.
    /// </summary>
    public sealed class TreeGridIndex
    {
        public const float CellM = 16f;

        private readonly float2[] _positions;
        private readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>();

        public TreeGridIndex(IReadOnlyList<float2> positions)
        {
            positions ??= Array.Empty<float2>();
            _positions = new float2[positions.Count];
            for (var i = 0; i < positions.Count; i++)
            {
                _positions[i] = positions[i];
                var key = Key(Cell(positions[i]));
                if (!_cells.TryGetValue(key, out var list))
                {
                    list = new List<int>(8);
                    _cells.Add(key, list);
                }

                list.Add(i);
            }
        }

        /// <summary>An index over a map's trees; an empty one when there is no cover.</summary>
        public static TreeGridIndex FromCover(MapCover cover)
        {
            if (cover == null)
            {
                return new TreeGridIndex(null);
            }

            var positions = new float2[cover.Trees.Count];
            for (var i = 0; i < positions.Length; i++)
            {
                positions[i] = cover.Trees[i].Position;
            }

            return new TreeGridIndex(positions);
        }

        public int Count => _positions.Length;

        public float2 Position(int index) => _positions[index];

        /// <summary>Adds every tree in the cells touching the box [min, max] to <paramref name="into"/> (a superset of the trees inside).</summary>
        public void Query(float2 min, float2 max, List<int> into)
        {
            var lo = Cell(min);
            var hi = Cell(max);
            for (var z = lo.y; z <= hi.y; z++)
            {
                for (var x = lo.x; x <= hi.x; x++)
                {
                    if (_cells.TryGetValue(Key(new int2(x, z)), out var list))
                    {
                        into.AddRange(list);
                    }
                }
            }
        }

        private static int2 Cell(float2 p) => (int2)math.floor(p / CellM);

        private static long Key(int2 cell) => ((long)cell.x << 32) ^ (uint)cell.y;
    }
}
