#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings.Lodging;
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
    /// The frame-cost check of game-art-detail-lodging 5.3 on the shared <see cref="ModelVillageBenchmark"/>: a
    /// village of 200 mixed converted lodging buildings (the 9 designs in turn, Light snow, each with its own seed) on the
    /// Medium quality tier at 12:00 and 21:00 on 21 December. Both frames stay within the 4 ms buildings budget, and the
    /// lit 21:00 frame draws the same calls as the same frame with the lights forced off (the night look adds no
    /// draw calls). Writes Builds/TestResults/lodging-village.txt. Needs a graphics device.
    /// </summary>
    [Category("Slow")]
    public sealed class LodgingVillageBenchmarkTests
    {
        private const string SetPath = "Assets/Mogul/Content/Prefabs/Buildings/Lodging/LodgingPrefabSet.asset";

        /// <summary>The buildings' share of the frame (look-and-feel §5), in ms of GPU-synced render time.</summary>
        public const double BuildingsBudgetMs = 4.0;

        private ModelVillageBenchmark _bench;
        private int _quality;

        [TearDown]
        public void TearDown()
        {
            _bench?.Dispose();
            _bench = null;
            QualitySettings.SetQualityLevel(_quality, true);
        }

        private static double Seconds(int hour) => NightLightPresenterTests.At(2026, 12, 21, hour, 0);

        [UnityTest]
        public IEnumerator TwoHundredLodgings_StayWithinTheBuildingsBudget_AtNoonAndAt2100()
        {
            ModelVillageBenchmark.RequireGraphics();
            _quality = QualitySettings.GetQualityLevel();
            var medium = System.Array.IndexOf(QualitySettings.names, "Medium");
            if (medium >= 0)
            {
                QualitySettings.SetQualityLevel(medium, true);
            }

            var set = AssetDatabase.LoadAssetAtPath<LodgingPrefabSet>(SetPath);
            var designs = set.Entries.Select(e => e.Prefab).ToArray();
            _bench = new ModelVillageBenchmark("lodging") { Spacing = new Vector2(34f, 26f) };
            _bench.Setup((i, at) =>
            {
                var view = Object.Instantiate(designs[i % designs.Length], at, Quaternion.identity);
                view.SetSnowLevelOverride(BuildingSnowLevel.Light);
                view.SetNightLights(NightLightRenderers.ValueOf(NightLightClass.Accommodation, NightLightRenderers.LodgingFamily, i));
                return view.gameObject;
            });

            yield return _bench.Measure("12-00", Seconds(12));
            yield return _bench.Measure("21-00", Seconds(21));
            _bench.Nights.Override = NightLightOverride.Off;
            yield return _bench.Measure("21-00-lights-off", Seconds(21), savePicture: false);
            _bench.Nights.Override = NightLightOverride.Auto;

            var noon = _bench["12-00"];
            var night = _bench["21-00"];
            var off = _bench["21-00-lights-off"];
            var summary = $"gpu-synced ms: 12:00 {noon.GpuMs:0.00}, 21:00 {night.GpuMs:0.00} (lights off {off.GpuMs:0.00}); " +
                          $"draw calls 12:00 {noon.DrawCalls}, 21:00 {night.DrawCalls}, 21:00 off {off.DrawCalls}";
            Debug.Log($"[LodgingVillage] {summary}");
            _bench.WriteReport("Lodging: 200 mixed converted chalets, guesthouses and hostels, Medium tier (game-art-detail-lodging 5.3)", new[] { summary });

            Assert.That(noon.GpuMs, Is.LessThanOrEqualTo(BuildingsBudgetMs), "12:00 within the buildings budget");
            Assert.That(night.GpuMs, Is.LessThanOrEqualTo(BuildingsBudgetMs), "21:00 within the buildings budget");
            Assert.That(night.DrawCalls, Is.EqualTo(off.DrawCalls), "the night look adds no draw calls");
            Assert.That(night.DrawCalls, Is.LessThanOrEqualTo(noon.DrawCalls), "no draw calls added at night (sun shadows drop after dark)");
            Assert.That(night.Lights, Is.EqualTo(noon.Lights), "no real-time lights added");
        }
    }
}
#endif
