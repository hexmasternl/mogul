#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings.Services;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The frame-cost check of game-art-detail-retail 1.2 and 5.3 on the shared <see cref="ModelVillageBenchmark"/>: a
    /// village of 200 retail buildings (50 of each of the 4 designs, Light snow) on the Medium quality tier at 12:00 and
    /// 21:00 on 21 December. Retail never lights (building-night-lights), so the 21:00 frame adds no lights and no draw
    /// calls. Writes Builds/TestResults/retail-village.txt with the frame time, draw calls, batches and the LOD0 and
    /// LOD1 triangles per design. Needs a graphics device.
    /// </summary>
    [Category("Slow")]
    public sealed class RetailVillageBenchmarkTests
    {
        private const string SetPath = "Assets/Mogul/Content/Prefabs/Buildings/Retail/RetailPrefabSet.asset";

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

        private static int Triangles(GameObject prefab, string lod) =>
            prefab.GetComponentsInChildren<MeshFilter>(true)
                .Where(f => f.sharedMesh != null && f.name.EndsWith(lod))
                .Sum(f => (int)Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(i => (long)f.sharedMesh.GetIndexCount(i)) / 3);

        [UnityTest]
        public IEnumerator TwoHundredRetailBuildings_StayWithinTheBuildingsBudget_AtNoonAndAt2100()
        {
            ModelVillageBenchmark.RequireGraphics();
            _quality = QualitySettings.GetQualityLevel();
            var medium = System.Array.IndexOf(QualitySettings.names, "Medium");
            if (medium >= 0)
            {
                QualitySettings.SetQualityLevel(medium, true);
            }

            var set = AssetDatabase.LoadAssetAtPath<RetailPrefabSet>(SetPath);
            var designs = set.Entries.Select(e => e.Prefab).ToArray();
            Assert.That(designs, Has.Length.EqualTo(4), "the 4 retail designs");
            var tris = designs.Select(d => $"{d.name} LOD0 {Triangles(d.gameObject, "_LOD0")} / LOD1 {Triangles(d.gameObject, "_LOD1")}").ToArray();

            _bench = new ModelVillageBenchmark("retail") { Spacing = new Vector2(30f, 26f) };
            _bench.Setup((i, at) =>
            {
                var view = Object.Instantiate(designs[i % designs.Length], at, Quaternion.identity);
                view.SetSnowLevelOverride(BuildingSnowLevel.Light);
                return view.gameObject;
            });

            yield return _bench.Measure("12-00", Seconds(12));
            yield return _bench.Measure("21-00", Seconds(21));

            var noon = _bench["12-00"];
            var night = _bench["21-00"];
            var summary = $"gpu-synced ms: 12:00 {noon.GpuMs:0.00}, 21:00 {night.GpuMs:0.00}; " +
                          $"draw calls 12:00 {noon.DrawCalls}, 21:00 {night.DrawCalls}; batches 12:00 {noon.Batches}, 21:00 {night.Batches}";
            Debug.Log($"[RetailVillage] {summary}; triangles {string.Join("; ", tris)}");
            _bench.WriteReport("Retail: 50 of each of the 4 retail designs, Medium tier (game-art-detail-retail 1.2 / 5.3)",
                new[] { summary, "triangles (Heavy cap included): " + string.Join("; ", tris) });

            Assert.That(noon.GpuMs, Is.LessThanOrEqualTo(BuildingsBudgetMs), "12:00 within the buildings budget");
            Assert.That(night.GpuMs, Is.LessThanOrEqualTo(BuildingsBudgetMs), "21:00 within the buildings budget");
            Assert.That(night.DrawCalls, Is.LessThanOrEqualTo(noon.DrawCalls), "retail adds no draw calls at night");
            Assert.That(night.Lights, Is.EqualTo(noon.Lights), "retail adds no real-time lights");
        }
    }
}
#endif
