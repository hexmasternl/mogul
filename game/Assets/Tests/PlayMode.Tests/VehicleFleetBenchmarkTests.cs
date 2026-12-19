#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Grooming;
using Mogul.Simulation.Services;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The frame-cost check of game-art-detail-service-vehicles 1.2 and 4.4 on the shared <see cref="ModelVillageBenchmark"/>:
    /// a grooming fleet out at night, 6 piste groomers away from their spots (with the groomer light rig of
    /// <see cref="GroomerPresenter.CreateLights"/>) and 6 snowmobiles riding, at 21:00 on 21 December on the Medium tier,
    /// seen from about 60 m. Writes Builds/TestResults/vehicle-fleet-village.txt with the frame time, draw calls, lights and
    /// the LOD0 / LOD1 triangles per vehicle. Run it alone (parallel shards distort the frame time). Needs a graphics device.
    /// </summary>
    [Category("Slow")]
    public sealed class VehicleFleetBenchmarkTests
    {
        /// <summary>The vehicles' share of the frame, ms of GPU-synced render time (a handful of vehicles near the camera).</summary>
        public const double VehiclesBudgetMs = 4.0;

        private ModelVillageBenchmark _bench;
        private int _quality;

        [TearDown]
        public void TearDown()
        {
            _bench?.Dispose();
            _bench = null;
            QualitySettings.SetQualityLevel(_quality, true);
        }

        private static int Triangles(GameObject prefab, string lod) =>
            prefab.GetComponentsInChildren<MeshFilter>(true)
                .Where(f => f.sharedMesh != null && f.name.EndsWith(lod))
                .Sum(f => (int)Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(i => (long)f.sharedMesh.GetIndexCount(i)) / 3);

        [UnityTest]
        public IEnumerator SixGroomersAndSixSnowmobiles_AtNight_StayWithinTheBudget()
        {
            ModelVillageBenchmark.RequireGraphics();
            _quality = QualitySettings.GetQualityLevel();
            var medium = System.Array.IndexOf(QualitySettings.names, "Medium");
            if (medium >= 0)
            {
                QualitySettings.SetQualityLevel(medium, true);
            }

            var set = AssetDatabase.LoadAssetAtPath<ServiceVehiclePrefabSet>("Assets/Mogul/Content/Prefabs/Vehicles/ServiceVehiclePrefabSet.asset");
            var groomer = set.Get(ServiceVehicleKind.PisteGroomer);
            var snowmobile = set.Get(ServiceVehicleKind.Snowmobile);
            var tris = set.Entries.Where(e => e.Prefab != null)
                .Select(e => $"{e.Prefab.name} LOD0 {Triangles(e.Prefab.gameObject, "_LOD0")} / LOD1 {Triangles(e.Prefab.gameObject, "_LOD1")}").ToArray();

            _bench = new ModelVillageBenchmark("vehicle-fleet") { Count = 12, PerRow = 6, Spacing = new Vector2(12f, 14f) };
            _bench.Setup((i, at) =>
            {
                var g = i < 6;
                var view = Object.Instantiate(g ? groomer : snowmobile, at, Quaternion.identity);
                if (g)
                {
                    GroomerPresenter.ShowLights(view, true);
                }
                else
                {
                    view.SetLamps(true);
                }

                return view.gameObject;
            });
            // The fleet from the near game camera (about 60 m), so the groomers draw their detailed level.
            _bench.Camera.transform.SetPositionAndRotation(new Vector3(30f, 38f, -42f), Quaternion.Euler(38f, 0f, 0f));

            yield return _bench.Measure("21-00", NightLightPresenterTests.At(2026, 12, 21, 21, 0));

            var night = _bench["21-00"];
            var summary = $"gpu-synced ms 21:00 {night.GpuMs:0.00}; cpu ms {night.CpuMs:0.00}; draw calls {night.DrawCalls}; set-pass {night.SetPass}; lights {night.Lights}";
            Debug.Log($"[VehicleFleet] {summary}; triangles {string.Join("; ", tris)}");
            _bench.WriteReport("Vehicle fleet: 6 groomers away and 6 snowmobiles riding, 21:00, Medium tier (game-art-detail-service-vehicles 1.2 / 4.4)",
                new[] { summary, "triangles: " + string.Join("; ", tris) });

            Assert.That(night.GpuMs, Is.LessThanOrEqualTo(VehiclesBudgetMs), "21:00 within the vehicles' share of the frame");
        }
    }
}
#endif
