#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Tests
{
    /// <summary>
    /// Shared by the detail material tests (game-art-detail-foundation 3.2-4.4): the C# mirror of the `Detail` UV rule
    /// (mogul_blender.detail_uv, in Unity's frame) and of the shader's tangent axes (MogulDetailAxes), test quads with
    /// the converted channel layout (UV0 palette, UV1 Detail, UV2 window seed, colour AO + kind), and a small
    /// orthographic render of a bounds into pixels. Owns everything it creates; Dispose in TearDown.
    /// </summary>
    public sealed class DetailTestScene : System.IDisposable
    {
        public const string DetailMaterialPath = "Assets/Mogul/Content/Materials/MogulPaletteDetail.mat";
        public const string PaletteMaterialPath = "Assets/Mogul/Content/Materials/MogulPalette.mat";

        /// <summary>The palette's "snow" swatch (index 0, white).</summary>
        public static readonly Vector2 WhiteSwatch = new Vector2(0.5f / 8f, 0.5f / 8f);

        /// <summary>The palette's "timber" swatch (index 8).</summary>
        public static readonly Vector2 TimberSwatch = new Vector2(0.5f / 8f, 1.5f / 8f);

        private readonly List<Object> _owned = new List<Object>();
        private readonly AmbientMode _mode;
        private readonly Color _ambient;
        private Camera _camera;

        public DetailTestScene(float sunPitch = 50f, float sunYaw = 200f, float sunIntensity = 1.2f)
        {
            _mode = RenderSettings.ambientMode;
            _ambient = RenderSettings.ambientLight;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.38f, 0.42f);
            var sun = new GameObject("Detail test sun");
            _owned.Add(sun);
            Sun = sun.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.intensity = sunIntensity;
            Sun.shadows = LightShadows.None;
            Sun.transform.rotation = Quaternion.Euler(sunPitch, sunYaw, 0f);
        }

        public Light Sun { get; }

        public static void RequireGraphics()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Inconclusive("No graphics device (-nographics): nothing is rendered.");
            }
        }

        public static Material DetailMaterial => AssetDatabase.LoadAssetAtPath<Material>(DetailMaterialPath);

        public T Own<T>(T o) where T : Object
        {
            _owned.Add(o);
            return o;
        }

        public void Dispose()
        {
            foreach (var o in _owned)
            {
                if (o != null)
                {
                    Object.Destroy(o);
                }
            }

            _owned.Clear();
            RenderSettings.ambientMode = _mode;
            RenderSettings.ambientLight = _ambient;
        }

        // ---------- The Detail UV rule and the shader's tangent axes, in Unity's object frame ----------

        private static Vector3 ToBlender(Vector3 u) => new Vector3(u.x, u.z, u.y);

        public static Vector3 FromBlender(Vector3 b) => new Vector3(b.x, b.z, b.y);

        /// <summary>mogul_blender.detail_uv for a Unity-frame normal and point.</summary>
        public static Vector2 DetailUv(Vector3 normal, Vector3 point)
        {
            var n = ToBlender(normal);
            var p = ToBlender(point);
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            if (az >= ax && az >= ay)
            {
                if (ax < 1e-3f && ay < 1e-3f)
                {
                    return new Vector2(p.x, p.y);
                }

                return ay >= ax ? new Vector2(p.x, -Sign(n.y) * p.y) : new Vector2(p.y, -Sign(n.x) * p.x);
            }

            return ay >= ax ? new Vector2(p.x, p.z) : new Vector2(p.y, p.z);
        }

        /// <summary>MogulDetailAxes: the object-space directions in which Detail u and v grow.</summary>
        public static (Vector3 U, Vector3 V) DetailAxes(Vector3 normal)
        {
            var n = ToBlender(normal);
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            Vector3 u, v;
            if (az >= ax && az >= ay)
            {
                if (ax < 1e-3f && ay < 1e-3f)
                {
                    (u, v) = (Vector3.right, Vector3.up);
                }
                else if (ay >= ax)
                {
                    (u, v) = (Vector3.right, new Vector3(0f, n.y >= 0f ? -1f : 1f, 0f));
                }
                else
                {
                    (u, v) = (Vector3.up, new Vector3(n.x >= 0f ? -1f : 1f, 0f, 0f));
                }
            }
            else
            {
                (u, v) = ay >= ax ? (Vector3.right, Vector3.forward) : (Vector3.up, Vector3.forward);
            }

            return (FromBlender(u), FromBlender(v));
        }

        private static float Sign(float x) => x >= 0f ? 1f : -1f; // math.copysign(1, x) for x != -0

        // ---------- Reading imported meshes ----------

        /// <summary>The vertex data of a mesh, read through MeshData so non-readable imported meshes work too.</summary>
        public sealed class MeshArrays
        {
            public Vector3[] Vertices;
            public Vector3[] Normals;
            public Vector2[] Uv0;
            public Vector2[] Uv1;
            public Vector2[] Uv2;
            public Color[] Colors;
            public int[] Triangles;
        }

        public static MeshArrays Read(Mesh mesh)
        {
            using var all = Mesh.AcquireReadOnlyMeshData(mesh);
            var data = all[0];
            var n = data.vertexCount;
            T[] Get<T>(System.Action<Unity.Collections.NativeArray<T>> fill) where T : struct
            {
                using var array = new Unity.Collections.NativeArray<T>(n, Unity.Collections.Allocator.Temp);
                fill(array);
                return array.ToArray();
            }

            var result = new MeshArrays
            {
                Vertices = Get<Vector3>(a => data.GetVertices(a)),
                Normals = Get<Vector3>(a => data.GetNormals(a)),
                Uv0 = Get<Vector2>(a => data.GetUVs(0, a)),
                Uv1 = data.HasVertexAttribute(VertexAttribute.TexCoord1) ? Get<Vector2>(a => data.GetUVs(1, a)) : new Vector2[n],
                Uv2 = data.HasVertexAttribute(VertexAttribute.TexCoord2) ? Get<Vector2>(a => data.GetUVs(2, a)) : new Vector2[n],
                Colors = data.HasVertexAttribute(VertexAttribute.Color) ? Get<Color>(a => data.GetColors(a)) : new Color[n],
            };
            var triangles = new List<int>();
            for (var s = 0; s < data.subMeshCount; s++)
            {
                var desc = data.GetSubMesh(s);
                using var indices = new Unity.Collections.NativeArray<int>(desc.indexCount, Unity.Collections.Allocator.Temp);
                data.GetIndices(indices, s);
                triangles.AddRange(indices);
            }

            result.Triangles = triangles.ToArray();
            return result;
        }

        // ---------- Test meshes ----------

        /// <summary>
        /// A flat quad of <paramref name="width"/> x <paramref name="height"/> m facing <paramref name="normal"/>, split
        /// into a grid of cells, with the converted channel layout: UV0 on a palette swatch, UV1 the Detail rule, UV2.x
        /// the window seed and the colour (AO, kind / 255, 0, 1).
        /// </summary>
        public static Mesh Quad(Vector3 normal, Vector3 up, float width, float height, int kind, float ao = 1f,
            float seed = 0f, Vector2? swatch = null, int cells = 4, float kindG = -1f)
        {
            normal = normal.normalized;
            var right = Vector3.Cross(up, normal).normalized;
            up = Vector3.Cross(normal, right).normalized;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (var j = 0; j <= cells; j++)
            {
                for (var i = 0; i <= cells; i++)
                {
                    verts.Add(right * ((i / (float)cells - 0.5f) * width) + up * ((j / (float)cells - 0.5f) * height));
                }
            }

            for (var j = 0; j < cells; j++)
            {
                for (var i = 0; i < cells; i++)
                {
                    int a = j * (cells + 1) + i, b = a + 1, c = a + cells + 1, d = c + 1;
                    AddTriangle(verts, tris, normal, a, c, b);
                    AddTriangle(verts, tris, normal, b, c, d);
                }
            }

            var g = kindG >= 0f ? kindG : kind / 255f;
            var mesh = new Mesh { name = $"DetailQuad_{kind}" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.SetNormals(verts.Select(_ => normal).ToList());
            mesh.SetUVs(0, verts.Select(_ => swatch ?? WhiteSwatch).ToList());
            mesh.SetUVs(1, verts.Select(p => DetailUv(normal, p)).ToList());
            mesh.SetUVs(2, verts.Select(_ => new Vector2(seed, 0f)).ToList());
            mesh.SetColors(verts.Select(_ => new Color(ao, g, 0f, 1f)).ToList());
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddTriangle(List<Vector3> v, List<int> tris, Vector3 normal, int a, int b, int c)
        {
            // Unity's front face: Cross(b - a, c - a) along the normal.
            if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), normal) < 0f)
            {
                (b, c) = (c, b);
            }

            tris.Add(a);
            tris.Add(b);
            tris.Add(c);
        }

        public GameObject Spawn(Mesh mesh, Material material, Vector3 position, string name = "Detail quad")
        {
            Own(mesh);
            var go = Own(new GameObject(name));
            go.transform.position = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        // ---------- Rendering ----------

        /// <summary>Renders <paramref name="bounds"/> from <paramref name="towards"/> (orthographic) into pixels.</summary>
        public Color32[] Render(Bounds bounds, Vector3 towards, int size = 128, float margin = 1.05f)
        {
            if (_camera == null)
            {
                var go = Own(new GameObject("Detail test camera"));
                _camera = go.AddComponent<Camera>();
                _camera.orthographic = true;
                _camera.enabled = false;
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.backgroundColor = Color.black;
                _camera.nearClipPlane = 0.1f;
                _camera.farClipPlane = 500f;
            }

            towards = towards.normalized;
            var up = Mathf.Abs(Vector3.Dot(towards, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            _camera.transform.SetPositionAndRotation(bounds.center - towards * 100f, Quaternion.LookRotation(towards, up));
            _camera.orthographicSize = bounds.extents.magnitude * margin;
            var rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32);
            _camera.targetTexture = rt;
            _camera.Render();
            _camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var read = new Texture2D(size, size, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            RenderTexture.active = previous;
            _camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            var pixels = read.GetPixels32();
            Object.Destroy(read);
            return pixels;
        }

        /// <summary>Luminance (0-255) of each pixel.</summary>
        public static float[] Luma(Color32[] pixels) => pixels.Select(c => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b).ToArray();

        /// <summary>The mean and standard deviation of the luminance over the pixels of the centre square.</summary>
        public static (float Mean, float Std) Stats(Color32[] pixels, float centre = 0.5f)
        {
            var size = Mathf.RoundToInt(Mathf.Sqrt(pixels.Length));
            var lo = Mathf.RoundToInt(size * (0.5f - centre / 2f));
            var hi = Mathf.RoundToInt(size * (0.5f + centre / 2f));
            var values = new List<float>();
            for (var y = lo; y < hi; y++)
            {
                for (var x = lo; x < hi; x++)
                {
                    var c = pixels[y * size + x];
                    values.Add(0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b);
                }
            }

            var mean = values.Average();
            var std = Mathf.Sqrt(values.Sum(v => (v - mean) * (v - mean)) / values.Count);
            return (mean, std);
        }

        /// <summary>The mean absolute per-channel difference of two equal-sized images.</summary>
        public static float Difference(Color32[] a, Color32[] b)
        {
            double sum = 0;
            for (var i = 0; i < a.Length; i++)
            {
                sum += Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
            }

            return (float)(sum / (a.Length * 3.0));
        }
    }
}
#endif
