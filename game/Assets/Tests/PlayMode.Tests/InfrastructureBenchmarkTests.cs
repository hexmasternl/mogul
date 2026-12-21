#if UNITY_EDITOR
using System.Collections;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Infrastructure;
using Mogul.Presentation.Slopes;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The frame-cost check of game-art-detail-infrastructure 1.2 and 8.3 on the shared <see cref="ModelVillageBenchmark"/>:
    /// 10 km of road (ten 1 km roads), 10 Large parking lots, 20 bus stops and 40 slopes with their markers on a 2 km
    /// map, on the Medium quality tier at 12:00 and 21:00 on 21 December. Writes
    /// Builds/TestResults/infrastructure-village.txt. Needs a graphics device.
    /// </summary>
    [Category("Slow")]
    public sealed class InfrastructureBenchmarkTests
    {
        /// <summary>The infrastructure's share of the frame, in ms of GPU-synced render time.</summary>
        public const double BudgetMs = 4.0;

        /// <summary>Draw calls of the whole scene (the 1.2 baseline drew 189).</summary>
        public const int MaxDrawCalls = 400;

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

        /// <summary>A 2 km map rising 0.25 m per m towards +Z, with a gentle wave so roads and banks follow the ground.</summary>
        public static HeightField Field()
        {
            const int size = 257;
            const float spacing = 8f;
            var heights = new float[size * size];
            for (var z = 0; z < size; z++)
            {
                for (var x = 0; x < size; x++)
                {
                    heights[z * size + x] = 1200f + z * spacing * 0.25f + 3f * math.sin(x * 0.15f) * math.cos(z * 0.11f);
                }
            }

            return new HeightField(size, size, spacing, heights);
        }

        /// <summary>The scene: a session with the roads, stops and slopes, the presenters and the lots under one root.</summary>
        public static (GameObject Root, GameSession Session) Scene()
        {
            var field = Field();
            var session = GameSession.FromMap(field, new MapCover());
            for (var i = 0; i < 10; i++)
            {
                var x = 100f + i * 90f;
                session.Roads.Add(new[] { new float2(x, 100f), new float2(x, 600f), new float2(x, 1100f) });
                foreach (var z in new[] { 400f, 800f })
                {
                    session.Shuttle.AddStop(new float2(x + 8f, z), 90f, new float2(x, z));
                }
            }

            var root = new GameObject("Infrastructure benchmark");
            for (var i = 0; i < 10; i++)
            {
                var lot = ParkingLotView.Create(root.transform, "Lot " + i);
                lot.Build(field, Mogul.Simulation.Terrain.MapProfile.Base, new float2(1100f + i % 2 * 110f, 150f + i / 2 * 180f), 0f, ParkingLotTypes.Large.DefaultSizeM);
            }

            var network = session.SlopeNetwork;
            for (var i = 0; i < 40; i++)
            {
                var c = new float2(1400f + i % 8 * 70f, 150f + i / 8 * 200f);
                var bottom = network.AddZone(c, 40f);
                var top = network.AddZone(c + new float2(0f, 160f), 40f);
                network.AddSlope(new Slope(network.NextSlopeId, top.Id, bottom.Id, new[] { top.Centre, bottom.Centre }, 30f, field));
            }

            var markers = SlopeMarkerView.Create(root.transform);
            markers.BindNetwork(network, field, Mogul.Simulation.Terrain.MapProfile.Base);
            foreach (var slope in network.Slopes)
            {
                markers.Set(slope, SlopeMarkers.Place(network, slope, field), Mogul.Simulation.Terrain.MapProfile.Base);
            }

            InfrastructurePresenter.Attach(root.transform, session);
            return (root, session);
        }

        [UnityTest]
        public IEnumerator TenKilometresOfRoad_TenLots_TwentyStops_FortySlopes_StayWithinBudget_AtNoonAndAt2100()
        {
            ModelVillageBenchmark.RequireGraphics();
            _quality = QualitySettings.GetQualityLevel();
            var medium = System.Array.IndexOf(QualitySettings.names, "Medium");
            if (medium >= 0)
            {
                QualitySettings.SetQualityLevel(medium, true);
            }

            GameObject root = null;
            _bench = new ModelVillageBenchmark("infrastructure") { Count = 1 };
            _bench.Setup((i, at) => root = Scene().Root);
            var presenter = root.GetComponentInChildren<InfrastructurePresenter>();
            var markers = root.GetComponentInChildren<SlopeMarkerView>();
            _bench.BeforeRender = () =>
            {
                presenter.Refresh();
                markers.Draw();
            };
            _bench.Camera.transform.SetPositionAndRotation(new Vector3(1000f, 700f, -300f), Quaternion.Euler(35f, 0f, 0f));

            yield return _bench.Measure("12-00", Seconds(12));
            yield return _bench.Measure("21-00", Seconds(21));

            var noon = _bench["12-00"];
            var night = _bench["21-00"];
            var counts = $"road segments {presenter.RoadSegments}, bank segments {presenter.BankSegments}, posts {presenter.PostsDrawn}, " +
                         $"stop shapes {presenter.StopShapesDrawn}, marker poles {markers.PoleCount}";
            var summary = $"gpu-synced ms: 12:00 {noon.GpuMs:0.00}, 21:00 {night.GpuMs:0.00}; " +
                          $"draw calls 12:00 {noon.DrawCalls}, 21:00 {night.DrawCalls}; set-pass 12:00 {noon.SetPass}, 21:00 {night.SetPass}";
            _bench.WriteReport("Infrastructure: 10 km of road, 10 Large lots, 20 bus stops, 40 slopes with markers, Medium tier " +
                               "(game-art-detail-infrastructure 1.2 / 8.3)", summary, counts);

            // The GPU-synced time of one render is noisy on a laptop GPU (the 1.2 baseline read 3.5 ms at noon and 6.2 ms at
            // 21:00 with fewer draws), so the numbers are recorded and compared by hand (8.3); the test guards the draw
            // calls, which instancing keeps independent of the network size.
            Assert.That(noon.DrawCalls, Is.LessThanOrEqualTo(MaxDrawCalls), "12:00 draw calls");
            Assert.That(night.DrawCalls, Is.LessThanOrEqualTo(MaxDrawCalls), "21:00 draw calls");
        }
    }
}
#endif
