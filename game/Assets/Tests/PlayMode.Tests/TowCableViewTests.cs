#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>The cable ribbon (tow lifts task 5.2): one closed loop, one draw call, unbroken from afar.</summary>
    public sealed class TowCableViewTests
    {
        private const int CableLayer = 31;
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created.Where(o => o != null))
            {
                Object.Destroy(o);
            }

            _created.Clear();
        }

        private T Track<T>(T o) where T : Object
        {
            _created.Add(o);
            return o;
        }

        private TowLiftView View(in TowLiftType type, float length)
        {
            var plan = TowLiftViewTests.Plan(type, new SlopeTowTerrain(bump: 2f), length);
            var view = TowLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, TowLiftViewTests.LoadSet(), plan, new TowLift(1, plan));
            Track(view.gameObject);
            return view;
        }

        [UnityTest]
        public IEnumerator Cable_IsOneClosedLoop_InOneDrawCall()
        {
            var view = View(TowLiftCatalogue.Button, 300f);
            yield return null;

            Assert.AreEqual(1, view.GetComponentsInChildren<Renderer>().Count(r => r.sharedMaterial == view.Cable.sharedMaterial), "one cable renderer");
            var mesh = view.Cable.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(1, mesh.subMeshCount, "one sub-mesh");
            Assert.AreEqual(1, view.Cable.sharedMaterials.Length, "one material");
            Assert.AreEqual("Mogul/Cable", view.Cable.sharedMaterial.shader.name);

            // A ring of quads: point i joins point i + 1 and the last joins the first.
            var points = mesh.vertexCount / 2;
            var indices = mesh.GetIndices(0);
            Assert.AreEqual(points * 6, indices.Length);
            for (var i = 0; i < points; i++)
            {
                var j = (i + 1) % points;
                CollectionAssert.AreEquivalent(new[] { 2 * i, 2 * j, 2 * i + 1, 2 * i + 1, 2 * j, 2 * j + 1 }, indices.Skip(i * 6).Take(6).ToArray(), $"quad {i}");
            }

            // Every 0.5 m path sample lies on the drawn line (no gaps, no shortcuts over a pole or round a wheel).
            var path = view.Path;
            var kept = TowCableMesh.Simplify(path);
            Assert.AreEqual(points, kept.Length);
            for (var k = 0; k < kept.Length; k++)
            {
                var a = path.SampleAt(kept[k]);
                var b = path.SampleAt(kept[(k + 1) % kept.Length]);
                var end = k + 1 < kept.Length ? kept[k + 1] : path.SampleCount - 1;
                for (var i = kept[k]; i <= end; i++)
                {
                    var q = path.SampleAt(i) - a;
                    var d = b - a;
                    var t = math.saturate(math.dot(q, d) / math.max(math.lengthsq(d), 1e-8f));
                    Assert.LessOrEqual(math.length(q - d * t), TowCableMesh.Tolerance + 1e-3f, $"sample {i}");
                }

                Assert.LessOrEqual(math.distance(a, b), TowCableMesh.MaxRun * TowCablePath.MaxSampleSpacing + 0.01f);
            }

            // Both sides and both wheels: the ribbon reaches past each wheel by its radius and passes both sheave trains.
            var r = view.Plan.Type.Gauge * 0.5f;
            var local = mesh.vertices.Select(v => view.Plan.Frame.ToLocal(new float2(v.x, v.z))).ToArray();
            Assert.AreEqual(-r, local.Min(p => p.y), 0.02f, "around the base wheel");
            Assert.AreEqual(view.Plan.HorizontalLength + r, local.Max(p => p.y), 0.02f, "around the top wheel");
            Assert.AreEqual(r, local.Max(p => p.x), 0.01f, "up side");
            Assert.AreEqual(-r, local.Min(p => p.x), 0.01f, "down side");
            Debug.Log($"[TowCable] {view.Plan.Type.DisplayName} {view.Plan.Length:0} m: {points} points from {path.SampleCount} samples, {indices.Length / 3} triangles");
        }

        [UnityTest]
        public IEnumerator Cable_IsAnUnbrokenLine_AtTheGameCameraDistance()
        {
            var view = View(TowLiftCatalogue.TBar, 400f);
            view.Cable.gameObject.layer = CableLayer;
            yield return null;

            // Side-on from 350 m (the game camera's mid distance), only the cable, on white.
            const int width = 1280, height = 720;
            var plan = view.Plan;
            var mid = Vector3.Lerp(view.transform.TransformPoint((Vector3)plan.BaseWheel), view.transform.TransformPoint((Vector3)plan.TopWheel), 0.5f);
            var across = new Vector3(plan.Frame.Right.x, 0f, plan.Frame.Right.y);
            var cam = Track(new GameObject("Cable camera")).AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = 40f;
            cam.aspect = (float)width / height;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 2000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            cam.cullingMask = 1 << CableLayer;
            cam.transform.position = mid + across * 350f + Vector3.up * 60f;
            cam.transform.LookAt(mid);
            var rt = Track(new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32));
            cam.targetTexture = rt;
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = Track(new Texture2D(width, height, TextureFormat.RGBA32, false));
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = null;
            var review = Path.Combine(Application.dataPath, "..", "..", "art", "blender", "lifts", "tow", "unity_cable_tbar_400m_from_350m.png");
            File.WriteAllBytes(review, texture.EncodeToPNG());

            var pixels = texture.GetPixels32();
            var a = cam.WorldToViewportPoint(view.transform.TransformPoint((Vector3)plan.BaseWheel)).x * width;
            var b = cam.WorldToViewportPoint(view.transform.TransformPoint((Vector3)plan.TopWheel)).x * width;
            var from = Mathf.Max(0, (int)Mathf.Min(a, b) + 4);
            var to = Mathf.Min(width - 1, (int)Mathf.Max(a, b) - 4);
            Debug.Log($"[TowCable] wheels at columns {a:0} and {b:0}");
            Assert.Greater(to - from, 400, "the line spans the image");
            var gaps = new List<int>();
            for (var x = from; x <= to; x++)
            {
                var dark = false;
                for (var y = 0; y < height && !dark; y++)
                {
                    var p = pixels[y * width + x];
                    dark = p.r < 160 && p.g < 160 && p.b < 160;
                }

                if (!dark)
                {
                    gaps.Add(x);
                }
            }

            Assert.IsEmpty(gaps, $"columns without cable (see {review})");
        }

        /// <summary>game-art-detail-tow-lifts 4.4: close up the ribbon reads as a round rope, not a flat band.</summary>
        [UnityTest]
        public IEnumerator Cable_ReadsAsARoundRope_CloseUp()
        {
            var view = View(TowLiftCatalogue.TBar, 300f);
            view.Cable.gameObject.layer = CableLayer;
            var sun = Track(new GameObject("Sun")).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            yield return null;

            const int width = 640, height = 480;
            var plan = view.Plan;
            var mid = Vector3.Lerp(view.transform.TransformPoint((Vector3)plan.BaseWheel), view.transform.TransformPoint((Vector3)plan.TopWheel), 0.31f);
            var up = new Vector3(plan.Frame.Right.x, 0f, plan.Frame.Right.y);
            var cable = view.Cable.GetComponent<MeshFilter>().sharedMesh.vertices
                .Select(v => view.Cable.transform.TransformPoint(v)).OrderBy(v => (v - (mid + up * plan.Type.Gauge * 0.5f)).sqrMagnitude).First();
            var cam = Track(new GameObject("Rope camera")).AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = 20f;
            cam.aspect = (float)width / height;
            cam.nearClipPlane = 0.1f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            cam.cullingMask = 1 << CableLayer;
            cam.transform.position = cable + up * 1.5f + Vector3.up * 0.2f;
            cam.transform.LookAt(cable);
            var rt = Track(new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32));
            cam.targetTexture = rt;
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = Track(new Texture2D(width, height, TextureFormat.RGBA32, false));
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = null;
            var review = Path.Combine(Application.dataPath, "..", "..", "art", "blender", "lifts", "tow", "unity_cable_close_rope.png");
            File.WriteAllBytes(review, texture.EncodeToPNG());

            // Down the middle column: the rope's pixels run from one edge to the other with clearly different shades
            // (lit side, shaded side, darker core), not one flat colour.
            var column = Enumerable.Range(0, height).Select(y => (Color)texture.GetPixel(width / 2, y))
                .Where(c => c.r < 0.97f || c.g < 0.97f || c.b < 0.97f).Select(c => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b).ToArray();
            Assert.GreaterOrEqual(column.Length, 6, $"the rope is several pixels wide close up (see {review})");
            Assert.Greater(column.Max() - column.Min(), 0.12f, $"shaded across its width (see {review})");
        }
    }
}
#endif
