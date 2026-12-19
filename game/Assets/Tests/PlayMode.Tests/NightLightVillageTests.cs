#if UNITY_EDITOR
using System.Collections;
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
    /// The look and cost check of game-play-building-night-lights task 5.2, on the shared ModelVillageBenchmark: a
    /// village of 200 lit apartments (the eight designs in turn, Light snow) under the daylight and night-light
    /// presenters at 12:00, 17:30 on 21 December, 20:30 on 1 November and 01:00. Counts real-time lights, draw calls
    /// and warm light per time, writes the numbers to Builds/TestResults/night-lights-village.txt and the pictures to
    /// Builds/Review/night-lights/ for a human look. Needs a graphics device: inconclusive under -nographics.
    /// game-art-detail-night-look 5.3: the apartments are converted (interior cells, warmth, entrance lanterns, light
    /// pools) and the GPU-synced time at 20:30 is compared lit against forced off.
    /// </summary>
    public sealed class NightLightVillageTests
    {
        private ModelVillageBenchmark _bench;

        [TearDown]
        public void TearDown()
        {
            _bench?.Dispose();
            _bench = null;
        }

        /// <summary>
        /// Triangles per design and LOD from the prefabs' LOD groups (game-art-detail-apartments 1.2, 5.2): every renderer
        /// of the level, the Heavy cap included, so the village numbers can be compared before and after a conversion.
        /// </summary>
        public static string[] TriangleLines(ApartmentView[] designs) => designs.Select(d =>
        {
            var counts = d.GetComponent<LODGroup>().GetLODs().Select(l => l.renderers
                .Select(r => r != null && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null ? f.sharedMesh : null)
                .Where(m => m != null).Sum(m => Enumerable.Range(0, m.subMeshCount).Sum(s => (long)m.GetIndexCount(s)) / 3));
            return $"triangles {d.name}: " + string.Join(" / ", counts.Select((c, i) => $"LOD{i} {c}"));
        }).ToArray();

        private static double Seconds(int year, int month, int day, int hour, int minute) => NightLightPresenterTests.At(year, month, day, hour, minute);

        [UnityTest]
        public IEnumerator LargeVillage_NoAddedLightsOrDrawCalls_LitAtNightOnly()
        {
            ModelVillageBenchmark.RequireGraphics();
            var set = AssetDatabase.LoadAssetAtPath<ApartmentPrefabSet>(ApartmentPresenterTests.PrefabSetPath);
            var designs = set.Entries.Select(e => e.Prefab).ToArray();
            _bench = new ModelVillageBenchmark("night-lights");
            _bench.Setup((i, at) =>
            {
                var view = Object.Instantiate(designs[i % designs.Length], at, Quaternion.identity);
                view.SetSnowLevelOverride(BuildingSnowLevel.Light);
                view.SetNightLights(NightLightRenderers.ValueOf(NightLightClass.Accommodation, NightLightRenderers.ApartmentFamily, i));
                return view.gameObject;
            });

            var times = new (string Name, double Seconds)[]
            {
                ("12-00", Seconds(2026, 12, 21, 12, 0)),
                ("2026-12-21-17-30", Seconds(2026, 12, 21, 17, 30)),
                ("2026-11-01-20-30", Seconds(2026, 11, 1, 20, 30)),
                ("01-00", Seconds(2026, 11, 2, 1, 0)),
            };
            foreach (var (name, seconds) in times)
            {
                yield return _bench.Measure(name, seconds);
            }

            // The same frame at 20:30 with the lights forced off: identical draw calls, so the lights cost none.
            _bench.Nights.Override = NightLightOverride.Off;
            yield return _bench.Measure("2026-11-01-20-30-lights-off", Seconds(2026, 11, 1, 20, 30), savePicture: false);
            _bench.Nights.Override = NightLightOverride.Auto;
            var lit = _bench["2026-11-01-20-30"];
            var off = _bench["2026-11-01-20-30-lights-off"];
            var gpu = $"gpu-synced ms at 20:30: lit {lit.GpuMs:0.00}, lights off {off.GpuMs:0.00} (night look {lit.GpuMs - off.GpuMs:+0.00;-0.00})";
            Debug.Log($"[NightLights] {gpu}");
            _bench.WriteReport("Night lights: 200 lit converted apartments (game-play-building-night-lights 5.2, game-art-detail-night-look 5.3)",
                TriangleLines(designs).Append(gpu).ToArray());

            var noon = _bench["12-00"];
            foreach (var r in _bench.Samples)
            {
                Assert.That(r.Lights, Is.EqualTo(noon.Lights), $"{r.Label}: no real-time lights added");
                // Night has fewer draw calls than noon: the daylight presenter drops sun shadows after dark.
                Assert.That(r.DrawCalls, Is.LessThanOrEqualTo(noon.DrawCalls), $"{r.Label}: no draw calls added");
            }

            Assert.That(_bench["2026-11-01-20-30"].Warmth, Is.GreaterThan(noon.Warmth), "lit windows at 20:30");
            Assert.That(_bench["2026-11-01-20-30"].DrawCalls, Is.EqualTo(_bench["2026-11-01-20-30-lights-off"].DrawCalls),
                "lit and unlit village draw the same calls");
        }
    }
}
#endif
