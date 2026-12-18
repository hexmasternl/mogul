using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Hotels;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Buildings.Hotels
{
    /// <summary>The merged meshes of one hotel (design §4). Destroy them with <see cref="Dispose"/>.</summary>
    public sealed class HotelMeshes
    {
        /// <summary>Body per LOD (0, 1, 2): submesh 0 the palette, submesh 1 the roof.</summary>
        public readonly Mesh[] Body = new Mesh[3];

        /// <summary>Heavy snow cap per LOD (0, 1); palette only.</summary>
        public readonly Mesh[] Cap = new Mesh[2];

        public int Triangles(Mesh mesh)
        {
            var total = 0;
            for (var s = 0; s < mesh.subMeshCount; s++)
            {
                total += (int)mesh.GetIndexCount(s) / 3;
            }

            return total;
        }

        public void Dispose()
        {
            foreach (var m in Body)
            {
                Destroy(m);
            }

            foreach (var m in Cap)
            {
                Destroy(m);
            }
        }

        private static void Destroy(Object o)
        {
            if (o == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(o);
            }
            else
            {
                Object.DestroyImmediate(o);
            }
        }
    }

    /// <summary>
    /// Builds a hotel's meshes from its layout (design §4): per module from <see cref="HotelGeometry"/>, the Ground
    /// piece, the Guest piece once per guest floor (Y = 4.5 + 3.2·n), then Roof and SnowCap on top, merged into one
    /// body mesh per LOD with two submeshes (palette, roof) and a 32-bit index buffer, plus one cap mesh per LOD.
    /// LOD2 is generated: per module a box for the walls and a roof prism. An optional plinth along the placement
    /// outline (design §6) is merged into every body's palette submesh.
    /// </summary>
    public static class HotelAssembler
    {
        public const float GroundHeight = 4.5f;
        public const float GuestHeight = 3.2f;
        public const float RoofPitchDegrees = 22f;
        public const float PlinthBelowM = 0.3f;

        /// <summary>LOD2 wall colour: the plaster swatch (palette cell 18); the plinth uses stone (cell 19).</summary>
        public static readonly Vector2 WallUv = SwatchUv(18);
        public static readonly Vector2 StoneUv = SwatchUv(19);

        private static readonly Dictionary<Mesh, Source> Sources = new Dictionary<Mesh, Source>();

        public static Vector2 SwatchUv(int index) => new Vector2((index % 8 + 0.5f) / 8f, (index / 8 + 0.5f) / 8f);

        /// <summary>Top of the walls (bottom of the roof) above the ground floor.</summary>
        public static float WallTop(in HotelDesign design) => GroundHeight + GuestHeight * design.GuestFloors;

        private sealed class Source
        {
            public Vector3[] Vertices;
            public Vector3[] Normals;
            public Vector2[] Uvs;
            public Vector2[] NightSeeds;
            public int[][] Indices;
            public bool[] Roof;
        }

        private sealed class Builder
        {
            public readonly List<Vector3> Vertices = new List<Vector3>(1 << 16);
            public readonly List<Vector3> Normals = new List<Vector3>(1 << 16);
            public readonly List<Vector2> Uvs = new List<Vector2>(1 << 16);
            public readonly List<Vector2> NightSeeds = new List<Vector2>(1 << 16);
            public readonly List<int> Palette = new List<int>(1 << 16);
            public readonly List<int> Roof = new List<int>(1 << 12);

            public void Add(Source s, Quaternion rotation, Vector3 offset)
            {
                var start = Vertices.Count;
                PadSeeds(start);
                var shift = SeedShift(offset);
                for (var i = 0; i < s.Vertices.Length; i++)
                {
                    Vertices.Add(rotation * s.Vertices[i] + offset);
                    Normals.Add(rotation * s.Normals[i]);
                    Uvs.Add(s.Uvs[i]);
                    NightSeeds.Add(ShiftSeed(s.NightSeeds, i, shift));
                }

                for (var sub = 0; sub < s.Indices.Length; sub++)
                {
                    var target = s.Roof[sub] ? Roof : Palette;
                    foreach (var index in s.Indices[sub])
                    {
                        target.Add(start + index);
                    }
                }
            }

            /// <summary>Night-light window seeds (UV2.x, game-play-building-night-lights design D3): 0 off the glazing.</summary>
            private void PadSeeds(int count)
            {
                while (NightSeeds.Count < count)
                {
                    NightSeeds.Add(Vector2.zero);
                }
            }

            /// <summary>A per-placement shift, so repeated kit pieces (modules, guest floors) get their own window pattern.</summary>
            private static float SeedShift(Vector3 offset) =>
                Mogul.Simulation.Lighting.NightLightRules.Hash01(
                    (uint)Mathf.RoundToInt(offset.x * 10f) * 73856093u ^ (uint)Mathf.RoundToInt(offset.y * 10f) * 19349663u
                    ^ (uint)Mathf.RoundToInt(offset.z * 10f) * 83492791u);

            private static Vector2 ShiftSeed(Vector2[] seeds, int i, float shift)
            {
                if (seeds == null || i >= seeds.Length || seeds[i].x <= 0f)
                {
                    return Vector2.zero;
                }

                var key = (Mathf.RoundToInt((seeds[i].x + shift) * 65536f) % 65536) + 1;
                return new Vector2(key / 65536f, 0f);
            }

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv, bool roof)
            {
                var n = Vector3.Cross(b - a, d - a).normalized;
                var start = Vertices.Count;
                Vertices.Add(a);
                Vertices.Add(b);
                Vertices.Add(c);
                Vertices.Add(d);
                for (var i = 0; i < 4; i++)
                {
                    Normals.Add(n);
                    Uvs.Add(uv);
                }

                var target = roof ? Roof : Palette;
                // Visible from the side Cross(b - a, d - a) points to.
                target.Add(start);
                target.Add(start + 1);
                target.Add(start + 2);
                target.Add(start);
                target.Add(start + 2);
                target.Add(start + 3);
            }

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector2 uv, bool roof)
            {
                var n = Vector3.Cross(b - a, c - a).normalized;
                var start = Vertices.Count;
                Vertices.Add(a);
                Vertices.Add(b);
                Vertices.Add(c);
                for (var i = 0; i < 3; i++)
                {
                    Normals.Add(n);
                    Uvs.Add(uv);
                }

                var target = roof ? Roof : Palette;
                target.Add(start);
                target.Add(start + 1);
                target.Add(start + 2);
            }

            public Mesh Build(string name, bool twoSubmeshes)
            {
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(Vertices);
                mesh.SetNormals(Normals);
                mesh.SetUVs(0, Uvs);
                PadSeeds(Vertices.Count);
                mesh.SetUVs(1, NightSeeds);
                mesh.subMeshCount = twoSubmeshes ? 2 : 1;
                mesh.SetTriangles(Palette, 0, false);
                if (twoSubmeshes)
                {
                    mesh.SetTriangles(Roof, 1, false);
                }

                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static Source Read(in HotelKitSet.Entry entry)
        {
            if (Sources.TryGetValue(entry.Mesh, out var s))
            {
                return s;
            }

            var mesh = entry.Mesh;
            s = new Source
            {
                Vertices = mesh.vertices,
                Normals = mesh.normals,
                Uvs = mesh.uv,
                NightSeeds = mesh.uv2,
                Indices = new int[mesh.subMeshCount][],
                Roof = new bool[mesh.subMeshCount],
            };
            for (var sub = 0; sub < mesh.subMeshCount; sub++)
            {
                s.Indices[sub] = mesh.GetTriangles(sub);
                s.Roof[sub] = entry.RoofSubmeshes != null && sub < entry.RoofSubmeshes.Length && entry.RoofSubmeshes[sub];
            }

            if (s.Uvs == null || s.Uvs.Length != s.Vertices.Length)
            {
                s.Uvs = new Vector2[s.Vertices.Length];
            }

            Sources[mesh] = s;
            return s;
        }

        /// <param name="placement">When valid or invalid but inside the map, adds the plinth along its outline; the
        /// outline is in map coordinates, so <paramref name="position"/> and <paramref name="yawDegrees"/> map it back.</param>
        public static HotelMeshes Build(in HotelLayout layout, HotelKitSet kit, HotelPlacementResult? placement = null,
            float2 position = default, float yawDegrees = 0f)
        {
            var design = layout.Design;
            var geometry = HotelGeometry.Build(layout);
            var result = new HotelMeshes();
            var top = WallTop(design);
            for (var lod = 0; lod < 2; lod++)
            {
                var body = new Builder();
                var cap = new Builder();
                foreach (var m in geometry.Modules)
                {
                    var module = HotelKitSet.ModuleOf(m.Kind, m.Side);
                    var rotation = Quaternion.Euler(0f, m.YawDegrees, 0f);
                    var at = new Vector3(m.Position.x, 0f, m.Position.y);
                    body.Add(Read(kit.Get(design.Variant, module, HotelPiece.Ground, lod)), rotation, at);
                    var guest = Read(kit.Get(design.Variant, module, HotelPiece.Guest, lod));
                    for (var n = 0; n < design.GuestFloors; n++)
                    {
                        body.Add(guest, rotation, at + new Vector3(0f, GroundHeight + GuestHeight * n, 0f));
                    }

                    body.Add(Read(kit.Get(design.Variant, module, HotelPiece.Roof, lod)), rotation, at + new Vector3(0f, top, 0f));
                    cap.Add(Read(kit.Get(design.Variant, module, HotelPiece.SnowCap, lod)), rotation, at + new Vector3(0f, top, 0f));
                }

                AddPlinth(body, placement, position, yawDegrees);
                result.Body[lod] = body.Build($"{layout} body LOD{lod}", true);
                result.Cap[lod] = cap.Build($"{layout} snow cap LOD{lod}", false);
            }

            var far = new Builder();
            var rise = HotelGeometry.Depth * 0.5f * math.tan(math.radians(RoofPitchDegrees));
            foreach (var m in geometry.Modules)
            {
                Lod2Module(far, m, top, rise);
            }

            AddPlinth(far, placement, position, yawDegrees);
            result.Body[2] = far.Build($"{layout} body LOD2", true);
            return result;
        }

        /// <summary>One module at LOD2: four walls and a roof prism along the wing (12 + 6 triangles).</summary>
        private static void Lod2Module(Builder b, in HotelModule m, float top, float rise)
        {
            Vector3 P(float2 p, float y) => new Vector3(p.x, y, p.y);
            var fl = m.FrontLeft;
            var fr = m.FrontRight;
            var br = m.BackRight;
            var bl = m.BackLeft;
            // Walls around fl, fr, br, bl: each quad (p, q, q top, p top) faces Cross(q - p, up), outward.
            b.Quad(P(fl, 0f), P(fr, 0f), P(fr, top), P(fl, top), WallUv, false);
            b.Quad(P(fr, 0f), P(br, 0f), P(br, top), P(fr, top), WallUv, false);
            b.Quad(P(br, 0f), P(bl, 0f), P(bl, top), P(br, top), WallUv, false);
            b.Quad(P(bl, 0f), P(fl, 0f), P(fl, top), P(bl, top), WallUv, false);
            var rl = (fl + bl) * 0.5f;
            var rr = (fr + br) * 0.5f;
            b.Quad(P(fl, top), P(fr, top), P(rr, top + rise), P(rl, top + rise), WallUv, true);
            b.Quad(P(br, top), P(bl, top), P(rl, top + rise), P(rr, top + rise), WallUv, true);
            b.Triangle(P(fl, top), P(rl, top + rise), P(bl, top), WallUv, true);
            b.Triangle(P(fr, top), P(br, top), P(rr, top + rise), WallUv, true);
        }

        /// <summary>
        /// The stone plinth (design §6): one quad per outline edge from the floor (local Y 0) down to
        /// <see cref="PlinthBelowM"/> below the lowest ground under the hotel, facing outward.
        /// </summary>
        private static void AddPlinth(Builder b, HotelPlacementResult? placement, float2 position, float yawDegrees)
        {
            if (placement == null || placement.Value.Issue == HotelPlacementIssue.OutsideMap || placement.Value.Outline.Length < 3)
            {
                return;
            }

            var p = placement.Value;
            var depth = p.FloorAltitude - p.MinGroundAltitude + PlinthBelowM;
            var outline = p.Outline;
            math.sincos(math.radians(yawDegrees), out var s, out var c);
            var local = new float2[outline.Length];
            for (var i = 0; i < outline.Length; i++)
            {
                // Inverse of HotelPlacement.ToWorld: rotate back by -yaw.
                var d = outline[i] - position;
                local[i] = new float2(d.x * c - d.y * s, d.x * s + d.y * c);
            }

            var area = 0f;
            for (var i = 0; i < local.Length; i++)
            {
                var a = local[i];
                var n = local[(i + 1) % local.Length];
                area += a.x * n.y - n.x * a.y;
            }

            for (var i = 0; i < local.Length; i++)
            {
                var a = local[i];
                var n = local[(i + 1) % local.Length];
                if (math.distancesq(a, n) < 1e-6f)
                {
                    continue;
                }

                var A = new Vector3(a.x, 0f, a.y);
                var N = new Vector3(n.x, 0f, n.y);
                var down = new Vector3(0f, -depth, 0f);
                // Facing Cross(edge, up) is outward when the outline runs clockwise seen from above (negative area,
                // as HotelGeometry builds it); the other way round, flip.
                if (area < 0f)
                {
                    b.Quad(A + down, N + down, N, A, StoneUv, false);
                }
                else
                {
                    b.Quad(N + down, A + down, A, N, StoneUv, false);
                }
            }
        }

        /// <summary>Forgets cached kit mesh data (tests, domain reloads with changed kits).</summary>
        public static void ClearCache() => Sources.Clear();
    }
}
