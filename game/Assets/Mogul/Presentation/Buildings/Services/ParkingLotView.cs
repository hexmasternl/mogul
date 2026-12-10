using Mogul.Simulation.Terrain;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Buildings.Services
{
    /// <summary>
    /// A parking lot (parking-lots spec, task 3.2): a quad that follows the ground under its 40 × 25 m footprint, snowy
    /// like the ground around it, with the bay lines drawn on it and an entrance sign at the front edge. Built from
    /// code (no prefab), so the lot needs no art yet.
    /// </summary>
    public sealed class ParkingLotView : MonoBehaviour
    {
        /// <summary>How far the surface floats above the ground (no z-fighting with the terrain).</summary>
        public const float Lift = 0.08f;

        private const int CellsX = 8;
        private const int CellsZ = 5;
        private const float BayWidth = 2.6f;
        private const float BayDepth = 5f;
        private const float LineWidth = 0.15f;

        private static Material _surfaceMaterial;
        private static Material _lineMaterial;
        private static Material _signMaterial;

        private Mesh _surface;
        private Mesh _lines;
        private Transform _sign;

        public int LotId { get; set; } = -1;

        public float2 Centre { get; private set; }

        public float YawDegrees { get; private set; }

        public float2 SizeM { get; private set; } = ParkingLotDesign.FootprintM;

        /// <summary>Bays drawn by the last <see cref="Build"/> (one per space).</summary>
        public int BayCount { get; private set; }

        /// <summary>The surface, line and sign renderers (for the preview's tint).</summary>
        public Renderer[] Renderers { get; private set; } = new Renderer[0];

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
            _surface = new Mesh { name = "Parking lot surface" };
            _lines = new Mesh { name = "Parking lot bays" };
            var surface = Part("Surface", _surface, SurfaceMaterial());
            var lines = Part("Bays", _lines, LineMaterial());
            _sign = new GameObject("Entrance sign").transform;
            _sign.SetParent(transform, false);
            var post = Cube(_sign, "Post", new Vector3(0f, 1.1f, 0f), new Vector3(0.15f, 2.2f, 0.15f));
            var board = Cube(_sign, "Board", new Vector3(0f, 2.2f, 0f), new Vector3(1.4f, 0.9f, 0.1f));
            Renderers = new[] { surface, lines, post, board };
        }

        /// <summary>Lays the lot over the ground at <paramref name="centre"/> turned by <paramref name="yawDegrees"/>.</summary>
        public void Build(HeightField field, float2 centre, float yawDegrees, float2? sizeM = null)
        {
            Centre = centre;
            YawDegrees = yawDegrees;
            var size = sizeM ?? ParkingLotDesign.FootprintM;
            SizeM = size;
            var verts = new Vector3[(CellsX + 1) * (CellsZ + 1)];
            var tris = new int[CellsX * CellsZ * 6];
            for (var j = 0; j <= CellsZ; j++)
            {
                for (var i = 0; i <= CellsX; i++)
                {
                    var local = new float2((i / (float)CellsX - 0.5f) * size.x, (j / (float)CellsZ - 0.5f) * size.y);
                    verts[j * (CellsX + 1) + i] = Ground(field, centre, yawDegrees, local);
                }
            }

            var t = 0;
            for (var j = 0; j < CellsZ; j++)
            {
                for (var i = 0; i < CellsX; i++)
                {
                    var a = j * (CellsX + 1) + i;
                    var b = a + 1;
                    var c = a + CellsX + 1;
                    var d = c + 1;
                    tris[t++] = a;
                    tris[t++] = c;
                    tris[t++] = b;
                    tris[t++] = b;
                    tris[t++] = c;
                    tris[t++] = d;
                }
            }

            _surface.Clear();
            _surface.vertices = verts;
            _surface.triangles = tris;
            _surface.RecalculateNormals();
            _surface.RecalculateBounds();
            BuildLines(field, centre, yawDegrees, size);
            var entrance = new float2(0f, size.y * 0.5f + 1.5f);
            var at = Ground(field, centre, yawDegrees, entrance);
            _sign.position = at;
            _sign.rotation = Quaternion.Euler(0f, yawDegrees, 0f);
        }

        /// <summary>Two rows of bays, back to back along the middle, with the drive on either side.</summary>
        private void BuildLines(HeightField field, float2 centre, float yaw, float2 size)
        {
            var bays = (int)(size.x / BayWidth);
            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            void Line(float2 a, float2 b)
            {
                var dir = math.normalizesafe(b - a);
                var side = new float2(-dir.y, dir.x) * (LineWidth * 0.5f);
                var start = verts.Count;
                verts.Add(Ground(field, centre, yaw, a - side, 0.02f));
                verts.Add(Ground(field, centre, yaw, a + side, 0.02f));
                verts.Add(Ground(field, centre, yaw, b - side, 0.02f));
                verts.Add(Ground(field, centre, yaw, b + side, 0.02f));
                tris.AddRange(new[] { start, start + 1, start + 2, start + 2, start + 1, start + 3 });
            }

            // One marked bay per space, in the rows BuiltParkingLot.BayPosition parks cars in (game-play-parking-roads-shuttle 3.2).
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

            _ = bays;
            _lines.Clear();
            _lines.SetVertices(verts);
            _lines.SetTriangles(tris, 0);
            _lines.RecalculateNormals();
            _lines.RecalculateBounds();
        }

        private static Vector3 Ground(HeightField field, float2 centre, float yaw, float2 local, float extra = 0f)
        {
            var p = Mogul.Simulation.Services.ServiceBuildingPlacement.ToWorld(centre, yaw, local);
            var altitude = field != null ? field.AltitudeAt(p.x, p.y) : 0f;
            return new Vector3(p.x, MapAltitude.ToWorldY(altitude) + Lift + extra, p.y);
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

        private static Material LineMaterial() => _lineMaterial ??= Lit("Parking lot bays", new Color(0.32f, 0.36f, 0.45f));

        private static Material SignMaterial() => _signMaterial ??= Lit("Parking lot sign", new Color(0.13f, 0.35f, 0.75f));

        private static Material Lit(string name, Color colour)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", colour);
            return material;
        }

        private void OnDestroy()
        {
            if (_surface != null)
            {
                Destroy(_surface);
            }

            if (_lines != null)
            {
                Destroy(_lines);
            }
        }
    }
}
