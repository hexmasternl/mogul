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
    /// Mogul/SnowLit renders the same roof coverage as SnowCoverage: a flat patch matches the C# share
    /// within 5% at 0, 2, 5 and 10 cm of new snow, and a vertical patch (a wall) never shows snow.
    /// </summary>
    public sealed class SnowLitShaderTests
    {
        private const int Pixels = 256;
        private const float PatchSize = 20f;
        private static readonly Vector3 Centre = new Vector3(1000f, 0f, 1000f);

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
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

        private static float ExpectedShare(float newSnowCm)
        {
            const int n = 100000;
            var shown = 0;
            for (var i = 0; i < n; i++)
            {
                if (SnowCoverage.Shown(SnowCoverage.Object(1f, SnowCoverage.ShackBaseSnow, (i + 0.5f) / n, newSnowCm)))
                {
                    shown++;
                }
            }

            return (float)shown / n;
        }

        [UnityTest]
        public IEnumerator FlatAndVerticalPatches_MatchSnowCoverage()
        {
            var shader = Shader.Find("Mogul/SnowLit");
            Assert.IsNotNull(shader, "Mogul/SnowLit is in the project");
            Assert.IsTrue(shader.isSupported, "Mogul/SnowLit compiles");

            var material = Track(new Material(shader));
            material.SetColor("_BaseColor", Color.black);
            material.SetFloat("_BaseSnow", SnowCoverage.ShackBaseSnow);
            Shader.SetGlobalVector("_MogulSnowColour", Color.white);
            Shader.SetGlobalVector("_MogulSnowShadeColour", Color.white);

            var flat = Patch(material, Centre, Quaternion.identity);
            var wall = Patch(material, Centre + new Vector3(0f, 0f, 200f), Quaternion.Euler(-90f, 0f, 0f));
            var light = Track(new GameObject("Test Sun")).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, 20f, 0f);
            yield return null;

            var top = Camera(Centre + Vector3.up * 50f, Quaternion.Euler(90f, 0f, 0f));
            var side = Camera(wall.transform.position + Vector3.back * 50f, Quaternion.identity);

            // Fully covered brightness, to set the "shows snow" threshold at half of it.
            Shader.SetGlobalFloat("_MogulNewSnowCm", 50f);
            var full = Mean(Render(top, "snowlit-full.png"));
            Assert.Greater(full, 0.2f, "snow is bright");

            foreach (var cm in new[] { 0f, 2f, 5f, 10f })
            {
                Shader.SetGlobalFloat("_MogulNewSnowCm", cm);
                var flatPixels = Render(top, $"snowlit-flat-{cm}cm.png");
                Assert.IsFalse(System.Array.Exists(flatPixels, c => c.r > 0.9f && c.b > 0.9f && c.g < 0.1f), "the patch fills the view");
                var share = Share(flatPixels, full * 0.5f);
                var expected = ExpectedShare(cm);
                Assert.AreEqual(expected, share, 0.05f, $"flat patch at {cm} cm");

                var wallPixels = Render(side, $"snowlit-wall-{cm}cm.png");
                Assert.IsFalse(System.Array.Exists(wallPixels, c => c.r > 0.9f && c.b > 0.9f && c.g < 0.1f), "the wall fills the view");
                var wallShare = Share(wallPixels, full * 0.5f);
                Assert.LessOrEqual(wallShare, 0.01f, $"wall at {cm} cm");
            }

            Assert.Greater(ExpectedShare(2f), ExpectedShare(0f));
            Assert.Less(ExpectedShare(2f), 0.95f);
            Assert.GreaterOrEqual(ExpectedShare(5f), 0.999f);
            _ = flat;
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
