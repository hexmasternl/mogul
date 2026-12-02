using System.Collections;
using System.Collections.Generic;
using System.IO;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// Mogul/SnowLit in the FIXED snow mode (apartment task 3.3): with <c>_SNOWMODE_FIXED</c> on, a flat patch is
    /// bare at coverage 0, patchy at 0.35 and fully white at 1.0 whatever the global new snow, and a vertical
    /// patch never shows snow.
    /// </summary>
    public sealed class SnowLitFixedModeTests
    {
        private const int Pixels = 256;
        private const float PatchSize = 20f;
        private static readonly Vector3 Centre = new Vector3(1400f, 0f, 1400f);

        private readonly List<Object> _created = new List<Object>();

        private bool _async;

        [SetUp]
        public void SetUp()
        {
#if UNITY_EDITOR
            // The FIXED variant must be compiled before the first render, not replaced by the async placeholder.
            _async = UnityEditor.ShaderUtil.allowAsyncCompilation;
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
#endif
        }

        [TearDown]
        public void TearDown()
        {
#if UNITY_EDITOR
            UnityEditor.ShaderUtil.allowAsyncCompilation = _async;
#endif
            Shader.SetGlobalFloat("_MogulNewSnowCm", 0f);
            foreach (var o in _created)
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

        private static float ExpectedShare(float coverage)
        {
            const int n = 100000;
            var shown = 0;
            for (var i = 0; i < n; i++)
            {
                if (SnowCoverage.Shown(SnowCoverage.ObjectFixed(1f, coverage, (i + 0.5f) / n)))
                {
                    shown++;
                }
            }

            return (float)shown / n;
        }

        [UnityTest]
        public IEnumerator FixedCoverage_BarePatchyFull_WallsClear()
        {
            var shader = Shader.Find("Mogul/SnowLit");
            Assert.IsNotNull(shader);
            Assert.IsTrue(shader.isSupported, "Mogul/SnowLit compiles");

            var material = Track(new Material(shader));
            material.SetColor("_BaseColor", Color.black);
            material.SetFloat("_BaseSnow", 0f);
            material.EnableKeyword("_SNOWMODE_FIXED");
            material.SetFloat("_SNOWMODE_FIXED", 1f);
            Shader.SetGlobalVector("_MogulSnowColour", Color.white);
            Shader.SetGlobalVector("_MogulSnowShadeColour", Color.white);

            Patch(material, Centre, Quaternion.identity);
            var wall = Patch(material, Centre + new Vector3(0f, 0f, 200f), Quaternion.Euler(-90f, 0f, 0f));
            var light = Track(new GameObject("Test Sun")).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, 20f, 0f);
            yield return null;

            var top = Camera(Centre + Vector3.up * 50f, Quaternion.Euler(90f, 0f, 0f));
            var side = Camera(wall.transform.position + Vector3.back * 50f, Quaternion.identity);

            material.SetFloat("_FixedCoverage", 1f);
            var full = Mean(Render(top, "snowlit-fixed-full.png"));
            Assert.Greater(full, 0.2f, "snow is bright");

            // The global new snow must not matter in the FIXED mode.
            foreach (var globalCm in new[] { 0f, 50f })
            {
                Shader.SetGlobalFloat("_MogulNewSnowCm", globalCm);
                foreach (var coverage in new[] { 0f, 0.35f, 1f })
                {
                    material.SetFloat("_FixedCoverage", coverage);
                    var share = Share(Render(top, $"snowlit-fixed-{coverage}-{globalCm}cm.png"), full * 0.5f);
                    Assert.AreEqual(ExpectedShare(coverage), share, 0.05f, $"flat patch at coverage {coverage}, {globalCm} cm global");
                    Assert.LessOrEqual(Share(Render(side, $"snowlit-fixed-wall-{coverage}.png"), full * 0.5f), 0.01f, "wall");
                }
            }

            Assert.Less(ExpectedShare(0f), 0.01f, "bare");
            Assert.That(ExpectedShare(0.35f), Is.InRange(0.2f, 0.5f), "patchy");
            Assert.Greater(ExpectedShare(1f), 0.99f, "full");
        }

        private GameObject Patch(Material material, Vector3 position, Quaternion rotation)
        {
            var go = Track(GameObject.CreatePrimitive(PrimitiveType.Plane));
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one * (PatchSize / 10f);
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        private Camera Camera(Vector3 position, Quaternion rotation)
        {
            var cam = Track(new GameObject("Test Camera")).AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = PatchSize * 0.4f;
            cam.transform.SetPositionAndRotation(position, rotation);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.magenta;
            cam.enabled = false;
            return cam;
        }

        private Color[] Render(Camera cam, string file)
        {
            var rt = Track(new RenderTexture(Pixels, Pixels, 24, RenderTextureFormat.ARGB32));
            cam.targetTexture = rt;
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var texture = Track(new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false));
            texture.ReadPixels(new Rect(0, 0, Pixels, Pixels), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(Application.dataPath, "..", "..", "Builds", "TestResults", file), texture.EncodeToPNG());
            return texture.GetPixels();
        }

        private static float Brightness(Color c) => (c.r + c.g + c.b) / 3f;

        private static float Mean(Color[] pixels)
        {
            var sum = 0f;
            foreach (var c in pixels)
            {
                sum += Brightness(c);
            }

            return sum / pixels.Length;
        }

        private static float Share(Color[] pixels, float threshold)
        {
            var shown = 0;
            foreach (var c in pixels)
            {
                if (Brightness(c) > threshold)
                {
                    shown++;
                }
            }

            return (float)shown / pixels.Length;
        }
    }
}
