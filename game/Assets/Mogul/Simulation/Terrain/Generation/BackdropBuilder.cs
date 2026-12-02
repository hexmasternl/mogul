using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>
    /// The distant ridges around the map (design §6, <c>Backdrop.asset</c>): a low-poly ring about 8 km from
    /// the map centre, rising behind the map so its edges never show against the sky. Plain mesh data in world
    /// space (Y = metres above the valley floor); triangles face the map.
    /// </summary>
    public static class BackdropBuilder
    {
        public const int Segments = 160;

        private static readonly float[] RingRadius = { 6400f, 7300f, 8000f, 8800f, 9800f };
        private static readonly float[] RingShare = { -0.05f, 0.45f, 1f, 0.7f, 0.15f };

        public static (float3[] vertices, int[] triangles) Build(BaseMapSettings settings)
        {
            var centre = new float2(settings.MapSize * 0.5f, settings.MapSize * 0.5f);
            var rng = TerrainNoise.Rng(settings.Seed, 307);
            var offset = rng.NextFloat2(-1000f, 1000f);
            var rings = RingRadius.Length;
            var vertices = new float3[(Segments + 1) * rings];
            for (var s = 0; s <= Segments; s++)
            {
                var angle = 2f * math.PI * s / Segments;
                var dir = new float2(math.sin(angle), math.cos(angle));
                // Taller behind the mountain (north), lower behind the valley (south), with ragged peaks.
                var north = 0.5f + 0.5f * dir.y;
                var circle = new float2(math.cos(angle), math.sin(angle)) * 2.2f + offset;
                var peaks = TerrainNoise.Ridged(circle, 4) * 0.8f + 0.25f * noise.snoise(circle * 3.1f);
                var crest = 700f + 1300f * north + 900f * peaks;
                for (var r = 0; r < rings; r++)
                {
                    var jitter = 1f + 0.06f * noise.snoise(circle * 5f + r * 13.7f);
                    var radius = RingRadius[r] * jitter;
                    var p = centre + dir * radius;
                    var y = r == 0 ? -50f : crest * RingShare[r] * (1f + 0.15f * noise.snoise(circle * 7f + r));
                    vertices[s * rings + r] = new float3(p.x, y, p.y);
                }
            }

            var triangles = new int[Segments * (rings - 1) * 6];
            var t = 0;
            for (var s = 0; s < Segments; s++)
            {
                for (var r = 0; r < rings - 1; r++)
                {
                    var a = s * rings + r;
                    var b = (s + 1) * rings + r;
                    // Winding so the faces point back towards the map centre.
                    triangles[t++] = a;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = b + 1;
                }
            }

            return (vertices, triangles);
        }
    }
}
