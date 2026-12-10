using System;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>
    /// A planned light smoothing of a slope's ground (design §5): the change of every sample in <see cref="Region"/>,
    /// the area reshaped and the earth moved. Planning never changes the field; <see cref="ApplyTo"/> writes it.
    /// </summary>
    public sealed class SlopeSmoothingPlan
    {
        internal SlopeSmoothingPlan(SampleRect region, float[] deltas, float spacing)
        {
            Region = region;
            Deltas = deltas;
            Spacing = spacing;
            var cellArea = spacing * spacing;
            foreach (var d in deltas)
            {
                var change = math.abs(d);
                if (change > SlopeSmoothing.MovedThreshold)
                {
                    ReshapedArea += cellArea;
                    EarthMoved += change * cellArea;
                }

                MaxChange = math.max(MaxChange, change);
            }
        }

        /// <summary>No ground change at all.</summary>
        public static SlopeSmoothingPlan None { get; } = new SlopeSmoothingPlan(new SampleRect(0, 0, 0, 0), Array.Empty<float>(), 1f);

        /// <summary>The samples that may change (sample indices).</summary>
        public SampleRect Region { get; }

        /// <summary>The change of each sample in <see cref="Region"/> (m, row by row, x fastest).</summary>
        public float[] Deltas { get; }

        public float Spacing { get; }

        /// <summary>Ground area that moves (m²): samples that change by more than a centimetre.</summary>
        public float ReshapedArea { get; }

        /// <summary>Earth moved: the sum of all changes times the cell area (m³).</summary>
        public float EarthMoved { get; }

        /// <summary>The largest change of any sample (m).</summary>
        public float MaxChange { get; }

        public bool IsEmpty => ReshapedArea <= 0f;

        /// <summary>The planned change at a sample, 0 outside <see cref="Region"/>.</summary>
        public float DeltaAt(int x, int z) =>
            Region.Contains(x, z) ? Deltas[(z - Region.YMin) * Region.Width + (x - Region.XMin)] : 0f;

        /// <summary>The ground altitude at a map point as it would be after smoothing (bilinear, like <see cref="HeightField.AltitudeAt"/>).</summary>
        public float AltitudeAfter(HeightField field, float x, float z)
        {
            var gx = math.clamp(x / field.Spacing, 0f, field.SizeX - 1);
            var gz = math.clamp(z / field.Spacing, 0f, field.SizeZ - 1);
            var x0 = math.min((int)gx, field.SizeX - 2);
            var z0 = math.min((int)gz, field.SizeZ - 2);
            var fx = gx - x0;
            var fz = gz - z0;
            var a = field[x0, z0] + DeltaAt(x0, z0);
            var b = field[x0 + 1, z0] + DeltaAt(x0 + 1, z0);
            var c = field[x0, z0 + 1] + DeltaAt(x0, z0 + 1);
            var d = field[x0 + 1, z0 + 1] + DeltaAt(x0 + 1, z0 + 1);
            return math.lerp(math.lerp(a, b, fx), math.lerp(c, d, fx), fz);
        }

        /// <summary>Writes the changes into <paramref name="field"/>.</summary>
        public void ApplyTo(HeightField field)
        {
            for (var z = 0; z < Region.Height; z++)
            {
                for (var x = 0; x < Region.Width; x++)
                {
                    field[Region.XMin + x, Region.YMin + z] += Deltas[z * Region.Width + x];
                }
            }
        }
    }

    /// <summary>
    /// The light smoothing a slope gets when it is built (design §5, slope-network "Building smooths bumpy ground
    /// only"): the ground is compared with a Gaussian blur of itself; where it differs by more than 0.5 m it moves
    /// towards the blur (fully from 1 m, at most 2 m), inside the outline and fading out over a 6 m band beyond
    /// it. It removes bumps; it never regrades the slope's overall steepness.
    /// </summary>
    public static class SlopeSmoothing
    {
        /// <summary>Standard deviation of the blur (m).</summary>
        public const float Sigma = 3f;

        /// <summary>Differences up to this are left alone (m).</summary>
        public const float BumpThreshold = 0.5f;

        /// <summary>From this difference on the ground moves all the way to the blur (m); in between it eases in.</summary>
        public const float FullFrom = 1f;

        /// <summary>No sample changes by more than this (m).</summary>
        public const float MaxChange = 2f;

        /// <summary>The change fades to nothing over this distance outside the outline (m).</summary>
        public const float BlendBand = 6f;

        /// <summary>Changes smaller than this do not count as reshaped ground (m).</summary>
        public const float MovedThreshold = 0.01f;

        /// <summary>Plans the smoothing of a strip alone, its changes scaled by <paramref name="scale"/> (0–1).</summary>
        public static SlopeSmoothingPlan Plan(HeightField field, SlopeOutline outline, float scale = 1f) =>
            Plan(field, new SlopeArea(outline ?? throw new ArgumentNullException(nameof(outline))), scale);

        /// <summary>
        /// Plans the smoothing of <paramref name="area"/> (strip and zones), its changes scaled by <paramref name="scale"/>
        /// (0–1). The ground under the area's lift footprints keeps its height.
        /// </summary>
        public static SlopeSmoothingPlan Plan(HeightField field, SlopeArea area, float scale = 1f)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (area == null)
            {
                throw new ArgumentNullException(nameof(area));
            }

            if (scale <= 0f)
            {
                return SlopeSmoothingPlan.None;
            }

            var spacing = field.Spacing;
            var x0 = math.max(0, (int)math.floor((area.Min.x - BlendBand) / spacing));
            var z0 = math.max(0, (int)math.floor((area.Min.y - BlendBand) / spacing));
            var x1 = math.min(field.SizeX - 1, (int)math.ceil((area.Max.x + BlendBand) / spacing));
            var z1 = math.min(field.SizeZ - 1, (int)math.ceil((area.Max.y + BlendBand) / spacing));
            if (x1 < x0 || z1 < z0)
            {
                return SlopeSmoothingPlan.None;
            }

            var region = new SampleRect(x0, z0, x1 - x0 + 1, z1 - z0 + 1);
            var target = Blur(field, region);
            var deltas = new float[region.Width * region.Height];
            for (var z = 0; z < region.Height; z++)
            {
                for (var x = 0; x < region.Width; x++)
                {
                    var gx = region.XMin + x;
                    var gz = region.YMin + z;
                    var p = new float2(gx * spacing, gz * spacing);
                    var beyond = area.Beyond(p);
                    if (beyond >= BlendBand)
                    {
                        continue;
                    }

                    var weight = (beyond <= 0f ? 1f : 1f - math.smoothstep(0f, BlendBand, beyond)) * area.FixedWeight(p);
                    var i = z * region.Width + x;
                    var diff = target[i] - field[gx, gz];
                    var amount = diff * math.smoothstep(BumpThreshold, FullFrom, math.abs(diff));
                    deltas[i] = math.clamp(amount, -MaxChange, MaxChange) * weight * math.saturate(scale);
                }
            }

            return new SlopeSmoothingPlan(region, deltas, spacing);
        }

        /// <summary>A separable Gaussian blur of the field over <paramref name="region"/> (samples outside the map clamp to its edge).</summary>
        private static float[] Blur(HeightField field, SampleRect region)
        {
            var radius = (int)math.ceil(2f * Sigma / field.Spacing);
            var kernel = new float[2 * radius + 1];
            var sum = 0f;
            for (var k = -radius; k <= radius; k++)
            {
                var d = k * field.Spacing;
                kernel[k + radius] = math.exp(-d * d / (2f * Sigma * Sigma));
                sum += kernel[k + radius];
            }

            for (var k = 0; k < kernel.Length; k++)
            {
                kernel[k] /= sum;
            }

            // Horizontal pass over the region widened by the radius in z, then the vertical pass.
            var rows = region.Height + 2 * radius;
            var horizontal = new float[region.Width * rows];
            for (var r = 0; r < rows; r++)
            {
                var gz = region.YMin - radius + r;
                for (var x = 0; x < region.Width; x++)
                {
                    var gx = region.XMin + x;
                    var v = 0f;
                    for (var k = -radius; k <= radius; k++)
                    {
                        v += kernel[k + radius] * field.Sample(gx + k, gz);
                    }

                    horizontal[r * region.Width + x] = v;
                }
            }

            var result = new float[region.Width * region.Height];
            for (var z = 0; z < region.Height; z++)
            {
                for (var x = 0; x < region.Width; x++)
                {
                    var v = 0f;
                    for (var k = -radius; k <= radius; k++)
                    {
                        v += kernel[k + radius] * horizontal[(z + radius + k) * region.Width + x];
                    }

                    result[z * region.Width + x] = v;
                }
            }

            return result;
        }
    }
}
