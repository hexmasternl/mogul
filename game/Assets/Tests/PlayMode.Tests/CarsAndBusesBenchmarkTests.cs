#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Mogul.Presentation.Infrastructure;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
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
    /// The full-car-park measurement of game-art-detail-cars-buses 1.2 and 6.3 (design D11) on the shared
    /// <see cref="ModelVillageBenchmark"/>: four full default Large parking lots, 40 cars driving through on the main
    /// road and a shuttle line with 4 buses, framed by the game camera from 150 m and 350 m at 12:00 and 21:00 on
    /// 21 December, Medium tier. Appends the frame time (CPU and GPU-synced), draw calls, batches, set-pass calls and
    /// triangles to Builds/TestResults/cars-and-buses.txt, so the baseline and the detailed models stand side by side.
    /// Needs a graphics device.
    /// </summary>
    [Category("Slow")]
    public sealed class CarsAndBusesBenchmarkTests
    {
        /// <summary>Draw calls of the whole scene; instancing keeps them independent of the number of cars.</summary>
        public const int MaxDrawCalls = 300;

        public const int Lots = 4;
        public const int DrivingCars = 40;
        public const int Buses = 4;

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

        public static string ReportPath => Path.Combine(ModelVillageBenchmark.RepositoryRoot, "Builds", "TestResults", "cars-and-buses.txt");

        /// <summary>The lots' common centre, where the camera looks.</summary>
        public static Vector3 Target => new Vector3(450f, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(1200f), 335f);

        /// <summary>A flat 1 km map with the main road along x = 300, four full Large lots east of it, 40 cars on the road and a 4-bus line.</summary>
        public static (GameObject Root, GameSession Session) Scene()
        {
            const int size = 129;
            var heights = new float[size * size];
            for (var i = 0; i < heights.Length; i++)
            {
                heights[i] = 1200f;
            }

            var field = new HeightField(size, size, 8f, heights);
            var session = GameSession.FromMap(field, new MapCover());
            session.LayValleyRoad(new[] { new float2(300f, 0f), new float2(300f, 1024f) });
            var group = 1;
            var colour = 0;
            for (var l = 0; l < Lots; l++)
            {
                var lot = new BuildParkingLotCommand(new float2(450f, 200f + l * 90f), 0f, typeId: ParkingLotTypes.Large.Id).Execute(session).Lot;
                Assert.IsNotNull(lot, "Large lot " + l);
                for (var bay = session.Cars.FreeBay(lot); bay >= 0; bay = session.Cars.FreeBay(lot))
                {
                    var model = (CarModel)(group % 7 == 0 ? 2 : group % 2);
                    session.Cars.Restore(session.Roads, lot, group++, bay, CarState.Parked, 0f, model, colour++ % InfrastructureTuning.CarPaletteSize, 0, 1);
                }
            }

            for (var i = 0; i < DrivingCars; i++)
            {
                var car = session.Cars.Restore(session.Roads, null, group++, -1, CarState.DrivingThrough, 0f, (CarModel)(i % 3), i % InfrastructureTuning.CarPaletteSize, i % 2, 1 - i % 2);
                car.Along = car.RouteLength * (i + 0.5f) / DrivingCars;
            }

            var a = session.Shuttle.AddStop(new float2(310f, 250f), 90f, new float2(300f, 250f));
            var b = session.Shuttle.AddStop(new float2(310f, 450f), 90f, new float2(300f, 450f));
            var line = session.Shuttle.CreateLine(session.Roads, new[] { a.Id, b.Id }, session.Calendar.GameSeconds);
            Assert.IsNotNull(line, "the shuttle line");
            while (line.Buses.Count < Buses && session.Shuttle.AddBus(line, session.Calendar.GameSeconds))
            {
            }

            for (var i = 0; i < line.Buses.Count; i++)
            {
                line.Buses[i].Along = line.LoopLength * i / line.Buses.Count;
            }

            var root = new GameObject("Cars and buses benchmark");
            InfrastructurePresenter.Attach(root.transform, session);
            return (root, session);
        }

        [UnityTest]
        public IEnumerator FourFullLargeLots_FortyDrivingCars_FourBuses_AtNoonAndAt2100_From150And350m()
        {
            ModelVillageBenchmark.RequireGraphics();
            _quality = QualitySettings.GetQualityLevel();
            var medium = Array.IndexOf(QualitySettings.names, "Medium");
            if (medium >= 0)
            {
                QualitySettings.SetQualityLevel(medium, true);
            }

            GameObject root = null;
            GameSession session = null;
            _bench = new ModelVillageBenchmark("cars-and-buses") { Count = 1 };
            _bench.Setup((i, at) =>
            {
                (root, session) = Scene();
                return root;
            });
            var presenter = root.GetComponentInChildren<InfrastructurePresenter>();
            presenter.LodCamera = _bench.Camera;
            var triangles = 0L;
            _bench.BeforeRender = () =>
            {
                presenter.Refresh();
                triangles = presenter.TrianglesDrawn;
            };

            var rows = new System.Collections.Generic.List<string>();
            foreach (var distance in new[] { 150f, 350f })
            {
                var rotation = Quaternion.Euler(35f, 0f, 0f);
                _bench.Camera.transform.SetPositionAndRotation(Target - rotation * Vector3.forward * distance, rotation);
                foreach (var hour in new[] { 12, 21 })
                {
                    var label = $"{distance:0}m-{hour:00}-00";
                    yield return _bench.Measure(label, Seconds(hour));
                    var s = _bench[label];
                    rows.Add($"{s.Row}\t{triangles}\tlit cars {presenter.LitCarsDrawn}, lit buses {presenter.LitBusesDrawn}");
                }
            }

            var models = CarMeshSet.Load() != null ? "detailed models" : "boxes (baseline)";
            var text = $"== {DateTime.Now:yyyy-MM-dd HH:mm} {models}: {presenter.CarsDrawn} cars ({Lots} full Large lots + {DrivingCars} driving), " +
                       $"{presenter.BusesDrawn} buses, {QualitySettings.names[QualitySettings.GetQualityLevel()]}, {SystemInfo.graphicsDeviceName}\n" +
                       ModelVillageBenchmark.Header + "\ttriangles (cars and buses)\n" + string.Join("\n", rows) + "\n";
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath)!);
            File.AppendAllText(ReportPath, text);
            Debug.Log("[CarsAndBuses]\n" + text);

            Assert.That(presenter.CarsDrawn, Is.GreaterThan(Lots * 200 + DrivingCars - 1), "four full Large lots and the driving cars");
            Assert.AreEqual(Buses, presenter.BusesDrawn);
            foreach (var s in _bench.Samples)
            {
                Assert.That(s.DrawCalls, Is.LessThanOrEqualTo(MaxDrawCalls), s.Label + " draw calls");
            }
        }
    }
}
#endif
