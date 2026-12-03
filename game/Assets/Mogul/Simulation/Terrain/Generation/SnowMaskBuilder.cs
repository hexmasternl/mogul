using System;
using Mogul.Simulation.Snow;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>
    /// Builds the snow mask the snow shaders sample (design §9): R = susceptibility, G = standing base
    /// cover, B = ground steepness (<see cref="SnowCoverage.EncodeSteepness"/>, 30°–70° → 0–1). Square, covering the whole map, row 0 at the south edge, RGBA 8 bit.
    /// </summary>
    public static class SnowMaskBuilder
    {
        public const int DefaultSize = 1024;

        /// <summary>Wavelength of the valley's snow patches (m).</summary>
        public const float PatchWavelength = 140f;

        public static byte[] Build(GeneratedMap map, int size = DefaultSize)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            var settings = map.Settings;
            var cell = settings.MapSize / size;
            var count = size * size;
            var noiseValues = new float[count];
            var valleyWeight = new float[count];
            var valleyNoise = new System.Collections.Generic.List<float>(count / 4);
            var offset = TerrainNoise.Rng(settings.Seed, 211).NextFloat2(-5000f, 5000f);

            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    var i = z * size + x;
                    var p = new float2(x + 0.5f, z + 0.5f) * cell;
                    var q = p / PatchWavelength + offset;
                    var n = 0.6f * noise.snoise(q) + 0.3f * noise.snoise(q * 2.3f + 17.1f) + 0.1f * noise.snoise(q * 5.1f - 3.7f);
                    noiseValues[i] = n;
                    var weight = ValleyWeight(map.Regions, settings, p.x, p.y);
                    valleyWeight[i] = weight;
                    if (weight >= 1f)
                    {
                        valleyNoise.Add(n);
                    }
                }
            }

            // Histogram-equalise over the valley, so the share of valley showing snow equals the level c.
            valleyNoise.Sort();
            var bytes = new byte[count * 4];
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    var i = z * size + x;
                    var p = new float2(x + 0.5f, z + 0.5f) * cell;
                    var s = valleyNoise.Count > 0 ? Rank(valleyNoise, noiseValues[i]) : math.saturate(noiseValues[i] * 0.5f + 0.5f);
                    var groundBase = SnowCoverage.GroundBase(valleyWeight[i]);
                    var steepness = SnowCoverage.EncodeSteepness(map.Heights.SteepnessAt(p.x, p.y));
                    bytes[i * 4 + 0] = ToByte(s);
                    bytes[i * 4 + 1] = ToByte(groundBase);
                    bytes[i * 4 + 2] = ToByte(steepness);
                    bytes[i * 4 + 3] = 255;
                }
            }

            return bytes;
        }

        /// <summary>1 on the valley floor, falling to 0 over the lower half of the apron (the base area reads as snowed in); 0 on the mountain and the side ridges.</summary>
        public static float ValleyWeight(MapRegions regions, BaseMapSettings settings, float x, float z)
        {
            var side = math.saturate(regions.DistanceInsideSideMargins(x) / 60f);
            var above = regions.DistanceAboveValleyEdge(x, z);
            var apron = 1f - math.smoothstep(0f, settings.ApronDepth * 0.5f, above);
            return side * apron;
        }

        private static float Rank(System.Collections.Generic.List<float> sorted, float value)
        {
            var lo = 0;
            var hi = sorted.Count;
            while (lo < hi)
            {
                var mid = (lo + hi) >> 1;
                if (sorted[mid] < value)
                {
                    lo = mid + 1;
                }
                else
                {
                    hi = mid;
                }
            }

            return (lo + 0.5f) / (sorted.Count + 1f);
        }

        private static byte ToByte(float v) => (byte)math.clamp((int)math.round(math.saturate(v) * 255f), 0, 255);
    }
}
