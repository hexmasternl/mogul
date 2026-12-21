using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>
    /// The land around the map and the distant ridges (design §6, <c>Backdrop.asset</c>): a low-poly ring that
    /// starts at the map's square edge, at the terrain's own edge height so no map edge shows, dips to the
    /// surrounding valleys and rises to ridges about 8 km from the map centre. Plain mesh data in world space
    /// (Y = metres above the valley floor); every face points up.
    /// </summary>
    public static class BackdropBuilder
    {
        /// <summary>Vertices per ring: the inner ring follows the map edge every 16 m.</summary>
        public const int Segments = 1024;

        /// <summary>How far the inner ring tucks under the terrain edge (m), so no seam shows between them.</summary>
        public const float EdgeTuck = 2f;

        private static readonly float[] RingRadius = { 0f, 6400f, 7300f, 8000f, 8800f, 9800f };
        private static readonly float[] RingShare = { 0f, 0f, 0.45f, 1f, 0.7f, 0.15f };

        public static (float3[] vertices, int[] triangles) Build(BaseMapSettings settings, HeightField field)
        {
            var half = settings.MapSize * 0.5f;
            var centre = new float2(half, half);
            var rng = TerrainNoise.Rng(settings.Seed, 307);
            var offset = rng.NextFloat2(-1000f, 1000f);
            var rings = RingRadius.Length;
            var vertices = new float3[(Segments + 1) * rings];
            for (var s = 0; s <= Segments; s++)
            {
                var angle = 2f * math.PI * (s % Segments) / Segments;
                var dir = new float2(math.sin(angle), math.cos(angle));
                // Taller behind the mountain (north), lower behind the valley (south), with ragged peaks.
                var north = 0.5f + 0.5f * dir.y;
                var circle = new float2(math.cos(angle), math.sin(angle)) * 2.2f + offset;
                var peaks = TerrainNoise.Ridged(circle, 3) * 0.8f + 0.25f * noise.snoise(circle * 1.6f);
                // Scaled with the map's relief (game-play-map-selection 3.1): exactly 1 on the base map, lower hills
                // around a low range, higher peaks around a glacier range.
                var crest = (700f + 1300f * north + 900f * peaks) * (settings.Profile.Rise / MapProfile.Base.Rise);

                // The inner ring: on the map's square edge, just inside it and just under the terrain.
                var edge = centre + dir * ((half - EdgeTuck) / math.cmax(math.abs(dir)));
                var edgeY = field.AltitudeAt(edge.x, edge.y) - settings.Profile.ValleyFloor - EdgeTuck;
                vertices[s * rings] = new float3(edge.x, edgeY, edge.y);

                for (var r = 1; r < rings; r++)
                {
                    // At most 250 m in or out: the rings are 700 m or more apart, so they never cross.
                    var jitter = 250f * noise.snoise(circle * 1.5f + r * 13.7f);
                    var p = centre + dir * (RingRadius[r] + jitter);
                    var y = r == 1
                        ? math.max(-50f, 0.35f * edgeY - 30f) // the surrounding valleys
                        : crest * RingShare[r] * (1f + 0.12f * noise.snoise(circle * 2.5f + r));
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
