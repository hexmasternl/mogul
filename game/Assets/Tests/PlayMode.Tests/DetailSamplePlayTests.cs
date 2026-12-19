#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The imported DetailSample (game-art-detail-foundation 4.3; spec: channels survive the import, unknown kind
    /// falls back to plain, snow on snow stays bright): UV0, UV1 `Detail` in metres along the shader's tangent axes,
    /// the night UV set and the AO colour hold the values Blender wrote (art/blender/test/DetailSample.probes.json),
    /// AO reads back linear, snow lying on snow has AO 1, every kind is present, and an unknown kind renders plain.
    /// </summary>
    public sealed class DetailSamplePlayTests
    {
        public const string ModelPath = "Assets/Mogul/Content/Models/Test/DetailSample.fbx";

        private static string ProbesPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "art", "blender", "test",
            "DetailSample.probes.json"));

        private DetailTestScene _scene;

        [TearDown]
        public void TearDown()
        {
            _scene?.Dispose();
            _scene = null;
        }

        public static Mesh LoadMesh(string name)
        {
            var mesh = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().FirstOrDefault(m => m.name == name);
            Assert.IsNotNull(mesh, $"{ModelPath} holds the mesh {name}");
            return mesh;
        }

        [Serializable]
        private sealed class Probe
        {
            public float[] co;
            public float[] normal;
            public float[] uv0;
            public float[] uv1;
            public float ao;
            public float g;
            public float seed;
        }

        [Serializable]
        private sealed class ObjectProbes
        {
            public string name;
            public float ao_min;
            public float ao_max;
            public Probe[] probes;
        }

        [Serializable]
        private sealed class ProbeFile
        {
            public ObjectProbes[] objects;
        }

        private static IEnumerable<(string Name, ObjectProbes Data)> LoadProbes()
        {
            Assert.IsTrue(File.Exists(ProbesPath), ProbesPath);
            var file = JsonUtility.FromJson<ProbeFile>(File.ReadAllText(ProbesPath));
            Assert.IsNotNull(file?.objects);
            Assert.That(file.objects.Length, Is.EqualTo(4), "LOD0, LOD1 and their snow caps");
            return file.objects.Select(o => (o.name, o));
        }

        private static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);

        /// <summary>Blender object space to the imported mesh's space: (x, y, z) -> (x, z, y) (FBX forward -Z, up Y, Unity's import).</summary>
        public static Vector3 FromBlender(Vector3 b) => DetailTestScene.FromBlender(b);

        [Test]
        public void Channels_SurviveTheImport()
        {
            foreach (var name in new[] { "DetailSample_LOD0", "DetailSample_SnowCap_LOD0", "DetailSample_LOD1", "DetailSample_SnowCap_LOD1" })
            {
                var mesh = LoadMesh(name);
                Assert.IsTrue(mesh.HasVertexAttribute(VertexAttribute.TexCoord0), $"{name}: UV0 palette");
                Assert.IsTrue(mesh.HasVertexAttribute(VertexAttribute.TexCoord1), $"{name}: UV1 Detail");
                Assert.IsTrue(mesh.HasVertexAttribute(VertexAttribute.TexCoord2), $"{name}: UV2 night data");
                Assert.IsTrue(mesh.HasVertexAttribute(VertexAttribute.Color), $"{name}: AO colour");
                Assert.IsFalse(mesh.HasVertexAttribute(VertexAttribute.Tangent), $"{name}: no tangents (the shader builds its frame)");
            }

            var root = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var materials = root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null)
                .Select(m => m.name).Distinct().OrderBy(n => n).ToArray();
            Debug.Log("[Detail] DetailSample materials: " + string.Join(", ", materials));
            CollectionAssert.AreEquivalent(new[] { "BuildingRoofDetail_Moderate", "MogulPaletteDetail" }, materials,
                "one detail material for every kind, the detail roof for the roof faces");
        }

        [Test]
        public void Probes_HoldTheBlenderValues_AoReadsBackLinear()
        {
            var probes = LoadProbes();
            var linearChecked = 0;
            foreach (var (name, data) in probes)
            {
                var mesh = DetailTestScene.Read(LoadMesh(name));
                var pos = mesh.Vertices;
                var nrm = mesh.Normals;
                var uv0 = mesh.Uv0;
                var uv1 = mesh.Uv1;
                var uv2 = mesh.Uv2;
                var colours = mesh.Colors;
                foreach (var p in data.probes)
                {
                    var at = FromBlender(V(p.co));
                    var n = FromBlender(V(p.normal));
                    var u1 = new Vector2(p.uv1[0], p.uv1[1]);
                    var i = Enumerable.Range(0, pos.Length).FirstOrDefault(k =>
                        (pos[k] - at).sqrMagnitude < 4e-6f && Vector3.Dot(nrm[k], n) > 0.999f && (uv1[k] - u1).sqrMagnitude < 4e-6f &&
                        Mathf.Abs(colours[k].g - p.g) < 0.003f && Mathf.Abs(colours[k].r - p.ao) < 0.003f);
                    var found = (pos[i] - at).sqrMagnitude < 4e-6f && (uv1[i] - u1).sqrMagnitude < 4e-6f;
                    Assert.IsTrue(found, $"{name}: a vertex at {at} (Blender {V(p.co)}) with normal {n}, Detail {u1}, AO {p.ao}, kind {p.g * 255:0}");
                    Assert.AreEqual(p.uv0[0], uv0[i].x, 1e-4f, $"{name} UV0.x");
                    Assert.AreEqual(p.uv0[1], uv0[i].y, 1e-4f, $"{name} UV0.y");
                    Assert.AreEqual(p.seed, uv2[i].x, 1e-5f, $"{name} night seed (UV2.x)");
                    Assert.AreEqual(Mathf.Round(p.g * 255f), Mathf.Round(colours[i].g * 255f), $"{name} kind (G)");
                    Assert.AreEqual(p.ao, colours[i].r, 0.003f, $"{name} AO (R)");
                    if (p.ao > 0.3f && p.ao < 0.7f)
                    {
                        // sRGB-encoded storage would read 0.58-0.85 or 0.07-0.45 here: off by more than 0.05.
                        var srgb = Mathf.LinearToGammaSpace(p.ao);
                        Assert.That(Mathf.Abs(colours[i].r - p.ao), Is.LessThan(Mathf.Abs(srgb - p.ao) / 10f), $"{name}: AO {p.ao} reads back linear");
                        linearChecked++;
                    }
                }
            }

            Assert.That(linearChecked, Is.GreaterThan(5), "mid-range AO values checked for linear storage");
        }

        [Test]
        public void DetailUv_IsInMetres_AlongTheShaderAxes()
        {
            var mesh = DetailTestScene.Read(LoadMesh("DetailSample_LOD0"));
            var pos = mesh.Vertices;
            var nrm = mesh.Normals;
            var uv = mesh.Uv1;
            var tris = mesh.Triangles;
            int checkedTris = 0, wrong = 0, walls = 0, offScale = 0;
            var example = "";
            for (var t = 0; t < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                Vector3 e1 = pos[b] - pos[a], e2 = pos[c] - pos[a];
                Vector2 d1 = uv[b] - uv[a], d2 = uv[c] - uv[a];
                var det = d1.x * d2.y - d2.x * d1.y;
                var n = nrm[a];
                var abs = new[] { Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z) }.OrderByDescending(x => x).ToArray();
                if (Mathf.Abs(det) < 1e-5f || abs[0] - abs[1] < 1e-2f)
                {
                    continue; // degenerate in UV, or two axes tie (45-degree bevels): either projection is right
                }

                // The gradients of u and v on the triangle's plane (dual basis of the edges): the directions the
                // shader's frame takes (its axes projected onto the face, surface-gradient style).
                var face = Vector3.Cross(e1, e2);
                var area = Vector3.Dot(face.normalized, face);
                if (area < 1e-6f)
                {
                    continue;
                }

                var fn = face.normalized;
                Vector3 e1Dual = Vector3.Cross(e2, fn) / area, e2Dual = Vector3.Cross(fn, e1) / area;
                var gradU = d1.x * e1Dual + d2.x * e2Dual;
                var gradV = d1.y * e1Dual + d2.y * e2Dual;
                var (u, v) = DetailTestScene.DetailAxes(n);
                Vector3 Project(Vector3 x) => (x - fn * Vector3.Dot(fn, x)).normalized;
                checkedTris++;
                if (Vector3.Dot(gradU.normalized, Project(u)) < 0.99f || Vector3.Dot(gradV.normalized, Project(v)) < 0.99f)
                {
                    wrong++;
                    example = example.Length > 0 ? example : $"normal {n}: mesh grad u {gradU.normalized}, v {gradV.normalized}; shader u {u}, v {v}";
                }

                if (Mathf.Abs(n.y) < 1e-3f && abs[0] > 0.999f) // an axis-aligned wall
                {
                    walls++;
                    // On a wall the Detail UV is the position in metres: u and v grow one unit per metre.
                    offScale += Mathf.Abs(gradU.magnitude - 1f) > 0.01f || Mathf.Abs(gradV.magnitude - 1f) > 0.01f ? 1 : 0;
                }
            }

            Debug.Log($"[Detail] DetailSample_LOD0: {checkedTris} triangles checked, {wrong} against the shader axes, {walls} wall triangles, {offScale} off the metre scale. {example}");
            Assert.That(checkedTris, Is.GreaterThan(1000));
            Assert.AreEqual(0, wrong, "the shader's tangent frame matches the Detail projection: " + example);
            Assert.That(walls, Is.GreaterThan(100));
            Assert.AreEqual(0, offScale, "Detail UV in metres on walls");
        }

        [Test]
        public void Kinds_EveryAtlasKindIsUsed_SnowOnSnowStaysBright()
        {
            var kinds = new HashSet<int>();
            foreach (var name in new[] { "DetailSample_LOD0", "DetailSample_SnowCap_LOD0" })
            {
                foreach (var c in DetailTestScene.Read(LoadMesh(name)).Colors)
                {
                    kinds.Add(Mathf.RoundToInt(c.g * 255f));
                }
            }

            Debug.Log("[Detail] DetailSample kinds: " + string.Join(", ", kinds.OrderBy(k => k)));
            for (var k = 0; k <= 10; k++)
            {
                Assert.Contains(k, kinds.ToList(), $"kind {k} is used by the sample");
            }

            var cap = DetailTestScene.Read(LoadMesh("DetailSample_SnowCap_LOD0"));
            var low = cap.Vertices.Select((p, i) => (p, i)).Where(x => x.p.y < 0.149f).Select(x => cap.Colors[x.i].r).ToList();
            Assert.That(low.Count, Is.GreaterThan(10), "banks reach the ground");
            Assert.That(low.Min(), Is.GreaterThanOrEqualTo(0.996f), "snow lying on snow has AO 1: no dark contact line");
            var body = DetailTestScene.Read(LoadMesh("DetailSample_LOD0")).Colors.Select(c => c.r).ToList();
            Assert.That(body.Min(), Is.GreaterThanOrEqualTo(0.3f * 0.84f - 0.004f), "AO floor 0.3, weathering to 84 %");
            Assert.That(body.Max(), Is.LessThanOrEqualTo(1.0f));
        }

        [UnityTest]
        public IEnumerator UnknownKind_RendersAsPlain()
        {
            DetailTestScene.RequireGraphics();
            _scene = new DetailTestScene(sunPitch: 40f, sunYaw: 10f);
            var material = DetailTestScene.DetailMaterial;
            var plain = _scene.Spawn(DetailTestScene.Quad(Vector3.back, Vector3.up, 2f, 2f, kind: 0, ao: 0.8f, swatch: DetailTestScene.TimberSwatch),
                material, new Vector3(0f, 30f, 0f));
            yield return null;
            var bounds = plain.GetComponent<Renderer>().bounds;
            var reference = _scene.Render(bounds, Vector3.forward, 64, 0.6f);
            var filter = plain.GetComponent<MeshFilter>();
            var results = new Dictionary<string, float>();
            foreach (var (label, g) in new[] { ("200", 200f / 255f), ("255", 1f), ("planks_h", 1f / 255f) })
            {
                filter.sharedMesh = _scene.Own(DetailTestScene.Quad(Vector3.back, Vector3.up, 2f, 2f, kind: 0, ao: 0.8f,
                    swatch: DetailTestScene.TimberSwatch, kindG: g));
                results[label] = DetailTestScene.Difference(reference, _scene.Render(bounds, Vector3.forward, 64, 0.6f));
            }

            Debug.Log("[Detail] difference from plain: " + string.Join(", ", results.Select(r => $"{r.Key} {r.Value:0.00}")));
            Assert.That(results["200"], Is.LessThan(0.01f), "kind 200 (unknown) renders as plain");
            Assert.That(results["255"], Is.LessThan(0.01f), "kind 255 (unknown) renders as plain");
            // No slice is reserved any more: concrete, ladder, asphalt, needles and strata fill 11 to 15 of the 16
            // (game-art-detail-tow-lifts, -infrastructure, -nature), so only kinds beyond the atlas still fall back to plain.
            Assert.That(results["planks_h"], Is.GreaterThan(1f), "a known kind renders its own detail");
        }
    }
}
#endif
