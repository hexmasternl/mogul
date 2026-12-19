#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// Boulders and outcrops collect snow through Mogul/SnowLitDetail (game-snow-cover-steep-ground task 2.1; one rock-detail material since game-art-detail-nature 2.3): no standing
    /// snow of their own, upward faces white at 5 cm of new snow, steep sides unchanged.
    /// </summary>
    public sealed class RockSnowTests
    {
        private const int Pixels = 256;
        private static readonly Vector3 Site = new Vector3(3000f, 0f, 3000f);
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

        [UnityTest]
        public IEnumerator UpwardFaces_WhitenAtFiveCentimetres_SidesStayAsTheyWere(
            [Values("Boulder_A", "Boulder_B", "Boulder_C", "Boulder_D", "Outcrop_A", "Outcrop_B")] string rock)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Mogul/Content/Prefabs/Nature/{rock}.prefab");
            Assert.IsNotNull(prefab, rock);
            var go = Track(Object.Instantiate(prefab, Site, Quaternion.identity));

            var group = go.GetComponent<LODGroup>();
            Assert.IsNotNull(group, "the rock has a LODGroup");
            var lods = group.GetLODs();
            foreach (var lod in lods)
            {
                foreach (var r in lod.renderers)
                {
                    Assert.That(r.sharedMaterials.Length, Is.GreaterThan(0));
                    foreach (var material in r.sharedMaterials)
                    {
                        Assert.That(material.shader.name, Is.EqualTo("Mogul/SnowLitDetail"), $"{r.name}: {material.name}");
                        Assert.That(material.GetFloat("_BaseSnow"), Is.EqualTo(0f), $"{material.name} has no standing snow");
                    }
                }
            }

            // Draw LOD0 only.
            group.enabled = false;
            for (var i = 1; i < lods.Length; i++)
            {
                foreach (var r in lods[i].renderers)
                {
                    r.enabled = false;
                }
            }

            Shader.SetGlobalVector("_MogulSnowColour", Color.white);
            Shader.SetGlobalVector("_MogulSnowShadeColour", new Color(0.9f, 0.93f, 1f, 1f));
            var light = Track(new GameObject("Test Sun")).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(75f, 30f, 0f);
            yield return null;

            var bounds = lods[0].renderers[0].bounds;
            var extent = Mathf.Max(bounds.extents.x, bounds.extents.z) * 1.1f;
            var top = Camera(bounds.center + Vector3.up * 60f, Quaternion.Euler(90f, 0f, 0f), extent);
            var side = Camera(bounds.center + Vector3.left * 60f, Quaternion.Euler(0f, 90f, 0f), extent);

            Shader.SetGlobalFloat("_MogulNewSnowCm", 0f);
            var top0 = SnowShare(Render(top, $"{rock}-top-0cm.png"));
            var side0 = SnowShare(Render(side, $"{rock}-side-0cm.png"));
            Shader.SetGlobalFloat("_MogulNewSnowCm", 5f);
            var top5 = SnowShare(Render(top, $"{rock}-top-5cm.png"));
            var side5 = SnowShare(Render(side, $"{rock}-side-5cm.png"));

            Assert.That(top5, Is.GreaterThanOrEqualTo(top0 - 0.03f), $"new snow never bares the top ({top0:P0} -> {top5:P0})");
            Assert.That(top5, Is.GreaterThanOrEqualTo(0.35f), "the top view is largely snow at 5 cm");
            Assert.That(side5 - side0, Is.LessThanOrEqualTo(0.1f), "the steep sides stay as they were");
        }

        private static bool IsBackground(Color c) => c.r > 0.9f && c.b > 0.9f && c.g < 0.1f;

        private static bool IsSnow(Color c)
        {
            var min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            var max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            return min > 0.5f && max - min < 0.35f;
        }

        /// <summary>Share of snow-white pixels among the rock's pixels.</summary>
        private static float SnowShare(Color[] pixels)
        {
            int white = 0, total = 0;
            foreach (var c in pixels)
            {
                if (IsBackground(c))
                {
                    continue;
                }

                total++;
                white += IsSnow(c) ? 1 : 0;
            }

            Assert.That(total, Is.GreaterThan(500), "the rock fills the view");
            return (float)white / total;
        }

        private Camera Camera(Vector3 position, Quaternion rotation, float size)
        {
            var cam = Track(new GameObject("Test Camera")).AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size;
            cam.transform.SetPositionAndRotation(position, rotation);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.magenta;
            cam.farClipPlane = 200f;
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
            var dir = Path.Combine(Application.dataPath, "..", "..", "Builds", "TestResults");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, file), texture.EncodeToPNG());
            return texture.GetPixels();
        }
    }
}
#endif
