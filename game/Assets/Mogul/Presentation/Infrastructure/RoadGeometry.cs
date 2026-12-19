using System;
using System.Collections.Generic;
using Mogul.Simulation.Infrastructure;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Infrastructure
{
    /// <summary>
    /// The code-built road parts on the shared detail material (game-art-detail-infrastructure design D1-D4, tasks
    /// 4.2-4.4): every vertex carries UV0 on its palette swatch, UV1 in metres and the vertex colour of the finish step
    /// (R = AO, G = detail kind), so the roads take the asphalt and snow detail like the Blender models.
    /// <list type="bullet">
    /// <item>Surface: 6 m of <c>asphalt</c>, sampled every 6 m, AO 0.7 at the bank edge and 0.85 in two 0.6 m wheel
    /// tracks per lane; a dashed centre line in palette white 2 cm over it.</item>
    /// <item>Banks: a rounded loft along each edge, a ring every 2 m, 7 profile points (3 for the far mesh), 1.2 m
    /// wide and 0.35 m high, a 0.5 m skirt into the ground, the road-side lower 15 cm on the <c>stone</c> swatch,
    /// heights ± 15 % from a hash of the road and the station. None near junctions.</item>
    /// <item>Edge posts: every 25 m on both sides, the foot in the outer bank slope, the reflector towards the road.</item>
    /// </list>
    /// </summary>
    public static class RoadGeometry
    {
        public const float Lift = 0.4f;
        public const float BankWidth = 1.2f;
        public const float BankHeight = 0.35f;
        public const float BankStep = 2f;
        public const float SurfaceStep = 6f;
        public const float PostSpacing = 25f;
        public const float PostOffset = 0.9f;
        public const float HeightJitter = 0.15f;

        /// <summary>Detail kinds (DetailKinds.json).</summary>
        public const int KindPlain = 0, KindSnow = 9, KindAsphalt = 13;

        /// <summary>Palette swatches (mogul_blender.SWATCHES): white snow and the grey-brown stone for the dirty edge.</summary>
        public const int SwatchSnow = 0, SwatchStone = 19;

        private const int PaletteCells = 8;

        /// <summary>The surface profile across one half (m from the centre) and its AO: wheel tracks and the bank edge.</summary>
        private static readonly float[] Across = { 0f, 0.35f, 0.65f, 0.95f, 2.05f, 2.35f, 2.65f, 3f };
        private static readonly float[] AcrossAo = { 1f, 1f, 0.85f, 1f, 1f, 0.85f, 0.95f, 0.7f };

        /// <summary>Bank profile (out from the road edge, up from the road surface, AO, swatch, kind); the skirt last.</summary>
        private static readonly (float Out, float Up, float Ao, int Swatch, int Kind)[] Profile7 =
        {
            (0f, -0.03f, 0.55f, SwatchStone, KindPlain), (0.03f, 0.15f, 0.6f, SwatchStone, KindPlain),
            (0.03f, 0.15f, 0.62f, SwatchSnow, KindSnow), (0.25f, 0.29f, 0.8f, SwatchSnow, KindSnow),
            (0.6f, 0.35f, 1f, SwatchSnow, KindSnow), (0.95f, 0.27f, 0.95f, SwatchSnow, KindSnow),
            (1.2f, 0.1f, 0.85f, SwatchSnow, KindSnow), (1.7f, -Lift - 0.1f, 0.75f, SwatchSnow, KindSnow),
        };

        private static readonly (float Out, float Up, float Ao, int Swatch, int Kind)[] Profile3 =
        {
            (0f, -0.03f, 0.55f, SwatchSnow, KindSnow), (0.6f, 0.35f, 1f, SwatchSnow, KindSnow),
            (1.7f, -Lift - 0.1f, 0.75f, SwatchSnow, KindSnow),
        };

        /// <summary>Profile points per bank ring at LOD0 (7; the dirty-edge seam counts once) and LOD1 (3).</summary>
        public static int ProfilePoints(int lod) => lod == 0 ? Profile7.Length - 1 : Profile3.Length;

        public static Vector2 SwatchUv(int index) =>
            new Vector2((index % PaletteCells + 0.5f) / PaletteCells, (index / PaletteCells + 0.5f) / PaletteCells);

        /// <summary>Vertex colour of the finish step: R = AO, G = detail kind.</summary>
        public static Color32 Finish(float ao, int kind) => new Color32((byte)math.round(math.saturate(ao) * 255f), (byte)kind, 0, 255);

        /// <summary>The station height factor of a bank: 1 ± 15 %, from the road id, the side and the station.</summary>
        public static float HeightFactor(int roadId, int side, int station)
        {
            var h = math.hash(new int3(roadId, side, station));
            return 1f + HeightJitter * ((h & 0xFFFF) / 32767.5f - 1f);
        }

        /// <summary>One mesh's vertex streams.</summary>
        public sealed class Streams
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector2> Uv0 = new List<Vector2>();
            public readonly List<Vector2> Uv1 = new List<Vector2>();
            public readonly List<Color32> Colours = new List<Color32>();
            public readonly List<int> Triangles = new List<int>();

            public int Add(Vector3 p, int swatch, Vector2 detail, float ao, int kind)
            {
                Vertices.Add(p);
                Uv0.Add(SwatchUv(swatch));
                Uv1.Add(detail);
                Colours.Add(Finish(ao, kind));
                return Vertices.Count - 1;
            }

            public void Clear()
            {
                Vertices.Clear();
                Uv0.Clear();
                Uv1.Clear();
                Colours.Clear();
                Triangles.Clear();
            }

            public void WriteTo(Mesh mesh)
            {
                mesh.Clear();
                mesh.SetVertices(Vertices);
                mesh.SetUVs(0, Uv0);
                mesh.SetUVs(1, Uv1);
                mesh.SetColors(Colours);
                mesh.SetTriangles(Triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            }
        }

        /// <summary>
        /// Adds one road edge from <paramref name="a"/> to <paramref name="b"/>: the surface and the centre line to
        /// <paramref name="surface"/> and <paramref name="lines"/>, the banks of both LODs (skipping stations
        /// <paramref name="nearJunction"/>) and returns the number of 2 m bank segments added at LOD0.
        /// </summary>
        public static int AddEdge(float2 a, float2 b, int roadId, Func<float2, float, Vector3> ground, Func<float2, bool> nearJunction,
            Streams surface, Streams lines, Streams banks0, Streams banks1)
        {
            var length = math.distance(a, b);
            var dir = math.normalizesafe(b - a);
            var normal = new float2(-dir.y, dir.x);
            var half = RoadNetwork.Width * 0.5f;

            // Surface: rows across the road at every step; columns from −3 to +3 m.
            var steps = math.max(1, (int)math.ceil(length / SurfaceStep));
            var cols = Across.Length * 2 - 1;
            var start = surface.Vertices.Count;
            for (var s = 0; s <= steps; s++)
            {
                var along = length * s / steps;
                var p = math.lerp(a, b, s / (float)steps);
                for (var c = 0; c < cols; c++)
                {
                    var k = c - (Across.Length - 1);
                    var off = math.sign(k) * Across[math.abs(k)];
                    surface.Add(ground(p + normal * off, Lift), SwatchSnow, new Vector2(off + half, along), AcrossAo[math.abs(k)], KindAsphalt);
                }
            }

            for (var s = 0; s < steps; s++)
            {
                for (var c = 0; c < cols - 1; c++)
                {
                    var i = start + s * cols + c;
                    var j = i + cols;
                    surface.Triangles.AddRange(new[] { i, i + 1, j, i + 1, j + 1, j }); // clockwise seen from above
                }
            }

            // Centre line: 3 m dashes every 9 m, 12 cm wide, 2 cm over the surface.
            for (var d = 1.5f; d + 3f <= length - 1.5f; d += 9f)
            {
                var p0 = a + dir * d;
                var p1 = a + dir * (d + 3f);
                var w = normal * 0.06f;
                var i = lines.Add(ground(p0 - w, Lift + 0.02f), SwatchSnow, new Vector2(0f, d), 1f, KindPlain);
                lines.Add(ground(p0 + w, Lift + 0.02f), SwatchSnow, new Vector2(0.12f, d), 1f, KindPlain);
                lines.Add(ground(p1 - w, Lift + 0.02f), SwatchSnow, new Vector2(0f, d + 3f), 1f, KindPlain);
                lines.Add(ground(p1 + w, Lift + 0.02f), SwatchSnow, new Vector2(0.12f, d + 3f), 1f, KindPlain);
                lines.Triangles.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2 });
            }

            var segments = 0;
            var rings = math.max(1, (int)math.ceil(length / BankStep));
            foreach (var side in new[] { -1, 1 })
            {
                segments += Bank(a, b, normal * side, side, roadId, rings, length, ground, nearJunction, Profile7, banks0);
                Bank(a, b, normal * side, side, roadId, rings, length, ground, nearJunction, Profile3, banks1);
            }

            return segments;
        }

        private static int Bank(float2 a, float2 b, float2 outward, int side, int roadId, int rings, float length,
            Func<float2, float, Vector3> ground, Func<float2, bool> nearJunction,
            (float Out, float Up, float Ao, int Swatch, int Kind)[] profile, Streams into)
        {
            var half = RoadNetwork.Width * 0.5f;
            var n = profile.Length;
            var segments = 0;
            var previous = -1;
            for (var s = 0; s <= rings; s++)
            {
                var p = math.lerp(a, b, s / (float)rings);
                if (nearJunction(p))
                {
                    previous = -1;
                    continue;
                }

                var along = length * s / rings;
                var factor = HeightFactor(roadId, side, (int)math.round(along / BankStep));
                var ring = into.Vertices.Count;
                var arc = 0f;
                for (var k = 0; k < n; k++)
                {
                    var q = profile[k];
                    if (k > 0)
                    {
                        arc += math.length(new float2(q.Out - profile[k - 1].Out, q.Up - profile[k - 1].Up));
                    }

                    var up = q.Up > 0f ? q.Up * factor : q.Up;
                    into.Add(ground(p + outward * (half + q.Out), Lift + up), q.Swatch, new Vector2(along, arc), q.Ao, q.Kind);
                }

                if (previous >= 0)
                {
                    for (var k = 0; k < n - 1; k++)
                    {
                        if (profile[k].Swatch != profile[k + 1].Swatch)
                        {
                            continue; // the seam between the dirty edge and the snow
                        }

                        var i0 = previous + k;
                        var i1 = ring + k;
                        // Facing up and out: the winding flips with the side.
                        if (side < 0)
                        {
                            into.Triangles.AddRange(new[] { i0, i1, i0 + 1, i0 + 1, i1, i1 + 1 });
                        }
                        else
                        {
                            into.Triangles.AddRange(new[] { i0, i0 + 1, i1, i0 + 1, i1 + 1, i1 });
                        }
                    }

                    segments++;
                }

                previous = ring;
            }

            return segments;
        }

        /// <summary>Edge posts along an edge (every 25 m over the network, both sides), facing out of the road.</summary>
        public static float AddPosts(float2 a, float2 b, float startAlong, Func<float2, float, Vector3> ground,
            Func<float2, bool> nearJunction, List<Matrix4x4> posts)
        {
            var length = math.distance(a, b);
            var dir = math.normalizesafe(b - a);
            var normal = new float2(-dir.y, dir.x);
            var half = RoadNetwork.Width * 0.5f;
            var along = startAlong;
            while (along <= length)
            {
                var p = a + dir * along;
                if (!nearJunction(p))
                {
                    foreach (var side in new[] { -1f, 1f })
                    {
                        var outward = normal * side;
                        var at = ground(p + outward * (half + PostOffset), Lift + 0.12f);
                        posts.Add(Matrix4x4.TRS(at, Quaternion.LookRotation(new Vector3(-outward.x, 0f, -outward.y)), Vector3.one));
                    }
                }

                along += PostSpacing;
            }

            return along - length;
        }
    }
}
