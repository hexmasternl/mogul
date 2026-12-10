using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Visitors on the ground per 25 m cell (map-overlays spec "Guest density overlay", game-ui-map-overlays design §2):
    /// skiing (also in a ski-school lesson), walking or queueing count; riding a lift or inside a building does not. A
    /// read-only view over <see cref="VisitorRegistry"/>: <see cref="Recount"/> fills fixed arrays and allocates nothing.
    /// The overlay recounts every <see cref="RecountSeconds"/> of real time.
    /// </summary>
    public sealed class GuestDensityGrid
    {
        public const float CellSize = 25f;

        public const float RecountSeconds = 0.25f;

        private readonly int[] _previous;

        public GuestDensityGrid(float mapSize = MapAltitude.MapSize)
        {
            CellsX = CellsZ = (int)math.ceil(mapSize / CellSize);
            Counts = new int[CellsX * CellsZ];
            _previous = new int[Counts.Length];
        }

        public int CellsX { get; }

        public int CellsZ { get; }

        /// <summary>Visitors on the ground per cell, row-major.</summary>
        public int[] Counts { get; }

        /// <summary>Visitors counted by the last recount.</summary>
        public int Total { get; private set; }

        /// <summary>Whether a cell's count changed in the last recount.</summary>
        public bool ChangedAt(int i) => Counts[i] != _previous[i];

        public int this[int x, int z] => Counts[z * CellsX + x];

        /// <summary>Whether a visitor in this state stands on the ground.</summary>
        public static bool OnTheGround(VisitorState state) =>
            state == VisitorState.Skiing || state == VisitorState.Walking || state == VisitorState.Queueing || state == VisitorState.InLesson;

        /// <summary>The cell of a world point, or false outside the map.</summary>
        public bool CellOf(float2 at, out int x, out int z)
        {
            x = (int)math.floor(at.x / CellSize);
            z = (int)math.floor(at.y / CellSize);
            return x >= 0 && z >= 0 && x < CellsX && z < CellsZ;
        }

        /// <summary>
        /// The count smoothed over the 3 × 3 neighbourhood: the cell itself in full and its eight neighbours at half, so a
        /// crowd lights up the cells around it while a lone visitor tints only its own cell.
        /// </summary>
        public float SmoothedAt(int x, int z)
        {
            var sum = 0f;
            for (var dz = -1; dz <= 1; dz++)
            {
                var zz = z + dz;
                if (zz < 0 || zz >= CellsZ)
                {
                    continue;
                }

                for (var dx = -1; dx <= 1; dx++)
                {
                    var xx = x + dx;
                    if (xx < 0 || xx >= CellsX)
                    {
                        continue;
                    }

                    var w = dx == 0 && dz == 0 ? 1f : 0.5f;
                    sum += Counts[zz * CellsX + xx] * w;
                }
            }

            return sum;
        }

        /// <summary>The legend band of a smoothed count: 0 empty (under 0.75, so half a neighbour stays untinted), 1 for 1–2, 2 for 3–5, 3 for 6–10, 4 for 11 or more.</summary>
        public static int BandOf(float smoothed) =>
            smoothed < 0.75f ? 0 : smoothed < 2.5f ? 1 : smoothed < 5.5f ? 2 : smoothed < 10.5f ? 3 : 4;

        /// <summary>Counts the visitors on the ground now.</summary>
        public void Recount(VisitorRegistry registry)
        {
            System.Array.Copy(Counts, _previous, Counts.Length);
            System.Array.Clear(Counts, 0, Counts.Length);
            Total = 0;
            if (registry == null)
            {
                return;
            }

            for (int id = 1, n = registry.Capacity; id < n; id++)
            {
                var v = registry.Find(id);
                if (v == null || !OnTheGround(v.State) || !CellOf(v.Position, out var x, out var z))
                {
                    continue;
                }

                Counts[z * CellsX + x]++;
                Total++;
            }
        }
    }
}
