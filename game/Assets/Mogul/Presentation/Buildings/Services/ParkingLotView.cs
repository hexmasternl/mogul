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

        private const float BayDepth = 5f;
        private const float LineWidth = 0.15f;
        private const float RoadLift = 0.08f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private static Material _surfaceMaterial;
        private static Material _kerbMaterial;
        private static Material _lineMaterial;
        private static Material _signMaterial;
        private static Material _roadMaterial;

        private Mesh _surface;
        private Mesh _kerb;
        private Mesh _lines;
        private Mesh _ramp;
        private Mesh _road;
        private Renderer _roadRenderer;
        private Transform _sign;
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
            var surface = Part("Surface", _surface, SurfaceMaterial());
            var kerb = Part("Kerb", _kerb, KerbMaterial());
            var lines = Part("Bays", _lines, LineMaterial());
            var ramp = Part("Ramp", _ramp, SurfaceMaterial());
            _roadRenderer = Part("Entry road", _road, RoadMaterial());
            _roadTint = new MaterialPropertyBlock();
            _sign = new GameObject("Entrance sign").transform;
            _sign.SetParent(transform, false);
            var post = Cube(_sign, "Post", new Vector3(0f, 1.1f, 0f), new Vector3(0.15f, 2.2f, 0.15f));
            var board = Cube(_sign, "Board", new Vector3(0f, 2.2f, 0f), new Vector3(1.4f, 0.9f, 0.1f));
            Renderers = new[] { surface, kerb, lines, ramp, post, board };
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

        /// <summary>Builds the lot over the ground at <paramref name="centre"/> turned by <paramref name="yawDegrees"/>.</summary>
        public void Build(HeightField field, float2 centre, float yawDegrees, float2? sizeM = null)
        {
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
            var entrance = new float2(-RoadNetworkHalfWidth - 1.5f, size.y * 0.5f - 0.5f);
            _sign.position = World(surface, entrance, surface.SurfaceAltitudeAtLocal(entrance));
            _sign.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
        }

        private const float RoadNetworkHalfWidth = RoadNetwork.Width * 0.5f;

        private static Vector3 World(ParkingLotSurface s, float2 local, float altitude, float extra = 0f)
        {
            var p = s.ToWorld(local);
            return new Vector3(p.x, MapAltitude.ToWorldY(altitude) + extra, p.y);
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

            Fill(_surface, verts, tris);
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
            Fill(_kerb, verts.ToArray(), tris.ToArray());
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

            var spaces = ParkingLotDesign.SpacesOf(size);
            var perRow = math.max(1, (int)math.floor(size.x / 2.5f));
            var rows = math.max(1, (spaces + perRow - 1) / perRow);
            var cellX = size.x / perRow;
            var cellZ = size.y / rows;
            var depth = math.min(BayDepth, cellZ * 0.8f) * 0.5f;
            BayCount = 0;
            for (var b = 0; b < spaces; b++)
            {
                var row = b / perRow;
                var col = b % perRow;
                var cx = -size.x * 0.5f + (col + 0.5f) * cellX;
                var cz = size.y * 0.5f - (row + 0.5f) * cellZ;
                Line(new float2(cx - cellX * 0.5f, cz - depth), new float2(cx - cellX * 0.5f, cz + depth));
                if (col == perRow - 1 || b == spaces - 1)
                {
                    Line(new float2(cx + cellX * 0.5f, cz - depth), new float2(cx + cellX * 0.5f, cz + depth));
                }

                BayCount++;
            }

            Fill(_lines, verts.ToArray(), tris.ToArray());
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

            Fill(_ramp, verts.ToArray(), tris.ToArray());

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

        private static void Fill(Mesh mesh, Vector3[] verts, int[] tris)
        {
            mesh.Clear();
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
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

        private static Renderer Cube(Transform parent, string name, Vector3 at, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var collider = go.GetComponent<Collider>();
            if (Application.isPlaying)
            {
                Destroy(collider);
            }
            else
            {
                DestroyImmediate(collider);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = SignMaterial();
            return renderer;
        }

        private static Material SurfaceMaterial() => _surfaceMaterial ??= Lit("Parking lot snow", new Color(0.86f, 0.88f, 0.92f));

        private static Material KerbMaterial() => _kerbMaterial ??= Lit("Parking lot kerb", new Color(0.78f, 0.80f, 0.84f));

        private static Material LineMaterial() => _lineMaterial ??= Lit("Parking lot bays", new Color(0.32f, 0.36f, 0.45f));

        private static Material SignMaterial() => _signMaterial ??= Lit("Parking lot sign", new Color(0.13f, 0.35f, 0.75f));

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
            foreach (var mesh in new[] { _surface, _kerb, _lines, _ramp, _road })
            {
                if (mesh != null)
                {
                    Destroy(mesh);
                }
            }
        }
    }
}
