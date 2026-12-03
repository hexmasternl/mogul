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
    /// The shack prefabs (task 5.4): roofs use Mogul/SnowLit with standing snow 0.5, so they are patchy at
    /// the start and fully white at 5 cm of new snow, while the walls (shared palette) never show snow.
    /// </summary>
    public sealed class ShackRoofSnowTests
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
        public IEnumerator Roofs_WhitenAtFiveCentimetres_WallsStayClear(
            [Values("MountainHut", "HayBarn")] string shack)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Mogul/Content/Prefabs/Buildings/{shack}.prefab");
            Assert.IsNotNull(prefab, shack);
            var go = Track(Object.Instantiate(prefab, Site, Quaternion.identity));

            // Draw LOD0 only.
            var group = go.GetComponent<LODGroup>();
            Assert.IsNotNull(group, "the shack has a LODGroup");
            var lods = group.GetLODs();
            Assert.AreEqual(2, lods.Length);
            group.enabled = false;
            foreach (var r in lods[1].renderers)
            {
                r.enabled = false;
            }

            var roofSlots = 0;
            foreach (var material in lods[0].renderers[0].sharedMaterials)
            {
                if (material.shader.name == "Mogul/SnowLit")
                {
                    roofSlots++;
                    Assert.AreEqual(0.5f, material.GetFloat("_BaseSnow"), 1e-4f, "roof standing snow");
                }
            }

            Assert.AreEqual(1, roofSlots, "one SnowLit roof material; the walls use the palette");

            Shader.SetGlobalVector("_MogulSnowColour", Color.white);
            Shader.SetGlobalVector("_MogulSnowShadeColour", new Color(0.9f, 0.93f, 1f, 1f));
            var light = Track(new GameObject("Test Sun")).AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(75f, 30f, 0f);
            yield return null;

            var bounds = lods[0].renderers[0].bounds;
            var top = Camera(Site + Vector3.up * 60f, Quaternion.Euler(90f, 0f, 0f), Mathf.Max(bounds.extents.x, bounds.extents.z) * 1.1f);
            var side = Camera(Site + Vector3.left * 60f + Vector3.up * bounds.extents.y * 0.5f, Quaternion.Euler(0f, 90f, 0f),
                bounds.extents.y * 1.2f);

            Shader.SetGlobalFloat("_MogulNewSnowCm", 0f);
            var startRoof = WhiteShare(Render(top, $"{shack}-roof-0cm.png"), 0.3f);
            Shader.SetGlobalFloat("_MogulNewSnowCm", 5f);
            var fullRoof = WhiteShare(Render(top, $"{shack}-roof-5cm.png"), 0.3f);
            var walls = Render(side, $"{shack}-walls-5cm.png");

            Assert.That(startRoof, Is.InRange(0.15f, 0.9f), "patchy standing snow on the roof at the start");
            Assert.GreaterOrEqual(fullRoof, 0.9f, "the roof is white at 5 cm (the chimney may show)");

            // Wall pixels: the middle band of the side view, below the eaves, ignoring the background.
            var wallWhite = 0;
            var wallPixels = 0;
            for (var y = Pixels * 3 / 10; y < Pixels * 7 / 10; y++)
            {
                for (var x = Pixels / 4; x < Pixels * 3 / 4; x++)
                {
                    var c = walls[y * Pixels + x];
                    if (IsBackground(c))
                    {
                        continue;
                    }

                    wallPixels++;
                    if (IsSnow(c))
                    {
                        wallWhite++;
                    }
                }
            }

            Assert.Greater(wallPixels, 1000, "the walls fill the lower view");
            Assert.LessOrEqual((float)wallWhite / wallPixels, 0.01f, "walls show no snow");
        }

        private static bool IsBackground(Color c) => c.r > 0.9f && c.b > 0.9f && c.g < 0.1f;

        private static bool IsSnow(Color c)
        {
            var min = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            var max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            return min > 0.55f && max - min < 0.2f;
        }

        /// <summary>Share of snow-white pixels in the centre of the top view (roof only, eaves excluded).</summary>
        private static float WhiteShare(Color[] pixels, float centre)
        {
            var lo = (int)(Pixels * (0.5f - centre / 2f));
            var hi = (int)(Pixels * (0.5f + centre / 2f));
            int white = 0, total = 0;
            for (var y = lo; y < hi; y++)
            {
                for (var x = lo; x < hi; x++)
                {
                    total++;
                    if (IsSnow(pixels[y * Pixels + x]))
                    {
                        white++;
                    }
                }
            }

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
