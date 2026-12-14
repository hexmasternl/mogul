#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Presentation.Buildings;
using Mogul.Presentation.Lighting;
using Mogul.Simulation.Lighting;
using Mogul.Simulation.Snow;
using Mogul.Simulation.Time;
using NUnit.Framework;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The look and cost check of game-play-building-night-lights task 5.2: a village of 200 lit apartments under the
    /// daylight and night-light presenters at 12:00, 17:30 on 21 December, 20:30 on 1 November and 01:00. Counts real-time
    /// lights, draw calls and warm light per time, writes the numbers to Builds/TestResults/night-lights.txt and the
    /// pictures to Builds/Review/night-lights/ for a human look. Needs a graphics device: inconclusive under -nographics.
    /// </summary>
    public sealed class NightLightVillageTests
    {
        private readonly List<Object> _owned = new List<Object>();
        private AmbientMode _mode;
        private Color _sky, _equator, _ground, _fog;

        [SetUp]
        public void SetUp()
        {
            _mode = RenderSettings.ambientMode;
            _sky = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;
            _fog = RenderSettings.fogColor;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _owned)
            {
                Object.Destroy(o);
            }

            _owned.Clear();
            RenderSettings.ambientMode = _mode;
            RenderSettings.ambientSkyColor = _sky;
            RenderSettings.ambientEquatorColor = _equator;
            RenderSettings.ambientGroundColor = _ground;
            RenderSettings.fogColor = _fog;
        }

        private static string RepositoryRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        private static double Seconds(int year, int month, int day, int hour, int minute) => NightLightPresenterTests.At(year, month, day, hour, minute);

        [UnityTest]
        public IEnumerator LargeVillage_NoAddedLightsOrDrawCalls_LitAtNightOnly()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Inconclusive("No graphics device (-nographics): nothing is rendered.");
            }

            var sunObject = new GameObject("Village sun");
            _owned.Add(sunObject);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            var daylight = sunObject.AddComponent<DaylightPresenter>();
            daylight.Sun = sun;
            var nights = sunObject.AddComponent<NightLightPresenter>();
            nights.Daylight = daylight;

            var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentPresenterTests.PrefabSetPath);
            var designs = set.Entries.Select(e => e.Prefab).ToArray();
            for (var i = 0; i < 200; i++)
            {
                var view = Object.Instantiate(designs[i % designs.Length], new Vector3(i % 20 * 32f, 0f, i / 20 * 36f), Quaternion.identity);
                _owned.Add(view.gameObject);
                view.SetSnowLevelOverride(BuildingSnowLevel.Light);
                view.SetNightLights(NightLightRenderers.ValueOf(NightLightClass.Accommodation, NightLightRenderers.ApartmentFamily, i));
            }

            var camObject = new GameObject("Village camera");
            _owned.Add(camObject);
            var camera = camObject.AddComponent<Camera>();
            camera.fieldOfView = 40f;
            camera.farClipPlane = 3000f;
            camera.transform.SetPositionAndRotation(new Vector3(300f, 140f, -120f), Quaternion.Euler(35f, 0f, 0f));
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            _owned.Add(rt);
            camera.targetTexture = rt;
            camera.enabled = false;

            var times = new (string Name, double Seconds)[]
            {
                ("12-00", Seconds(2026, 12, 21, 12, 0)),
                ("2026-12-21-17-30", Seconds(2026, 12, 21, 17, 30)),
                ("2026-11-01-20-30", Seconds(2026, 11, 1, 20, 30)),
                ("01-00", Seconds(2026, 11, 2, 1, 0)),
            };

            var review = Path.Combine(RepositoryRoot, "Builds", "Review", "night-lights");
            Directory.CreateDirectory(review);
            var report = new StringBuilder("time\tsun deg\tlights\tdraw calls\tbatches\tlit pixels\n");
            var results = new Dictionary<string, (int Lights, long DrawCalls, float Warmth)>();
            using var drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            foreach (var (name, seconds) in times)
            {
                daylight.PinnedGameSeconds = seconds;
                for (var f = 0; f < 4; f++)
                {
                    yield return null;
                }

                camera.Render();
                yield return null; // the frame that drew the village ends: the render counters hold its numbers
                var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).Length;
                var calls = drawCalls.LastValue;
                var batchCount = batches.LastValue;
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                var read = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                read.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                RenderTexture.active = previous;
                var warmth = read.GetPixels32().Count(c => c.r > 200 && c.g > 140 && c.b < 120); // lit-window gold pixels
                File.WriteAllBytes(Path.Combine(review, $"night-lights-{name}.png"), read.EncodeToPNG());
                Object.Destroy(read);
                var elevation = SunPosition.At(seconds).ElevationDeg;
                results[name] = (lights, calls, warmth);
                report.AppendLine($"{name}\t{elevation:0.0}\t{lights}\t{calls}\t{batchCount}\t{warmth:0}");
            }

            var file = Path.Combine(RepositoryRoot, "Builds", "TestResults", "night-lights.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, report.ToString());
            Debug.Log("[NightLights] village check\n" + report);

            var noon = results["12-00"];
            foreach (var r in results)
            {
                Assert.That(r.Value.Lights, Is.EqualTo(noon.Lights), $"{r.Key}: no real-time lights added");
                // Night has fewer draw calls than noon: the daylight presenter drops sun shadows after dark.
                Assert.That(r.Value.DrawCalls, Is.LessThanOrEqualTo(noon.DrawCalls), $"{r.Key}: no draw calls added");
            }

            Assert.That(results["2026-11-01-20-30"].Warmth, Is.GreaterThan(results["12-00"].Warmth), "lit windows at 20:30");

            // The same frame at 20:30 with the lights forced off: identical draw calls, so the lights cost none.
            daylight.PinnedGameSeconds = Seconds(2026, 11, 1, 20, 30);
            nights.Override = NightLightOverride.Off;
            for (var f = 0; f < 3; f++)
            {
                yield return null;
            }

            camera.Render();
            yield return null;
            var unlit = drawCalls.LastValue;
            nights.Override = NightLightOverride.Auto;
            Debug.Log($"[NightLights] draw calls at 20:30: lit {results["2026-11-01-20-30"].DrawCalls}, lights off {unlit}");
            File.AppendAllText(file, $"20:30 with the lights forced off: {unlit} draw calls\n");
            Assert.That(results["2026-11-01-20-30"].DrawCalls, Is.EqualTo(unlit), "lit and unlit village draw the same calls");
        }
    }
}
#endif
