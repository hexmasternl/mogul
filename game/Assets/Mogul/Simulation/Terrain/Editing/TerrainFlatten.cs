using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Editing
{
    /// <summary>
    /// The tunable limits of Flatten surface (game-play-terrain-editor design §1, §2, §7): the mask sizes, the blend
    /// band and the depth limit.
    /// </summary>
    public readonly struct FlattenLimits
    {
        public FlattenLimits(float defaultSide, float bandMin, float bandMax, float maxDepth, float bandPerDepth, float maxBandSteepnessDegrees)
        {
            DefaultSide = defaultSide;
            BandMin = bandMin;
            BandMax = bandMax;
            MaxDepth = maxDepth;
            BandPerDepth = bandPerDepth;
            MaxBandSteepnessDegrees = maxBandSteepnessDegrees;
        }

        /// <summary>4–20 m in 2 m steps, then 24–80 m in 4 m steps: 24 sizes.</summary>
        public static readonly float[] Sizes = BuildSizes();

        public static FlattenLimits Default => new FlattenLimits(16f, 6f, 30f, 8f, 2.5f, 30f);

        public float MinSide => Sizes[0];

        public float MaxSide => Sizes[Sizes.Length - 1];

        /// <summary>The square's side when the editor opens (metres).</summary>
        public float DefaultSide { get; }

        /// <summary>The blend band is never narrower than this (metres).</summary>
        public float BandMin { get; }

        /// <summary>The blend band is never wider than this (metres).</summary>
        public float BandMax { get; }

        /// <summary>A flatten that raises or lowers any ground point by more than this is refused (metres).</summary>
        public float MaxDepth { get; }

        /// <summary>The band is at least this many times the deepest change in the square wide.</summary>
        public float BandPerDepth { get; }

        /// <summary>The band widens (up to <see cref="BandMax"/>) until no point in it is steeper than this or than the original ground.</summary>
        public float MaxBandSteepnessDegrees { get; }

        /// <summary>The next size up from <paramref name="side"/>, clamped at the largest.</summary>
        public static float Larger(float side) => Sizes[math.min(IndexOf(side) + 1, Sizes.Length - 1)];

        /// <summary>The next size down from <paramref name="side"/>, clamped at the smallest.</summary>
        public static float Smaller(float side) => Sizes[math.max(IndexOf(side) - 1, 0)];

        /// <summary>Moves <paramref name="steps"/> entries along the size list (negative: smaller), clamped at both ends.</summary>
        public static float Step(float side, int steps) => Sizes[math.clamp(IndexOf(side) + steps, 0, Sizes.Length - 1)];

        /// <summary>The index of the size nearest to <paramref name="side"/>.</summary>
        public static int IndexOf(float side)
        {
            var best = 0;
            for (var i = 1; i < Sizes.Length; i++)
            {
                if (math.abs(Sizes[i] - side) < math.abs(Sizes[best] - side))
                {
                    best = i;
                }
            }

            return best;
        }

        private static float[] BuildSizes()
        {
            var sizes = new System.Collections.Generic.List<float>();
            for (var s = 4; s <= 20; s += 2)
            {
                sizes.Add(s);
            }

            for (var s = 24; s <= 80; s += 4)
            {
                sizes.Add(s);
            }

            return sizes.ToArray();
        }
    }

    /// <summary>
    /// A planned flatten (design §1): the square (centre snapped to a sample, side to whole cells), the blend band,
    /// the new heights of the rectangle they touch, the flat height and the earth moved. Planning never changes the
    /// field; <see cref="ApplyTo"/> writes the rectangle.
    /// </summary>
    public sealed class FlattenPlan
    {
        internal FlattenPlan(float2 centre, float side, float band, SampleRect region, float[] heights, float flatHeight,
            float cut, float fill, float deepestChange, bool outsideMap, float spacing)
        {
            Centre = centre;
            Side = side;
            Band = band;
            Region = region;
            Heights = heights;
            FlatHeight = flatHeight;
            Cut = cut;
            Fill = fill;
            DeepestChange = deepestChange;
            OutsideMap = outsideMap;
            Spacing = spacing;
        }

        /// <summary>Map position (x, z) of the square's centre, on a sample.</summary>
        public float2 Centre { get; }

        /// <summary>The square's side in metres (whole cells).</summary>
        public float Side { get; }

        /// <summary>The blend band's width in metres.</summary>
        public float Band { get; }

        /// <summary>The samples the flatten writes (square plus band, clipped to the map), in sample indices.</summary>
        public SampleRect Region { get; }

        /// <summary>The new heights of <see cref="Region"/>, row by row (x fastest).</summary>
        public float[] Heights { get; }

        /// <summary>The altitude the square is levelled to: the mean of the original samples in it.</summary>
        public float FlatHeight { get; }

        /// <summary>Volume of ground removed (m³).</summary>
        public float Cut { get; }

        /// <summary>Volume of ground added (m³).</summary>
        public float Fill { get; }

        /// <summary>Earth moved: cut plus fill (m³).</summary>
        public float Volume => Cut + Fill;

        /// <summary>The largest change of any sample, up or down (metres).</summary>
        public float DeepestChange { get; }

        /// <summary>True when the square or its band reaches past the map's edge.</summary>
        public bool OutsideMap { get; }

        public float Spacing { get; }

        public float HalfSide => Side * 0.5f;

        /// <summary>The square plus band as a map-metre box (may reach past the map).</summary>
        public void Bounds(out float2 min, out float2 max)
        {
            var reach = HalfSide + Band;
            min = Centre - reach;
            max = Centre + reach;
        }

        /// <summary>Distance (metres) from a map point to the square; 0 inside.</summary>
        public float DistanceToSquare(float2 p)
        {
            var d = math.max(math.abs(p - Centre) - HalfSide, 0f);
            return math.length(d);
        }

        /// <summary>True for a point inside the square or its blend band (what a flatten clears).</summary>
        public bool Affects(float2 p) => DistanceToSquare(p) <= Band;

        /// <summary>The planned height of the sample at grid (x, z), or NaN outside <see cref="Region"/>.</summary>
        public float HeightAt(int x, int z) =>
            Region.Contains(x, z) ? Heights[(z - Region.YMin) * Region.Width + (x - Region.XMin)] : float.NaN;

        /// <summary>Writes the planned heights into <paramref name="field"/> (only the samples in <see cref="Region"/>).</summary>
        public void ApplyTo(HeightField field)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            for (var z = 0; z < Region.Height; z++)
            {
                Array.Copy(Heights, z * Region.Width, field.Heights, (Region.YMin + z) * field.SizeX + Region.XMin, Region.Width);
            }
        }
    }

    /// <summary>An integer rectangle of samples (Simulation cannot use UnityEngine.SampleRect).</summary>
    public readonly struct SampleRect : IEquatable<SampleRect>
    {
        public SampleRect(int xMin, int yMin, int width, int height)
        {
            XMin = xMin;
            YMin = yMin;
            Width = width;
            Height = height;
        }

        public int XMin { get; }

        /// <summary>The first row (map z).</summary>
        public int YMin { get; }

        public int Width { get; }

        public int Height { get; }

        public int XMax => XMin + Width;

        public int YMax => YMin + Height;

        public bool Contains(int x, int y) => x >= XMin && x < XMax && y >= YMin && y < YMax;

        public bool Equals(SampleRect other) => XMin == other.XMin && YMin == other.YMin && Width == other.Width && Height == other.Height;

        public override bool Equals(object obj) => obj is SampleRect other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(XMin, YMin, Width, Height);

        public override string ToString() => $"({XMin}, {YMin}, {Width} × {Height})";
    }

    /// <summary>The ground heights a levelling reads, by sample index (the reader clamps to the map's edge).</summary>
    public delegate float HeightSampler(int x, int z);

    /// <summary>The area a flatten or a station levelling makes level: its distance function and its extent.</summary>
    internal interface ILevelArea
    {
        /// <summary>Distance (metres) from a map point to the area; 0 inside.</summary>
        float Distance(float2 p);

        /// <summary>The area's bounding box in map metres.</summary>
        void Bounds(out float2 min, out float2 max);

        /// <summary>Half the area's shorter side: the blend band's starting width.</summary>
        float HalfShortSide { get; }
    }

    /// <summary>What levelling an area produced: the region it writes, its new heights, the band and the earth moved.</summary>
    internal readonly struct LevelOutcome
    {
        public LevelOutcome(SampleRect region, float[] heights, float flat, float band, float cut, float fill, float deepest, bool outside)
        {
            Region = region;
            Heights = heights;
            Flat = flat;
            Band = band;
            Cut = cut;
            Fill = fill;
            Deepest = deepest;
            Outside = outside;
        }

        public SampleRect Region { get; }

        public float[] Heights { get; }

        public float Flat { get; }

        public float Band { get; }

        public float Cut { get; }

        public float Fill { get; }

        public float Deepest { get; }

        public bool Outside { get; }

        public float HeightAt(int x, int z) =>
            Region.Contains(x, z) ? Heights[(z - Region.YMin) * Region.Width + (x - Region.XMin)] : float.NaN;
    }

    /// <summary>A north-aligned square around a sample (the manual Flatten surface mask).</summary>
    internal readonly struct SquareArea : ILevelArea
    {
        private readonly float2 _centre;
        private readonly float _half;

        public SquareArea(float2 centre, float half)
        {
            _centre = centre;
            _half = half;
        }

        public float HalfShortSide => _half;

        public float Distance(float2 p) => math.length(math.max(math.abs(p - _centre) - _half, 0f));

        public void Bounds(out float2 min, out float2 max)
        {
            min = _centre - _half;
            max = _centre + _half;
        }
    }

    /// <summary>
    /// Flatten surface maths (game-play-terrain-editor design §1): pure and deterministic, so a list of applied
    /// flattens replays to the same ground. The height and band code works on any <see cref="ILevelArea"/>, so the
    /// manual square and a lift station's oriented rectangle (lift-station-levelling) share it.
    /// </summary>
    public static class TerrainFlatten
    {
        /// <summary>Plans a flatten of a <paramref name="side"/> m square centred near <paramref name="centre"/>; changes nothing.</summary>
        public static FlattenPlan Plan(HeightField field, float2 centre, float side, FlattenLimits limits)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            var spacing = field.Spacing;
            var cells = math.max(1, (int)math.round(side / spacing));
            side = cells * spacing;
            var cx = math.clamp((int)math.round(centre.x / spacing), 0, field.SizeX - 1);
            var cz = math.clamp((int)math.round(centre.y / spacing), 0, field.SizeZ - 1);
            var snapped = new float2(cx * spacing, cz * spacing);
            var o = Level(field.SizeX, field.SizeZ, spacing, field.Sample, new SquareArea(snapped, side * 0.5f), limits);
            return new FlattenPlan(snapped, side, o.Band, o.Region, o.Heights, o.Flat, o.Cut, o.Fill, o.Deepest, o.Outside, spacing);
        }

        /// <summary>
        /// Levels <paramref name="area"/> to the mean of the samples inside it and eases the ground back across a blend
        /// band: half the shorter side, at least the minimum, wider for deep changes, then wider still (to the maximum)
        /// until no point in it is steeper than the cap or the ground it replaces. Reads through
        /// <paramref name="sample"/>, which must clamp to the map's edge; changes nothing.
        /// </summary>
        internal static LevelOutcome Level(int sizeX, int sizeZ, float spacing, HeightSampler sample, ILevelArea area, FlattenLimits limits)
        {
            area.Bounds(out var amin, out var amax);
            var ax0 = (int)math.floor(amin.x / spacing + 1e-4f);
            var az0 = (int)math.floor(amin.y / spacing + 1e-4f);
            var ax1 = (int)math.ceil(amax.x / spacing - 1e-4f);
            var az1 = (int)math.ceil(amax.y / spacing - 1e-4f);

            // Flat height: the mean of the original samples inside the area.
            var sum = 0.0;
            var count = 0;
            for (var z = az0; z <= az1; z++)
            {
                for (var x = ax0; x <= ax1; x++)
                {
                    if (Inside(area, x, z, spacing))
                    {
                        sum += sample(x, z);
                        count++;
                    }
                }
            }

            if (count == 0)
            {
                var c = (amin + amax) * 0.5f / spacing;
                sum = sample((int)math.round(c.x), (int)math.round(c.y));
                count = 1;
            }

            var flat = (float)(sum / count);
            var deepestInArea = 0f;
            for (var z = az0; z <= az1; z++)
            {
                for (var x = ax0; x <= ax1; x++)
                {
                    if (Inside(area, x, z, spacing))
                    {
                        deepestInArea = math.max(deepestInArea, math.abs(sample(x, z) - flat));
                    }
                }
            }

            var band = math.clamp(math.max(math.max(area.HalfShortSide, limits.BandMin), limits.BandPerDepth * deepestInArea), limits.BandMin, limits.BandMax);
            var cap = math.tan(math.radians(limits.MaxBandSteepnessDegrees));
            LevelOutcome outcome;
            while (true)
            {
                outcome = Build(sizeX, sizeZ, spacing, sample, area, band, flat);
                if (band >= limits.BandMax
                    || MaxGradient(outcome, spacing, sample, area, true) <= math.max(cap, MaxGradient(outcome, spacing, sample, area, false)) + 1e-4f)
                {
                    break;
                }

                band = math.min(band + spacing, limits.BandMax);
            }

            return outcome;
        }

        private static bool Inside(ILevelArea area, int x, int z, float spacing) => area.Distance(new float2(x, z) * spacing) <= 1e-4f;

        private static LevelOutcome Build(int sizeX, int sizeZ, float spacing, HeightSampler sample, ILevelArea area, float band, float flat)
        {
            area.Bounds(out var amin, out var amax);
            var x0 = (int)math.floor((amin.x - band) / spacing + 1e-4f);
            var z0 = (int)math.floor((amin.y - band) / spacing + 1e-4f);
            var x1 = (int)math.ceil((amax.x + band) / spacing - 1e-4f);
            var z1 = (int)math.ceil((amax.y + band) / spacing - 1e-4f);
            var outside = x0 < 0 || z0 < 0 || x1 > sizeX - 1 || z1 > sizeZ - 1;
            x0 = math.max(x0, 0);
            z0 = math.max(z0, 0);
            x1 = math.min(x1, sizeX - 1);
            z1 = math.min(z1, sizeZ - 1);
            var region = new SampleRect(x0, z0, x1 - x0 + 1, z1 - z0 + 1);
            var heights = new float[region.Width * region.Height];
            var cellArea = spacing * spacing;
            var cut = 0f;
            var fill = 0f;
            var deepest = 0f;
            for (var z = z0; z <= z1; z++)
            {
                for (var x = x0; x <= x1; x++)
                {
                    var original = sample(x, z);
                    var d = area.Distance(new float2(x, z) * spacing);
                    var h = d <= 1e-4f ? flat : d >= band ? original : math.lerp(flat, original, math.smoothstep(0f, band, d));
                    heights[(z - z0) * region.Width + (x - x0)] = h;
                    var change = h - original;
                    if (change > 0f)
                    {
                        fill += change * cellArea;
                    }
                    else
                    {
                        cut -= change * cellArea;
                    }

                    deepest = math.max(deepest, math.abs(change));
                }
            }

            return new LevelOutcome(region, heights, flat, band, cut, fill, deepest, outside);
        }

        /// <summary>The steepest gradient (rise over run) between neighbouring samples in the band, planned or original.</summary>
        private static float MaxGradient(in LevelOutcome plan, float spacing, HeightSampler sample, ILevelArea area, bool planned)
        {
            var r = plan.Region;
            var max = 0f;
            for (var z = r.YMin; z < r.YMax - 1; z++)
            {
                for (var x = r.XMin; x < r.XMax - 1; x++)
                {
                    var d = area.Distance(new float2(x, z) * spacing);
                    if (d <= 1e-4f || d > plan.Band)
                    {
                        continue;
                    }

                    var h = planned ? plan.HeightAt(x, z) : sample(x, z);
                    var hx = planned ? plan.HeightAt(x + 1, z) : sample(x + 1, z);
                    var hz = planned ? plan.HeightAt(x, z + 1) : sample(x, z + 1);
                    var gx = (hx - h) / spacing;
                    var gz = (hz - h) / spacing;
                    max = math.max(max, math.sqrt(gx * gx + gz * gz));
                }
            }

            return max;
        }
    }
}
