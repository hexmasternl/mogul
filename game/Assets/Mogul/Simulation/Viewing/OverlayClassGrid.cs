using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Viewing
{
    /// <summary>A rectangle of grid cells, [XMin, XMax) × [ZMin, ZMax); empty when either side is zero.</summary>
    public readonly struct CellRect : IEquatable<CellRect>
    {
        public CellRect(int xMin, int zMin, int xMax, int zMax)
        {
            XMin = xMin;
            ZMin = zMin;
            XMax = xMax;
            ZMax = zMax;
        }

        public int XMin { get; }
        public int ZMin { get; }
        public int XMax { get; }
        public int ZMax { get; }

        public bool IsEmpty => XMax <= XMin || ZMax <= ZMin;

        public int Width => math.max(0, XMax - XMin);

        public int Height => math.max(0, ZMax - ZMin);

        public bool Contains(int x, int z) => x >= XMin && x < XMax && z >= ZMin && z < ZMax;

        public CellRect Union(CellRect other) =>
            IsEmpty ? other
            : other.IsEmpty ? this
            : new CellRect(math.min(XMin, other.XMin), math.min(ZMin, other.ZMin), math.max(XMax, other.XMax), math.max(ZMax, other.ZMax));

        public bool Equals(CellRect other) => XMin == other.XMin && ZMin == other.ZMin && XMax == other.XMax && ZMax == other.ZMax;

        public override bool Equals(object obj) => obj is CellRect other && Equals(other);

        public override int GetHashCode() => (((XMin * 397) ^ ZMin) * 397 ^ XMax) * 397 ^ ZMax;

        public override string ToString() => $"[{XMin}..{XMax}) × [{ZMin}..{ZMax})";
    }

    /// <summary>
    /// A class index per ground cell over the map (game-ui-map-overlays design §2): what a tint overlay writes and the
    /// terrain renderer uploads. 0 means no tint; 1..<see cref="MaxClasses"/>−1 index the overlay's legend bands
    /// (class = band + 1). Writes collect a dirty rectangle so only changed cells need uploading.
    /// </summary>
    public sealed class OverlayClassGrid
    {
        /// <summary>Palette entries including class 0 (no tint).</summary>
        public const int MaxClasses = 8;

        private CellRect _dirty;

        public OverlayClassGrid(float2 origin, float cellSize, int cellsX, int cellsZ)
        {
            if (cellSize <= 0f || cellsX <= 0 || cellsZ <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize), "The grid needs a positive cell size and cell counts.");
            }

            Origin = origin;
            CellSize = cellSize;
            CellsX = cellsX;
            CellsZ = cellsZ;
            Classes = new byte[cellsX * cellsZ];
            _dirty = new CellRect(0, 0, cellsX, cellsZ);
        }

        /// <summary>A grid of <paramref name="cellSize"/> cells covering a square map of <paramref name="mapSize"/> metres.</summary>
        public static OverlayClassGrid ForMap(float mapSize, float cellSize)
        {
            var cells = (int)math.ceil(mapSize / cellSize);
            return new OverlayClassGrid(float2.zero, cellSize, cells, cells);
        }

        /// <summary>World X/Z of the corner of cell (0, 0).</summary>
        public float2 Origin { get; }

        public float CellSize { get; }

        public int CellsX { get; }

        public int CellsZ { get; }

        /// <summary>Row-major (z × CellsX + x) class per cell.</summary>
        public byte[] Classes { get; }

        /// <summary>The cells written since the last <see cref="TakeDirty"/>.</summary>
        public CellRect Dirty => _dirty;

        public float2 SizeMetres => new float2(CellsX, CellsZ) * CellSize;

        public CellRect All => new CellRect(0, 0, CellsX, CellsZ);

        public byte this[int x, int z] => Classes[z * CellsX + x];

        /// <summary>The centre of a cell in world X/Z.</summary>
        public float2 CentreOf(int x, int z) => Origin + (new float2(x, z) + 0.5f) * CellSize;

        /// <summary>The cell a world point lies in, or false outside the grid.</summary>
        public bool CellAt(float2 world, out int x, out int z)
        {
            var c = (world - Origin) / CellSize;
            x = (int)math.floor(c.x);
            z = (int)math.floor(c.y);
            return x >= 0 && z >= 0 && x < CellsX && z < CellsZ;
        }

        /// <summary>The class at a world point (0 outside the grid).</summary>
        public byte ClassAt(float2 world) => CellAt(world, out var x, out var z) ? this[x, z] : (byte)0;

        /// <summary>The cells a world rectangle touches, clamped to the grid.</summary>
        public CellRect CellsCovering(float2 min, float2 max)
        {
            var a = (min - Origin) / CellSize;
            var b = (max - Origin) / CellSize;
            return new CellRect(math.clamp((int)math.floor(a.x), 0, CellsX), math.clamp((int)math.floor(a.y), 0, CellsZ),
                math.clamp((int)math.ceil(b.x), 0, CellsX), math.clamp((int)math.ceil(b.y), 0, CellsZ));
        }

        /// <summary>Writes one cell; marks it dirty only when the class changed.</summary>
        public void Set(int x, int z, byte value)
        {
            var i = z * CellsX + x;
            if (Classes[i] == value)
            {
                return;
            }

            Classes[i] = value;
            _dirty = _dirty.Union(new CellRect(x, z, x + 1, z + 1));
        }

        /// <summary>Clears every cell to no tint.</summary>
        public void Fill(byte value)
        {
            Array.Fill(Classes, value);
            MarkAllDirty();
        }

        public void MarkAllDirty() => _dirty = All;

        /// <summary>Adds <paramref name="cells"/> to the dirty rectangle, after writing <see cref="Classes"/> directly.</summary>
        public void MarkDirty(CellRect cells) => _dirty = _dirty.Union(cells);

        /// <summary>Returns the dirty rectangle and starts a new one.</summary>
        public CellRect TakeDirty()
        {
            var dirty = _dirty;
            _dirty = default;
            return dirty;
        }
    }
}
