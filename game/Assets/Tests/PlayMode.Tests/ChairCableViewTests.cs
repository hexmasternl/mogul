#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Lifts.Chair;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>The chairlift cable (chair task 5.2): the shared ribbon, one closed loop through every sheave and wheel.</summary>
    public sealed class ChairCableViewTests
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

        private ChairLiftView View(string typeId, float length)
        {
            var lift = ChairViewLines.Even(typeId, length, ChairViewLines.Slope(20f), 180f, 12);
            return Track(ChairLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, ChairViewLines.LoadInfo(), lift).gameObject).GetComponent<ChairLiftView>();
        }

        [UnityTest]
        public IEnumerator Cable_IsOneClosedLoop_ThroughEverySheaveAndWheel()
        {
            var view = View(ChairLiftCatalogue.QuadId, 900f);
            yield return null;

            Assert.AreEqual("Mogul/Cable", view.Cable.sharedMaterial.shader.name);
            Assert.AreEqual(1, view.Cable.sharedMaterials.Length);
            var mesh = view.Cable.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(1, mesh.subMeshCount);

            // A ring of quads: point i joins point i + 1 and the last joins the first.
            var points = mesh.vertexCount / 2;
            var indices = mesh.GetIndices(0);
            Assert.AreEqual(points * 6, indices.Length);
            for (var i = 0; i < points; i++)
            {
                var j = (i + 1) % points;
                CollectionAssert.AreEquivalent(new[] { 2 * i, 2 * j, 2 * i + 1, 2 * i + 1, 2 * j, 2 * j + 1 }, indices.Skip(i * 6).Take(6).ToArray(), $"quad {i}");
            }

            // The drawn line stays within the tolerance of every path sample.
            var loop = view.Lift.Loop;
            var kept = TowCableMesh.Simplify(loop);
            Assert.AreEqual(points, kept.Length);
            for (var k = 0; k < kept.Length; k++)
            {
                var a = loop.SampleAt(kept[k]);
                var b = loop.SampleAt(kept[(k + 1) % kept.Length]);
                var end = k + 1 < kept.Length ? kept[k + 1] : loop.SampleCount - 1;
                for (var i = kept[k]; i <= end; i++)
                {
                    var q = loop.SampleAt(i) - a;
                    var d = b - a;
                    var t = math.saturate(math.dot(q, d) / math.max(math.lengthsq(d), 1e-8f));
                    Assert.LessOrEqual(math.length(q - d * t), TowCableMesh.Tolerance + 1e-3f, $"sample {i}");
                }
            }

            // Through every sheave train (both sides at ±gauge/2, at the cable point) and round both wheels.
            var r = view.Path.Radius;
            var frame = view.Lift.Line.Frame;
            var vertices = mesh.vertices;
            var centres = Enumerable.Range(0, points).Select(i => (vertices[2 * i] + vertices[2 * i + 1]) * 0.5f).ToArray();
            for (var i = 0; i < view.Lift.Line.Towers.Count; i++)
            {
                var (along, altitude) = view.Path.Supports[i + 1];
                foreach (var side in new[] { r, -r })
                {
                    var sheave = frame.ToMap(new float2(side, along));
                    var p = new float3(sheave.x, altitude, sheave.y);
                    var nearest = Enumerable.Range(0, points).Min(k => ToSegment(p, centres[k], centres[(k + 1) % points]));
                    Assert.LessOrEqual(nearest, 0.1f, $"tower {i}, {(side > 0 ? "up" : "down")} side");
                }
            }

            var local = centres.Select(v => frame.ToLocal(new float2(v.x, v.z))).ToArray();
            Assert.AreEqual(-r, local.Min(p => p.y), 0.05f, "around the base wheel");
            Assert.AreEqual(view.Lift.Line.HorizontalLength + r, local.Max(p => p.y), 0.05f, "around the top wheel");
            Assert.AreEqual(r, local.Max(p => p.x), 0.02f, "up side");
            Assert.AreEqual(-r, local.Min(p => p.x), 0.02f, "down side");
            Debug.Log($"[ChairCable] {view.Lift.Type.DisplayName}: {points} points from {loop.SampleCount} samples, {indices.Length / 3} triangles");
        }

        private static float ToSegment(float3 p, Vector3 a3, Vector3 b3)
        {
            float3 a = a3, b = b3;
            var d = b - a;
            var t = math.saturate(math.dot(p - a, d) / math.max(math.lengthsq(d), 1e-8f));
            return math.distance(p, a + d * t);
        }

        [UnityTest]
        public IEnumerator Cable_IsAnUnbrokenLine_AtTheGameCameraDistance()
        {
            var view = View(ChairLiftCatalogue.DoubleId, 700f);
            view.Cable.gameObject.layer = CableLayer;
            yield return null;

            const int width = 1280, height = 720;
            var line = view.Lift.Line;
            var baseWheel = view.transform.TransformPoint(new Vector3(line.BaseGround.x, view.Path.Supports[0].Altitude, line.BaseGround.y));
            var topWheel = view.transform.TransformPoint(new Vector3(line.TopGround.x, view.Path.Supports[view.Path.Supports.Count - 1].Altitude, line.TopGround.y));
            var mid = Vector3.Lerp(baseWheel, topWheel, 0.5f);
            var across = new Vector3(line.Frame.Right.x, 0f, line.Frame.Right.y);
            var cam = Track(new GameObject("Cable camera")).AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = 50f;
            cam.aspect = (float)width / height;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 2000f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            cam.cullingMask = 1 << CableLayer;
            cam.transform.position = mid + across * 500f + Vector3.up * 60f;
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
            var review = Path.Combine(Application.dataPath, "..", "..", "art", "blender", "lifts", "chair", "unity_cable_double_700m_from_500m.png");
            File.WriteAllBytes(review, texture.EncodeToPNG());

            var pixels = texture.GetPixels32();
            var a = cam.WorldToViewportPoint(baseWheel).x * width;
            var b = cam.WorldToViewportPoint(topWheel).x * width;
            var from = Mathf.Max(0, (int)Mathf.Min(a, b) + 4);
            var to = Mathf.Min(width - 1, (int)Mathf.Max(a, b) - 4);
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
    }
}
#endif
