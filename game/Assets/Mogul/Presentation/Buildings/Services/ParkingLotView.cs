using System.Collections.Generic;
using Mogul.Presentation.Infrastructure;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// A parking lot (parking-lots spec; game-play-parking-lot-upgrade design D3): a raised, snowy surface over a grid of
    /// at most 5 m cells (<see cref="ParkingLotSurface"/>), at least 0.5 m above the ground everywhere, with a kerb skirt
    /// down to below the ground, the bay lines and an entrance sign. An 8 m entry road in the road look leads out of the
    /// middle of the front edge; its inner 4 m is a snowy ramp from the ground up to the surface. Built from code (no
    /// prefab).
    /// </summary>
    public sealed class ParkingLotView : MonoBehaviour
    {
        /// <summary>How far parked cars and lines float above the surface (no z-fighting).</summary>
        public const float Lift = 0.02f;

        /// <summary>How far below the ground the kerb skirt reaches.</summary>
        public const float KerbDepthM = 0.3f;

        /// <summary>The entry road's tint while placing when it would connect (the road tool's valid colour).</summary>
        public static readonly Color ConnectedColour = new Color(0.25f, 0.8f, 0.35f, 1f);

        private const float LineWidth = 0.15f;
        private const float RoadLift = 0.08f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private static Material _surfaceMaterial;
        private static Material _roadMaterial;

        private Mesh _surface;
        private Mesh _kerb;
        private Mesh _lines;
        private Mesh _ramp;
        private Mesh _road;
        private Renderer _roadRenderer;
        private MaterialPropertyBlock _roadTint;

        public int LotId { get; set; } = -1;

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        public float2 SizeM { get; private set; } = ParkingLotDesign.FootprintM;

        /// <summary>The surface heights of the last <see cref="Build"/>.</summary>
        public ParkingLotSurface Surface { get; private set; }

        /// <summary>Bays drawn by the last <see cref="Build"/> (one per space).</summary>
        public int BayCount { get; private set; }

        /// <summary>The surface, kerb, ramp, line and sign renderers (for the preview's tint; the entry road is apart).</summary>
        public Renderer[] Renderers { get; private set; } = new Renderer[0];

        /// <summary>The entry road's renderer (road look; valid tint while placing when it connects).</summary>
        public Renderer EntryRoadRenderer => _roadRenderer;

        /// <summary>Whether the entry road carries the connected tint.</summary>
        public bool EntryRoadConnectedTint { get; private set; }

        /// <summary>The world-space surface mesh (read-only use: tests sample its heights).</summary>
        public Mesh SurfaceMesh => _surface;

        /// <summary>The world-space bay line mesh (read-only use: tests check the bays; 4 vertices per line).</summary>
        public Mesh LinesMesh => _lines;

        /// <summary>The world-space ramp mesh.</summary>
        public Mesh RampMesh => _ramp;

        public static ParkingLotView Create(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<ParkingLotView>();
            view.Setup();
            return view;
        }

        private void Setup()
        {
            _surface = new Mesh { name = "Parking lot surface", indexFormat = IndexFormat.UInt32 };
            _kerb = new Mesh { name = "Parking lot kerb", indexFormat = IndexFormat.UInt32 };
            _lines = new Mesh { name = "Parking lot bays", indexFormat = IndexFormat.UInt32 };
            _ramp = new Mesh { name = "Parking lot ramp" };
            _road = new Mesh { name = "Parking lot entry road" };
            _lanes = new Mesh { name = "Parking lot lanes", indexFormat = IndexFormat.UInt32 };
            var detail = DetailMaterial();
            var surface = Part("Surface", _surface, detail);
            var kerb = Part("Kerb", _kerb, detail);
            var lines = Part("Bays", _lines, detail);
            var lanes = Part("Lanes", _lanes, detail);
            var ramp = Part("Ramp", _ramp, detail);
            _roadRenderer = Part("Entry road", _road, RoadMaterial());
            _roadTint = new MaterialPropertyBlock();
            Renderers = new[] { surface, kerb, lines, lanes, ramp };
        }

        /// <summary>Tints the entry road with <see cref="ConnectedColour"/> (placing, connected) or keeps the road look.</summary>
        public void SetEntryRoadConnected(bool connected)
        {
            EntryRoadConnectedTint = connected;
            if (_roadRenderer == null)
            {
                return;
            }

            if (connected)
            {
                _roadTint.Clear();
                _roadTint.SetColor(BaseColorId, ConnectedColour);
                _roadRenderer.SetPropertyBlock(_roadTint);
            }
            else
            {
                _roadRenderer.SetPropertyBlock(null);
            }
        }

        /// <summary>Builds the lot over the ground at <paramref name="centre"/> turned by <paramref name="yawDegrees"/>, on a map with <paramref name="profile"/>.</summary>
        public void Build(HeightField field, MapProfile profile, float2 centre, float yawDegrees, float2? sizeM = null)
        {
            _profile = profile;
            Centre = centre;
            YawDegrees = yawDegrees;
            var size = sizeM ?? ParkingLotDesign.FootprintM;
            SizeM = size;
            var surface = ParkingLotSurface.Of(field, centre, yawDegrees, size);
            Surface = surface;
            BuildSurface(surface);
            BuildKerb(surface);
            BuildLines(surface);
            BuildEntryRoad(surface);
            BuildFurniture(surface);
        }

        private const float RoadNetworkHalfWidth = RoadNetwork.Width * 0.5f;

        private MapProfile _profile;

        private Vector3 World(ParkingLotSurface s, float2 local, float altitude, float extra = 0f)
        {
            var p = s.ToWorld(local);
            return new Vector3(p.x, _profile.ToWorldY(altitude) + extra, p.y);
        }

        private void BuildSurface(ParkingLotSurface s)
        {
            var w = s.CellsX + 1;
            var verts = new Vector3[w * (s.CellsZ + 1)];
            for (var j = 0; j <= s.CellsZ; j++)
            {
                for (var i = 0; i <= s.CellsX; i++)
                {
                    verts[j * w + i] = World(s, s.VertexLocal(i, j), s.VertexAltitude(i, j));
                }
            }

            var tris = new int[s.CellsX * s.CellsZ * 6];
            var t = 0;
            for (var j = 0; j < s.CellsZ; j++)
            {
                for (var i = 0; i < s.CellsX; i++)
                {
                    var a = j * w + i;
                    var b = a + 1;
                    var c = a + w;
                    var d = c + 1;
                    tris[t++] = a;
                    tris[t++] = c;
                    tris[t++] = b;
                    tris[t++] = b;
                    tris[t++] = c;
                    tris[t++] = d;
                }
            }

            Fill(_surface, verts, tris, RoadGeometry.SwatchSnow, RoadGeometry.KindSnow, _ => SurfaceAo);
        }

        /// <summary>A skirt along the four edges from the surface down to <see cref="KerbDepthM"/> below the ground.</summary>
        private void BuildKerb(ParkingLotSurface s)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            void Edge(int count, System.Func<int, (int i, int j)> vertex, bool flip)
            {
                for (var k = 0; k < count; k++)
                {
                    var (i0, j0) = vertex(k);
                    var (i1, j1) = vertex(k + 1);
                    var l0 = s.VertexLocal(i0, j0);
                    var l1 = s.VertexLocal(i1, j1);
                    var start = verts.Count;
                    verts.Add(World(s, l0, s.VertexAltitude(i0, j0)));
                    verts.Add(World(s, l1, s.VertexAltitude(i1, j1)));
                    verts.Add(World(s, l0, s.GroundAltitudeAt(s.ToWorld(l0)) - KerbDepthM));
                    verts.Add(World(s, l1, s.GroundAltitudeAt(s.ToWorld(l1)) - KerbDepthM));
                    if (flip)
                    {
                        tris.AddRange(new[] { start, start + 1, start + 2, start + 2, start + 1, start + 3 });
                    }
                    else
                    {
                        tris.AddRange(new[] { start, start + 2, start + 1, start + 1, start + 2, start + 3 });
                    }
                }
            }

            Edge(s.CellsX, k => (k, 0), true); // back
            Edge(s.CellsX, k => (k, s.CellsZ), false); // front
            Edge(s.CellsZ, k => (0, k), false); // left
            Edge(s.CellsZ, k => (s.CellsX, k), true); // right
            Fill(_kerb, verts.ToArray(), tris.ToArray(), SwatchConcrete, KindConcrete, i => i % 4 < 2 ? 1f : 0.45f);
        }

        /// <summary>One marked bay per space, in the rows <see cref="BuiltParkingLot.BayPosition"/> parks cars in.</summary>
        private void BuildLines(ParkingLotSurface s)
        {
            var size = s.SizeM;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            void Line(float2 a, float2 b)
            {
                var dir = math.normalizesafe(b - a);
                var side = new float2(-dir.y, dir.x) * (LineWidth * 0.5f);
                var start = verts.Count;
                foreach (var p in new[] { a - side, a + side, b - side, b + side })
                {
                    verts.Add(World(s, p, s.SurfaceAltitudeAtLocal(p), Lift));
                }

                tris.AddRange(new[] { start, start + 1, start + 2, start + 2, start + 1, start + 3 });
            }

            var layout = ParkingLotDesign.LayoutOf(size);
            var cellX = layout.CellX;
            var depth = layout.BayDepth * 0.5f;
            BayCount = 0;
            for (var b = 0; b < layout.Spaces; b++)
            {
                var centre = layout.BayCentre(b);
                var cx = centre.x;
                var cz = centre.y;
                Line(new float2(cx - cellX * 0.5f, cz - depth), new float2(cx - cellX * 0.5f, cz + depth));
                if (layout.ColumnOf(b) == layout.PerRow - 1 || b == layout.Spaces - 1)
                {
                    Line(new float2(cx + cellX * 0.5f, cz - depth), new float2(cx + cellX * 0.5f, cz + depth));
                }

                BayCount++;
            }

            Fill(_lines, verts.ToArray(), tris.ToArray(), SwatchSlate, RoadGeometry.KindPlain, _ => 1f);
            BuildLanes(s, layout);
        }

        /// <summary>The 8 m entry road: the outer 4 m on the ground in the road look, the inner 4 m a ramp up to the surface.</summary>
        private void BuildEntryRoad(ParkingLotSurface s)
        {
            var half = s.SizeM.y * 0.5f;
            var ramp = InfrastructureTuning.LotRampM;
            var length = InfrastructureTuning.LotEntryRoadM;
            const int RampSteps = 4;

            // Ramp: a strip from the front edge (t = 0) to its foot (t = 1), with side skirts to the ground.
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (var k = 0; k <= RampSteps; k++)
            {
                var t = k / (float)RampSteps;
                var y = half + ramp * t;
                var alt = s.RampAltitude(t);
                foreach (var x in new[] { -RoadNetworkHalfWidth, RoadNetworkHalfWidth })
                {
                    var l = new float2(x, y);
                    verts.Add(World(s, l, alt));
                    verts.Add(World(s, l, s.GroundAltitudeAt(s.ToWorld(l)) - KerbDepthM));
                }
            }

            for (var k = 0; k < RampSteps; k++)
            {
                var a = k * 4;
                var b = a + 4;
                // top: left top (a), right top (a + 2)
                tris.AddRange(new[] { a, b, a + 2, a + 2, b, b + 2 });
                // left skirt
                tris.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                // right skirt
                tris.AddRange(new[] { a + 2, b + 2, a + 3, a + 3, b + 2, b + 3 });
            }

            Fill(_ramp, verts.ToArray(), tris.ToArray(), SwatchGraphite, RoadGeometry.KindAsphalt, i => i % 2 == 0 ? 0.95f : 0.5f);

            // The outer part in the road look, following the ground.
            const int RoadSteps = 4;
            verts.Clear();
            tris.Clear();
            for (var k = 0; k <= RoadSteps; k++)
            {
                var y = half + ramp + (length - ramp) * k / RoadSteps;
                foreach (var x in new[] { -RoadNetworkHalfWidth, RoadNetworkHalfWidth })
                {
                    var l = new float2(x, y);
                    verts.Add(World(s, l, s.GroundAltitudeAt(s.ToWorld(l)), RoadLift));
                }
            }

            for (var k = 0; k < RoadSteps; k++)
            {
                var a = k * 2;
                tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
            }

            Fill(_road, verts.ToArray(), tris.ToArray());
        }

        /// <summary>
        /// Writes a mesh; with a swatch it also gets the finish-step channels of the detail material (UV0 on the swatch,
        /// UV1 in metres projected along the dominant normal axis, R = AO from <paramref name="ao"/>, G = kind).
        /// </summary>
        private static void Fill(Mesh mesh, Vector3[] verts, int[] tris, int swatch = -1, int kind = 0, System.Func<int, float> ao = null)
        {
            mesh.Clear();
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (swatch < 0)
            {
                return;
            }

            var normals = mesh.normals;
            var uv0 = new Vector2[verts.Length];
            var uv1 = new Vector2[verts.Length];
            var colours = new Color32[verts.Length];
            var swatchUv = RoadGeometry.SwatchUv(swatch);
            for (var i = 0; i < verts.Length; i++)
            {
                var n = normals[i];
                var v = verts[i];
                uv0[i] = swatchUv;
                uv1[i] = Mathf.Abs(n.y) >= 0.7f ? new Vector2(v.x, v.z) : Mathf.Abs(n.x) > Mathf.Abs(n.z) ? new Vector2(v.z, v.y) : new Vector2(v.x, v.y);
                colours[i] = RoadGeometry.Finish(ao?.Invoke(i) ?? 1f, kind);
            }

            mesh.uv = uv0;
            mesh.SetUVs(1, uv1);
            mesh.colors32 = colours;
        }

        private Renderer Part(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        /// <summary>
        /// The shared palette detail material of the mesh set (game-art-detail-infrastructure 5.1); a plain lit
        /// fallback only when the set has not been built.
        /// </summary>
        private static Material DetailMaterial()
        {
            var set = InfrastructureMeshSet.Load();
            return set != null && set.Detail != null ? set.Detail : _surfaceMaterial ??= Lit("Parking lot", new Color(0.86f, 0.88f, 0.92f));
        }

        /// <summary>
        /// The lot's lamp posts, pay machine and entrance sign (game-art-detail-infrastructure 5.2, design D5), in the
        /// lot's frame: lamps every perimeter / count along the front and back margins between the edge and the first
        /// bay row (bays reach the side edges, so the sides carry none), never within 4 m of the entry road; the pay
        /// machine 3 m right of the entry and the sign 2 m left of it, both on the front margin facing out.
        /// </summary>
        private void BuildFurniture(ParkingLotSurface s)
        {
            var size = s.SizeM;
            var layout = ParkingLotDesign.LayoutOf(size);
            var margin = (layout.CellZ - layout.BayDepth) * 0.5f;
            var inset = math.min(0.3f, margin * 0.5f);
            var count = LampCountOf(size);
            _lampLocal.Clear();
            // Even spacing along the two long edges together; the front skips the entry road and 4 m either side.
            var keepOut = RoadNetworkHalfWidth + 4f;
            var front = count - count / 2;
            var back = count / 2;
            PlaceRow(_lampLocal, size.x, size.y * 0.5f - inset, front, keepOut);
            PlaceRow(_lampLocal, size.x, -size.y * 0.5f + inset, back, 0f);
            _lampMatrices.Clear();
            foreach (var (local, facing) in _lampLocal)
            {
                _lampMatrices.Add(Matrix(s, local, facing));
            }

            PayMachineLocal = new float2(RoadNetworkHalfWidth + 3f, size.y * 0.5f - inset);
            SignLocal = new float2(-RoadNetworkHalfWidth - 2f, size.y * 0.5f - inset);
            _payMatrix = Matrix(s, PayMachineLocal, 180f);
            _signMatrix = Matrix(s, SignLocal, 180f);
        }

        private static void PlaceRow(List<(float2, float)> into, float width, float z, int count, float keepOut)
        {
            if (count <= 0)
            {
                return;
            }

            // Spread over the usable stretches: the whole edge, or the two parts beside the entry.
            var usable = width - 2f * keepOut;
            for (var k = 0; k < count; k++)
            {
                var t = (k + 0.5f) / count * usable - usable * 0.5f;
                var x = keepOut > 0f ? t + math.sign(t == 0f ? 1f : t) * keepOut : t;
                // Lamps on the front face into the lot (their arm over the lanes), on the back too.
                into.Add((new float2(math.clamp(x, -width * 0.5f + 0.5f, width * 0.5f - 0.5f), z), z > 0f ? 90f : -90f));
            }
        }

        /// <summary>Lamp posts of a lot of <paramref name="sizeM"/>: at least two and about one per 30 m of edge.</summary>
        public static int LampCountOf(float2 sizeM) => math.max(2, (int)math.round((sizeM.x + sizeM.y) * 2f / 30f));

        private Matrix4x4 Matrix(ParkingLotSurface s, float2 local, float yawInLot) =>
            Matrix4x4.TRS(World(s, local, s.SurfaceAltitudeAtLocal(local)), Quaternion.Euler(0f, YawDegrees + yawInLot, 0f), Vector3.one);

        private readonly List<(float2 Local, float Facing)> _lampLocal = new List<(float2, float)>();
        private readonly List<Matrix4x4> _lampMatrices = new List<Matrix4x4>();
        private readonly List<Matrix4x4> _one = new List<Matrix4x4> { Matrix4x4.identity };
        private Matrix4x4 _payMatrix;
        private Matrix4x4 _signMatrix;
        private MaterialPropertyBlock _night;

        /// <summary>The lamp posts' positions in the lot's frame (for tests).</summary>
        public IEnumerable<float2> LampLocals
        {
            get
            {
                foreach (var (local, _) in _lampLocal)
                {
                    yield return local;
                }
            }
        }

        public int LampCount => _lampLocal.Count;

        public float2 PayMachineLocal { get; private set; }

        public float2 SignLocal { get; private set; }

        /// <summary>The packed night-light value the lamps draw with; 0 (dark) until a built lot sets it.</summary>
        public uint NightUserValue { get; private set; }

        /// <summary>Lights the lamps at night (built lots only; previews and thumbnails never call this).</summary>
        public void SetNightLight(uint userValue) => NightUserValue = userValue;

        /// <summary>Furniture draws in the last frame (for tests).</summary>
        public int FurnitureDraws { get; private set; }

        private void LateUpdate() => DrawFurniture();

        /// <summary>Draws the lamps, pay machine and sign instanced on the shared detail material, never catching input.</summary>
        public void DrawFurniture()
        {
            FurnitureDraws = 0;
            var set = InfrastructureMeshSet.Load();
            if (set == null || set.Detail == null || !set.LampPost.IsComplete || _lampMatrices.Count == 0)
            {
                return;
            }

            var cam = Camera.main;
            var distance = cam != null ? (cam.transform.position - (Vector3)_lampMatrices[0].GetColumn(3)).sqrMagnitude : 0f;
            var lod = distance > 150f * 150f ? 1 : 0;
            if (distance > 600f * 600f)
            {
                return; // LOD2: not drawn beyond 600 m (design D7)
            }

            _night ??= new MaterialPropertyBlock();
            _night.Clear();
            if (NightUserValue != 0)
            {
                _night.SetInteger(UserValueId, unchecked((int)NightUserValue));
            }

            var rp = new RenderParams(set.Detail) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, matProps = _night, layer = 2 };
            Graphics.RenderMeshInstanced(rp, set.LampPost.Of(lod), 0, _lampMatrices);
            _one[0] = _payMatrix;
            Graphics.RenderMeshInstanced(rp, set.PayMachine.Of(lod), 0, _one);
            _one[0] = _signMatrix;
            Graphics.RenderMeshInstanced(rp, set.EntranceSign.Of(lod), 0, _one);
            FurnitureDraws = 3;
        }

        private static readonly int UserValueId = Shader.PropertyToID("_MogulUserValue");

        /// <summary>The driving lanes between the bay rows: asphalt strips 1 cm over the packed snow (design D5).</summary>
        private void BuildLanes(ParkingLotSurface s, ParkingLotDesign.BayLayout layout)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var half = s.SizeM * 0.5f;
            var edges = new List<float> { half.y };
            for (var r = 0; r < layout.Rows; r++)
            {
                var cz = layout.RowFrontZ(r) - layout.CellZ * 0.5f;
                edges.Add(cz + layout.BayDepth * 0.5f);
                edges.Add(cz - layout.BayDepth * 0.5f);
            }

            edges.Add(-half.y);
            for (var k = 0; k + 1 < edges.Count; k += 2)
            {
                var z0 = edges[k];
                var z1 = edges[k + 1];
                if (z0 - z1 < 0.4f)
                {
                    continue;
                }

                var cols = math.max(1, (int)math.ceil(s.SizeM.x / 5f));
                var start = verts.Count;
                for (var c = 0; c <= cols; c++)
                {
                    var x = -half.x + s.SizeM.x * c / cols;
                    foreach (var z in new[] { z0 - 0.1f, z1 + 0.1f })
                    {
                        var p = new float2(x, z);
                        verts.Add(World(s, p, s.SurfaceAltitudeAtLocal(p), 0.01f));
                    }
                }

                for (var c = 0; c < cols; c++)
                {
                    var a = start + c * 2;
                    tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }

            Fill(_lanes, verts.ToArray(), tris.ToArray(), SwatchGraphite, RoadGeometry.KindAsphalt, _ => 0.95f);
        }

        private const int SwatchConcrete = 26, SwatchSlate = 10, SwatchGraphite = 62, KindConcrete = 11;

        /// <summary>Packed snow: the snow kind a little under full white.</summary>
        private const float SurfaceAo = 0.9f;

        private Mesh _lanes;

        public Mesh LanesMesh => _lanes;

        private static Material RoadMaterial() => _roadMaterial ??= Lit("Parking lot entry road", SceneColours.RoadSurface);

        private static Material Lit(string name, Color colour)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", colour);
            return material;
        }

        private void OnDestroy()
        {
            foreach (var mesh in new[] { _surface, _kerb, _lines, _lanes, _ramp, _road })
            {
                if (mesh != null)
                {
                    Destroy(mesh);
                }
            }
        }
    }
}
