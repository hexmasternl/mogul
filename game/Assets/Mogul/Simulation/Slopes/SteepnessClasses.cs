using System.Collections.Generic;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>
    /// The steepness overlay's classes (map-overlays spec "Steepness overlay", game-ui-map-overlays design §2): the piste
    /// colour a slope would get on each 8 m cell, measured over the slope creator's 30 m window with its limits, plus
    /// "too steep" over 38°. Classes are worked out once per game, a budget of cells per frame, and again only in the
    /// rectangle of a terrain edit. Class = band + 1 of <see cref="OverlayLegends.Steepness"/>; 0 = not worked out yet.
    /// </summary>
    public sealed class SteepnessClasses
    {
        public const float CellSize = 8f;

        public const byte Unknown = 0;
        public const byte Green = 1;
        public const byte Blue = 2;
        public const byte Red = 3;
        public const byte Black = 4;
        public const byte TooSteep = 5;

        private readonly HeightField _field;
        private readonly List<CellRect> _pending = new List<CellRect>();
        private int _row;
        private int _column;

        public SteepnessClasses(HeightField field, float mapSize = MapAltitude.MapSize)
        {
            _field = field;
            CellsX = CellsZ = (int)math.ceil(mapSize / CellSize);
            Raw = new byte[CellsX * CellsZ];
            _pending.Add(new CellRect(0, 0, CellsX, CellsZ));
            _row = 0;
            _column = 0;
        }

        public HeightField Field => _field;

        public int CellsX { get; }

        public int CellsZ { get; }

        /// <summary>The class per cell, row-major; <see cref="Unknown"/> until worked out.</summary>
        public byte[] Raw { get; }

        /// <summary>Whether every cell has its class.</summary>
        public bool IsComplete => _pending.Count == 0;

        /// <summary>Cells worked out since this object was made (tests: an edit reclassifies only its rectangle).</summary>
        public long Computed { get; private set; }

        /// <summary>The cells still to work out.</summary>
        public IReadOnlyList<CellRect> Pending => _pending;

        /// <summary>The class of a steepness: the slope creator's piste colour, or too steep over 38°.</summary>
        public static byte Classify(float degrees) =>
            degrees > SlopeLimits.MaxSteepness ? TooSteep : (byte)((int)SlopeProfile.Classify(degrees) + 1);

        /// <summary>The steepness at a cell's centre, as the slope creator measures it.</summary>
        public float SteepnessOfCell(int x, int z) =>
            _field.SteepnessAt((x + 0.5f) * CellSize, (z + 0.5f) * CellSize, SlopeLimits.SteepnessWindow);

        /// <summary>The cells a height-field sample rectangle changes, widened by half the steepness window.</summary>
        public CellRect CellsOf(Mogul.Simulation.Terrain.Editing.SampleRect samples)
        {
            var reach = SlopeLimits.SteepnessWindow * 0.5f;
            var min = new float2(samples.XMin, samples.YMin) * _field.Spacing - reach;
            var max = new float2(samples.XMax, samples.YMax) * _field.Spacing + reach;
            return new CellRect(math.clamp((int)math.floor(min.x / CellSize), 0, CellsX), math.clamp((int)math.floor(min.y / CellSize), 0, CellsZ),
                math.clamp((int)math.ceil(max.x / CellSize), 0, CellsX), math.clamp((int)math.ceil(max.y / CellSize), 0, CellsZ));
        }

        /// <summary>Forgets the classes in <paramref name="cells"/> so the next <see cref="Step"/> works them out again.</summary>
        public void Invalidate(CellRect cells)
        {
            if (cells.IsEmpty)
            {
                return;
            }

            for (var z = cells.ZMin; z < cells.ZMax; z++)
            {
                System.Array.Clear(Raw, z * CellsX + cells.XMin, cells.Width);
            }

            _pending.Insert(0, cells); // edits first: they are where the player looks
            _row = cells.ZMin;
            _column = cells.XMin;
        }

        /// <summary>
        /// Works out up to <paramref name="budget"/> cells, writing each to <paramref name="target"/> as its class inside the
        /// play area (<paramref name="mask"/> 1) and 0 outside. Returns the cells done.
        /// </summary>
        public int Step(int budget, OverlayClassGrid target, byte[] mask)
        {
            var done = 0;
            while (done < budget && _pending.Count > 0)
            {
                var rect = _pending[0];
                if (_row < rect.ZMin || _row >= rect.ZMax || _column < rect.XMin || _column >= rect.XMax)
                {
                    _row = rect.ZMin;
                    _column = rect.XMin;
                }

                var i = _row * CellsX + _column;
                var inside = mask == null || mask[i] != 0;
                if (inside && Raw[i] == Unknown) // outside the play area nothing is shown, so nothing is worked out
                {
                    Raw[i] = Classify(SteepnessOfCell(_column, _row));
                    Computed++;
                    done++;
                }

                target?.Set(_column, _row, inside ? Raw[i] : (byte)0);
                if (++_column >= rect.XMax)
                {
                    _column = rect.XMin;
                    if (++_row >= rect.ZMax)
                    {
                        _pending.RemoveAt(0);
                        if (_pending.Count > 0)
                        {
                            _row = _pending[0].ZMin;
                            _column = _pending[0].XMin;
                        }
                    }
                }
            }

            return done;
        }

        /// <summary>Walks the whole map again (after the play area grew): known cells are only rewritten, new ones worked out.</summary>
        public void Requeue()
        {
            _pending.Add(new CellRect(0, 0, CellsX, CellsZ));
        }

        /// <summary>Works out every remaining cell now.</summary>
        public void Complete(OverlayClassGrid target, byte[] mask)
        {
            while (!IsComplete)
            {
                Step(int.MaxValue, target, mask);
            }
        }

        /// <summary>Writes the known classes to <paramref name="target"/> masked by the play area (after a reveal).</summary>
        public void WriteAll(OverlayClassGrid target, byte[] mask)
        {
            for (var z = 0; z < CellsZ; z++)
            {
                var row = z * CellsX;
                for (var x = 0; x < CellsX; x++)
                {
                    target.Set(x, z, mask == null || mask[row + x] != 0 ? Raw[row + x] : (byte)0);
                }
            }
        }
    }
}
