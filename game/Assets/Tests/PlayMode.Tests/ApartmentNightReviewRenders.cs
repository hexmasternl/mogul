#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Lighting;
using Mogul.Simulation.Lighting;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The night review renders of the converted apartments (game-art-detail-night-look 5.4, look-and-feel §8.10):
    /// 21:00 on 1 December under the game's daylight and night-light presenters, close to an entrance and from the game
    /// camera at 150 m over all eight designs, plus the same close shot as an unlit thumbnail (no presenter). Written
    /// to docs/look-and-feel/apartment_night_*.png. Slow (a review tool, not a check): run it by name.
    /// </summary>
    [Category("Slow")]
    public sealed class ApartmentNightReviewRenders
    {
        private const string SetPath = "Assets/Mogul/Content/Prefabs/Buildings/Apartments/ApartmentPrefabSet.asset";
        private static string Folder => Path.Combine(ModelVillageBenchmark.RepositoryRoot, "docs", "look-and-feel");

        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                Object.Destroy(_root);
            }

            NightLightGlobals.Clear();
        }

        private static Color32[] Shot(Camera cam, int w, int h, string file)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var read = new Texture2D(w, h, TextureFormat.RGB24, false);
            read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = previous;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            if (file != null)
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllBytes(Path.Combine(Folder, file), read.EncodeToPNG());
            }

            var pixels = read.GetPixels32();
            Object.Destroy(read);
            return pixels;
        }

        private static float Warmth(Color32[] p) => p.Sum(c => Mathf.Max(0, c.r - c.b) / 255f);

        [UnityTest]
        public IEnumerator RenderNightReviewSet()
        {
            ModelVillageBenchmark.RequireGraphics();
            _root = new GameObject("Night review");
            var sunObject = new GameObject("Sun");
            sunObject.transform.SetParent(_root.transform);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            var daylight = sunObject.AddComponent<DaylightPresenter>();
            daylight.Sun = sun;
            var nights = sunObject.AddComponent<NightLightPresenter>();
            nights.Daylight = daylight;
            nights.Settings = AssetDatabase.LoadAssetAtPath<NightLightSettings>(NightLightSettings.AssetPath);
            daylight.PinnedGameSeconds = NightLightPresenterTests.At(2026, 12, 1, 21, 0);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.SetParent(_root.transform);
            ground.transform.localScale = new Vector3(60f, 1f, 60f);
            var snow = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.93f, 0.95f, 1f) };
            snow.SetFloat("_Smoothness", 0.2f);
            ground.GetComponent<Renderer>().sharedMaterial = snow;

            var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(SetPath);
            var entries = set.Entries.ToArray();
            var views = new ApartmentView[entries.Length];
            for (var i = 0; i < entries.Length; i++)
            {
                var at = new Vector3((i % 4 - 1.5f) * 30f, 0f, (i / 4 - 0.5f) * 34f);
                views[i] = Object.Instantiate(set.Get(entries[i].DesignId), at, Quaternion.identity, _root.transform);
                views[i].SetSnowLevelOverride(BuildingSnowLevel.Moderate);
                views[i].SetNightLights(NightLightRenderers.ValueOf(NightLightClass.Accommodation, NightLightRenderers.ApartmentFamily, i + 3));
            }

            var camObject = new GameObject("Review camera");
            camObject.transform.SetParent(_root.transform);
            var cam = camObject.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.farClipPlane = 2000f;
            cam.enabled = false;
            yield return null;
            yield return null;

            // Close: the Small Regular's entrance side, the side whose lower third (lantern and light pool) is warmest
            // (the meshes are not readable in play mode, so the pool is found by looking).
            var small = views.First(v => v.name.Contains("Small_Regular"));
            var centre0 = small.transform.position;
            var outward = Vector3.forward;
            var best = float.MinValue;
            foreach (var dir in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                var eye = centre0 + dir * 16f + Vector3.up * 4f;
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(centre0 + Vector3.up * 1.5f - eye));
                var px = Shot(cam, 320, 180, null);
                var low = Warmth(px.Take(px.Length / 3).ToArray()); // rows from the bottom
                if (low > best)
                {
                    (best, outward) = (low, dir);
                }
            }

            var side = Vector3.Cross(Vector3.up, outward);
            var p = centre0 + outward * 4f;            void Close() => cam.transform.SetPositionAndRotation(p + outward * 9f + side * 3f + Vector3.up * 3.2f,
                Quaternion.LookRotation(p + Vector3.up * 1.4f - (p + outward * 9f + side * 3f + Vector3.up * 3.2f)));
            Close();
            var close = Warmth(Shot(cam, 1280, 720, "apartment_night_21h_close.png"));

            // The game camera at 150 m over the eight designs, facing their entrances.
            var look = Quaternion.LookRotation(-outward) * Quaternion.Euler(35f, 0f, 0f);
            cam.transform.SetPositionAndRotation(Vector3.zero - look * Vector3.forward * 150f, look);
            var far = Warmth(Shot(cam, 1280, 720, "apartment_night_21h_150m.png"));

            // The unlit thumbnail: the close shot without the night presenter.
            nights.enabled = false;
            Close();
            var thumb = Warmth(Shot(cam, 1280, 720, "apartment_night_thumbnail_unlit.png"));
            Debug.Log($"[NightLook] review renders in {Folder}: close {close:0}, 150 m {far:0}, unlit thumbnail {thumb:0} warm pixels");
            Assert.That(close, Is.GreaterThan(thumb), "the lit close shot is warmer than the unlit thumbnail");
        }
    }
}
#endif
