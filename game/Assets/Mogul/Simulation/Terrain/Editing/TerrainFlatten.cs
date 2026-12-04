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

    /// <summary>
    /// Flatten surface maths (game-play-terrain-editor design §1): pure and deterministic, so a list of applied
    /// flattens replays to the same ground.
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
            var half = side * 0.5f;
            var cx = math.clamp((int)math.round(centre.x / spacing), 0, field.SizeX - 1);
            var cz = math.clamp((int)math.round(centre.y / spacing), 0, field.SizeZ - 1);
            var snapped = new float2(cx * spacing, cz * spacing);

            // Flat height: the mean of the original samples inside the square.
            var inner = (int)math.floor(half / spacing + 1e-4f);
            var sum = 0.0;
            var count = 0;
            var deepestInSquare = 0f;
            for (var z = cz - inner; z <= cz + inner; z++)
            {
                for (var x = cx - inner; x <= cx + inner; x++)
                {
                    sum += field.Sample(x, z);
                    count++;
                }
            }

            var flat = (float)(sum / count);
            for (var z = cz - inner; z <= cz + inner; z++)
            {
                for (var x = cx - inner; x <= cx + inner; x++)
                {
                    deepestInSquare = math.max(deepestInSquare, math.abs(field.Sample(x, z) - flat));
                }
            }

            // Band: half the side, at least the minimum, wider for deep changes, then wider still (to the maximum)
            // until no point in it is steeper than the cap or the ground it replaces.
            var band = math.clamp(math.max(math.max(half, limits.BandMin), limits.BandPerDepth * deepestInSquare), limits.BandMin, limits.BandMax);
            var cap = math.tan(math.radians(limits.MaxBandSteepnessDegrees));
            FlattenPlan plan;
            while (true)
            {
                plan = Build(field, snapped, cx, cz, side, band, flat);
                if (band >= limits.BandMax || MaxGradient(plan, field, true) <= math.max(cap, MaxGradient(plan, field, false)) + 1e-4f)
                {
                    break;
                }

                band = math.min(band + spacing, limits.BandMax);
            }

            return plan;
        }

        private static FlattenPlan Build(HeightField field, float2 centre, int cx, int cz, float side, float band, float flat)
        {
            var spacing = field.Spacing;
            var half = side * 0.5f;
            var reach = (int)math.ceil((half + band) / spacing - 1e-4f);
            var x0 = cx - reach;
            var z0 = cz - reach;
            var x1 = cx + reach;
            var z1 = cz + reach;
            var outside = x0 < 0 || z0 < 0 || x1 > field.SizeX - 1 || z1 > field.SizeZ - 1;
            x0 = math.max(x0, 0);
            z0 = math.max(z0, 0);
            x1 = math.min(x1, field.SizeX - 1);
            z1 = math.min(z1, field.SizeZ - 1);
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
                    var original = field[x, z];
                    var d = math.length(math.max(math.abs(new float2(x - cx, z - cz) * spacing) - half, 0f));
                    var h = d <= 0f ? flat : d >= band ? original : math.lerp(flat, original, math.smoothstep(0f, band, d));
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

            return new FlattenPlan(centre, side, band, region, heights, flat, cut, fill, deepest, outside, spacing);
        }

        /// <summary>The steepest gradient (rise over run) between neighbouring samples in the band, planned or original.</summary>
        private static float MaxGradient(FlattenPlan plan, HeightField field, bool planned)
        {
            var r = plan.Region;
            var spacing = plan.Spacing;
            var cx = (int)math.round(plan.Centre.x / spacing);
            var cz = (int)math.round(plan.Centre.y / spacing);
            var max = 0f;
            for (var z = r.YMin; z < r.YMax - 1; z++)
            {
                for (var x = r.XMin; x < r.XMax - 1; x++)
                {
                    var d = math.length(math.max(math.abs(new float2(x - cx, z - cz) * spacing) - plan.HalfSide, 0f));
                    if (d <= 0f || d > plan.Band)
                    {
                        continue;
                    }

                    var h = planned ? plan.HeightAt(x, z) : field[x, z];
                    var hx = planned ? plan.HeightAt(x + 1, z) : field[x + 1, z];
                    var hz = planned ? plan.HeightAt(x, z + 1) : field[x, z + 1];
                    var gx = (hx - h) / spacing;
                    var gz = (hz - h) / spacing;
                    max = math.max(max, math.sqrt(gx * gx + gz * gz));
                }
            }

            return max;
        }
    }
}
