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
        /// <summary>Body per LOD (0, 1, 2): submesh 0 the detail palette, submesh 1 the roof.</summary>
        public readonly Mesh[] Body = new Mesh[3];

        /// <summary>Heavy snow per LOD (0, 1): the roof cap and the snow banks, on the detail palette.</summary>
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
    /// Builds a hotel's meshes from its layout (design §4, game-art-detail-hotels D3, D5, D6, D7): per module from
    /// <see cref="HotelGeometry"/>, the Ground piece, a Guest piece per guest floor (Y = 4.5 + 3.2·n; the variant A,
    /// B or C picked from a hash of the hotel's position and layout), then Roof on top, merged into one body mesh per
    /// LOD with two submeshes (detail palette, roof) and a 32-bit index buffer; SnowCap (on the roof) and SnowBank
    /// (at the foot of the walls) merged into one cap mesh per LOD. Every merged piece keeps its palette UV (UV0),
    /// <c>Detail</c> UV in metres (UV1), night data (UV2 NightLight: seed shifted per placement, kind code; UV3
    /// NightPane) and the baked <c>AO</c> colour. LOD2 is generated: per module a box for the walls, a roof prism and
    /// window columns on the front and back that sample the shared glass cell with one storey per pattern period.
    /// An optional plinth along the placement outline (design §6) is merged into every body's palette submesh.
    /// </summary>
    public static class HotelAssembler
    {
        public const float GroundHeight = 4.5f;
        public const float GuestHeight = 3.2f;
        public const float RoofPitchDegrees = 22f;
        public const float PlinthBelowM = 0.3f;

        /// <summary>LOD2 window columns: width, distance out of the wall, and the glass cell period per storey.</summary>
        public const float Lod2WindowWidth = 1.2f;
        public const float Lod2WindowOffset = 0.04f;
        public const float GlassPeriodM = 1.3f;

        /// <summary>Palette cells (mogul_blender.SWATCHES): plaster 18, stone 19, slate 10, glass 20.</summary>
        public static readonly Vector2 WallUv = SwatchUv(18);
        public static readonly Vector2 StoneUv = SwatchUv(19);
        public static readonly Vector2 SlateUv = SwatchUv(10);
        public static readonly Vector2 GlassUv = SwatchUv(20);

        /// <summary>Detail kinds (mogul_blender.DETAIL_KINDS): the AO colour's G is the kind index / 255.</summary>
        public const int KindPlain = 0;
        public const int KindPlaster = 4;
        public const int KindShingle = 5;
        public const int KindGlass = 8;

        private static readonly Dictionary<Mesh, Source> Sources = new Dictionary<Mesh, Source>();

        public static Vector2 SwatchUv(int index) => new Vector2((index % 8 + 0.5f) / 8f, (index / 8 + 0.5f) / 8f);

        public static Color KindColour(int kind) => new Color(1f, kind / 255f, 0f, 1f);

        /// <summary>Top of the walls (bottom of the roof) above the ground floor.</summary>
        public static float WallTop(in HotelDesign design) => GroundHeight + GuestHeight * design.GuestFloors;

        private sealed class Source
        {
            public Vector3[] Vertices;
            public Vector3[] Normals;
            public Vector2[] Uvs;
            public Vector2[] Detail;
            public Vector2[] Night;
            public Vector2[] Pane;
            public Color[] Colours;
            public int[][] Indices;
            public bool[] Roof;
        }

        private sealed class Builder
        {
            public readonly List<Vector3> Vertices = new List<Vector3>(1 << 16);
            public readonly List<Vector3> Normals = new List<Vector3>(1 << 16);
            public readonly List<Vector2> Uvs = new List<Vector2>(1 << 16);
            public readonly List<Vector2> Detail = new List<Vector2>(1 << 16);
            public readonly List<Vector2> Night = new List<Vector2>(1 << 16);
            public readonly List<Vector2> Pane = new List<Vector2>(1 << 16);
            public readonly List<Color> Colours = new List<Color>(1 << 16);
            public readonly List<int> Palette = new List<int>(1 << 16);
            public readonly List<int> Roof = new List<int>(1 << 12);

            public void Add(Source s, Quaternion rotation, Vector3 offset)
            {
                var start = Vertices.Count;
                var shift = SeedShift(offset);
                for (var i = 0; i < s.Vertices.Length; i++)
                {
                    Vertices.Add(rotation * s.Vertices[i] + offset);
                    Normals.Add(rotation * s.Normals[i]);
                    Uvs.Add(s.Uvs[i]);
                    Detail.Add(s.Detail[i]);
                    Night.Add(ShiftSeed(s.Night[i], shift));
                    Pane.Add(s.Pane[i]);
                    Colours.Add(s.Colours[i]);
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

            /// <summary>A per-placement shift, so repeated kit pieces (modules, guest floors) get their own window pattern.</summary>
            private static float SeedShift(Vector3 offset) =>
                Mogul.Simulation.Lighting.NightLightRules.Hash01(
                    (uint)Mathf.RoundToInt(offset.x * 10f) * 73856093u ^ (uint)Mathf.RoundToInt(offset.y * 10f) * 19349663u
                    ^ (uint)Mathf.RoundToInt(offset.z * 10f) * 83492791u);

            /// <summary>NightLight (game-art-detail-night-look D1): x the part's seed in (0, 1], 0 off the lit parts;
            /// y the kind code, kept. A lamp and its light pool share a seed and so shift alike.</summary>
            private static Vector2 ShiftSeed(Vector2 night, float shift)
            {
                if (night.x <= 0f)
                {
                    return new Vector2(0f, night.y);
                }

                var key = (Mathf.RoundToInt((night.x + shift) * 65536f) % 65536) + 1;
                return new Vector2(key / 65536f, night.y);
            }

            /// <summary>A generated quad (LOD2, plinth): palette cell, detail kind and planar detail UV (u along
            /// a→b in metres, v up, scaled by <paramref name="vScale"/>).</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv, bool roof, int kind = KindPlain,
                float vScale = 1f, float vOffset = 0f)
            {
                var n = Vector3.Cross(b - a, d - a).normalized;
                var start = Vertices.Count;
                Vertices.Add(a);
                Vertices.Add(b);
                Vertices.Add(c);
                Vertices.Add(d);
                var along = (b - a).normalized;
                foreach (var p in new[] { a, b, c, d })
                {
                    Normals.Add(n);
                    Uvs.Add(uv);
                    Detail.Add(new Vector2(Vector3.Dot(p, along), p.y * vScale + vOffset));
                    Night.Add(Vector2.zero);
                    Pane.Add(Vector2.zero);
                    Colours.Add(KindColour(kind));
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

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector2 uv, bool roof, int kind = KindPlain)
            {
                var n = Vector3.Cross(b - a, c - a).normalized;
                var start = Vertices.Count;
                Vertices.Add(a);
                Vertices.Add(b);
                Vertices.Add(c);
                foreach (var p in new[] { a, b, c })
                {
                    Normals.Add(n);
                    Uvs.Add(uv);
                    Detail.Add(new Vector2(p.x, p.z));
                    Night.Add(Vector2.zero);
                    Pane.Add(Vector2.zero);
                    Colours.Add(KindColour(kind));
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
                mesh.SetUVs(1, Detail);
                mesh.SetUVs(2, Night);
                mesh.SetUVs(3, Pane);
                mesh.SetColors(Colours);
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

        private static Vector2[] Channel(Mesh mesh, int channel, int count)
        {
            var list = new List<Vector2>(count);
            mesh.GetUVs(channel, list);
            return list.Count == count ? list.ToArray() : new Vector2[count];
        }

        private static Source Read(in HotelKitSet.Entry entry)
        {
            if (Sources.TryGetValue(entry.Mesh, out var s))
            {
                return s;
            }

            var mesh = entry.Mesh;
            var count = mesh.vertexCount;
            var colours = mesh.colors;
            if (colours == null || colours.Length != count)
            {
                // Not expected after game-art-detail-hotels (the import test fails such a piece); shade it plain.
                colours = new Color[count];
                for (var i = 0; i < count; i++)
                {
                    colours[i] = KindColour(KindPlain);
                }
            }

            s = new Source
            {
                Vertices = mesh.vertices,
                Normals = mesh.normals,
                Uvs = Channel(mesh, 0, count),
                Detail = Channel(mesh, 1, count),
                Night = Channel(mesh, 2, count),
                Pane = Channel(mesh, 3, count),
                Colours = colours,
                Indices = new int[mesh.subMeshCount][],
                Roof = new bool[mesh.subMeshCount],
            };
            for (var sub = 0; sub < mesh.subMeshCount; sub++)
            {
                s.Indices[sub] = mesh.GetTriangles(sub);
                s.Roof[sub] = entry.RoofSubmeshes != null && sub < entry.RoofSubmeshes.Length && entry.RoofSubmeshes[sub];
            }

            Sources[mesh] = s;
            return s;
        }

        /// <summary>
        /// The seed of a hotel's facade variation (design D3): its stored position (to 10 cm) and its layout, so the
        /// same hotel builds the same facade every time, also after saving and loading.
        /// </summary>
        public static uint FacadeSeed(in HotelLayout layout, float2 position)
        {
            var h = 2166136261u;
            foreach (var ch in layout.DesignId ?? string.Empty)
            {
                h = (h ^ ch) * 16777619u;
            }

            h = (h ^ (uint)layout.Shape) * 16777619u;
            h = (h ^ (uint)layout.LeftSections) * 16777619u;
            h = (h ^ (uint)layout.RightSections) * 16777619u;
            h = (h ^ (uint)Mathf.RoundToInt(position.x * 10f)) * 16777619u;
            h = (h ^ (uint)Mathf.RoundToInt(position.y * 10f)) * 16777619u;
            return h;
        }

        private static uint VariantHash(uint seed, int module, int floor)
        {
            var h = seed * 73856093u ^ (uint)module * 19349663u ^ (uint)floor * 83492791u;
            h ^= h >> 13;
            h *= 0x5BD1E995u;
            h ^= h >> 15;
            return h;
        }

        /// <summary>
        /// The Guest piece per guest floor of one module (design D3): A about half the time, B and C a quarter each,
        /// never the same on two neighbouring floors. Mirrors hotel_kit.guest_variants (review assemblies).
        /// </summary>
        public static HotelPiece[] GuestVariants(uint seed, int module, int floors)
        {
            var result = new HotelPiece[floors];
            var previous = -1;
            for (var n = 0; n < floors; n++)
            {
                var r = VariantHash(seed, module, n) % 4u;
                var v = r < 2u ? 0 : r == 2u ? 1 : 2;
                if (v == previous)
                {
                    v = (int)((v + 1 + VariantHash(seed, module, n + 1000) % 2u) % 3u);
                }

                result[n] = HotelKitSet.GuestVariants[v];
                previous = v;
            }

            return result;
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
            var seed = FacadeSeed(layout, position);
            var variants = new HotelPiece[geometry.Modules.Length][];
            for (var i = 0; i < variants.Length; i++)
            {
                variants[i] = GuestVariants(seed, i, design.GuestFloors);
            }

            for (var lod = 0; lod < HotelKitSet.Lods; lod++)
            {
                var body = new Builder();
                var cap = new Builder();
                for (var i = 0; i < geometry.Modules.Length; i++)
                {
                    var m = geometry.Modules[i];
                    var module = HotelKitSet.ModuleOf(m.Kind, m.Side);
                    var rotation = Quaternion.Euler(0f, m.YawDegrees, 0f);
                    var at = new Vector3(m.Position.x, 0f, m.Position.y);
                    body.Add(Read(kit.Get(design.Variant, module, HotelPiece.Ground, lod)), rotation, at);
                    for (var n = 0; n < design.GuestFloors; n++)
                    {
                        var guest = Read(kit.Get(design.Variant, module, variants[i][n], lod));
                        body.Add(guest, rotation, at + new Vector3(0f, GroundHeight + GuestHeight * n, 0f));
                    }

                    body.Add(Read(kit.Get(design.Variant, module, HotelPiece.Roof, lod)), rotation, at + new Vector3(0f, top, 0f));
                    cap.Add(Read(kit.Get(design.Variant, module, HotelPiece.SnowCap, lod)), rotation, at + new Vector3(0f, top, 0f));
                    cap.Add(Read(kit.Get(design.Variant, module, HotelPiece.SnowBank, lod)), rotation, at);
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

        /// <summary>
        /// One module at LOD2 (design D7): four walls and a roof prism along the wing (8 + 6 triangles), and window
        /// columns on the front and back on the 2 m window grid (2 triangles each), on the glass cell with one
        /// storey per pattern period so the columns read as rows of windows. At most 46 triangles per module.
        /// </summary>
        private static void Lod2Module(Builder b, in HotelModule m, float top, float rise)
        {
            Vector3 P(float2 p, float y) => new Vector3(p.x, y, p.y);
            var fl = m.FrontLeft;
            var fr = m.FrontRight;
            var br = m.BackRight;
            var bl = m.BackLeft;
            // Walls around fl, fr, br, bl: each quad (p, q, q top, p top) faces Cross(q - p, up), outward.
            b.Quad(P(fl, 0f), P(fr, 0f), P(fr, top), P(fl, top), WallUv, false, KindPlaster);
            b.Quad(P(fr, 0f), P(br, 0f), P(br, top), P(fr, top), WallUv, false, KindPlaster);
            b.Quad(P(br, 0f), P(bl, 0f), P(bl, top), P(br, top), WallUv, false, KindPlaster);
            b.Quad(P(bl, 0f), P(fl, 0f), P(fl, top), P(bl, top), WallUv, false, KindPlaster);
            var rl = (fl + bl) * 0.5f;
            var rr = (fr + br) * 0.5f;
            b.Quad(P(fl, top), P(fr, top), P(rr, top + rise), P(rl, top + rise), SlateUv, true, KindShingle);
            b.Quad(P(br, top), P(bl, top), P(rl, top + rise), P(rr, top + rise), SlateUv, true, KindShingle);
            b.Triangle(P(fl, top), P(rl, top + rise), P(bl, top), SlateUv, true, KindShingle);
            b.Triangle(P(fr, top), P(br, top), P(rr, top + rise), SlateUv, true, KindShingle);
            WindowColumns(b, fl, fr, top);
            WindowColumns(b, br, bl, top);
        }

        private static void WindowColumns(Builder b, float2 from, float2 to, float top)
        {
            var length = math.distance(from, to);
            var count = Mathf.Max(1, Mathf.RoundToInt(length / 2f));
            var along = (to - from) / length;
            var out2 = new float2(-along.y, along.x);       // Cross(along, up) in the XZ plane: outward
            var lo = 0.9f;
            var hi = top - 0.85f;
            var scale = GlassPeriodM / GuestHeight;           // one storey per glass pattern period
            var offset = -GroundHeight * scale;
            for (var k = 0; k < count; k++)
            {
                var c = from + along * ((k + 0.5f) * length / count) + out2 * Lod2WindowOffset;
                var a = c - along * (Lod2WindowWidth * 0.5f);
                var e = c + along * (Lod2WindowWidth * 0.5f);
                b.Quad(new Vector3(a.x, lo, a.y), new Vector3(e.x, lo, e.y), new Vector3(e.x, hi, e.y), new Vector3(a.x, hi, a.y),
                    GlassUv, false, KindGlass, scale, offset);
            }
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
                    b.Quad(A + down, N + down, N, A, StoneUv, false, KindPlaster);
                }
                else
                {
                    b.Quad(N + down, A + down, A, N, StoneUv, false, KindPlaster);
                }
            }
        }

        /// <summary>Forgets cached kit mesh data (tests, domain reloads with changed kits).</summary>
        public static void ClearCache() => Sources.Clear();
    }
}
