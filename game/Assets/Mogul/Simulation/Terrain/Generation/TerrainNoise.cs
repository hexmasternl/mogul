using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>Seeded noise helpers on top of Unity.Mathematics simplex noise. Deterministic for a given seed.</summary>
    public static class TerrainNoise
    {
        /// <summary>A random stream derived from the map seed and a per-purpose channel.</summary>
        public static Random Rng(int seed, uint channel)
        {
            var hash = math.hash(new uint2((uint)seed, channel));
            return new Random(hash == 0 ? 1u : hash);
        }

        /// <summary>Fractal simplex noise, roughly in [−1, 1].</summary>
        public static float Fbm(float2 p, int octaves, float lacunarity = 2f, float gain = 0.5f)
        {
            var sum = 0f;
            var amp = 1f;
            var norm = 0f;
            for (var i = 0; i < octaves; i++)
            {
                sum += amp * noise.snoise(p);
                norm += amp;
                amp *= gain;
                p = p * lacunarity + new float2(17.13f, -9.71f);
            }

            return sum / norm;
        }

        /// <summary>Ridged multifractal noise in [0, 1]: sharp crests, rounded valleys.</summary>
        public static float Ridged(float2 p, int octaves, float lacunarity = 2.03f, float gain = 0.5f)
        {
            var sum = 0f;
            var amp = 1f;
            var norm = 0f;
            var weight = 1f;
            for (var i = 0; i < octaves; i++)
            {
                var n = 1f - math.abs(noise.snoise(p));
                n *= n;
                n *= weight;
                weight = math.saturate(n * 1.6f);
                sum += amp * n;
                norm += amp;
                amp *= gain;
                p = p * lacunarity + new float2(-31.7f, 23.3f);
            }

            return sum / norm;
        }

        /// <summary>Polynomial smooth maximum; <paramref name="k"/> is the blend width in the same units.</summary>
        public static float SmoothMax(float a, float b, float k)
        {
            if (k <= 0f)
            {
                return math.max(a, b);
            }

            var h = math.max(k - math.abs(a - b), 0f) / k;
            return math.max(a, b) + h * h * k * 0.25f;
        }
    }
}
