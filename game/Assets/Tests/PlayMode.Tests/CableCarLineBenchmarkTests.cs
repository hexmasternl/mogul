#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Lifts.CableCar;
using Mogul.Simulation.Lifts.CableCar;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The detailed cable car line (game-art-detail-cable-cars 6.3): the 3,500 m Cable car 150 with three 60 m towers
    /// and both cabins stays within 80,000 triangles at full detail, and on the Medium tier its rendering (the camera
    /// render with the line minus without it, GPU-synced) stays inside the lift frame budget, framed by the game camera
    /// from 150 m over the base station and 350 m over the middle tower, at noon and at 21:00 on 21 December. Appends
    /// the figures to Builds/TestResults/cablecar-line.txt.
    /// </summary>
    public sealed class CableCarLineBenchmarkTests
    {
        /// <summary>Whole-line triangle cap at full detail (specs/cable-car-models).</summary>
        public const int LineTriangleCap = 80000;

        /// <summary>The lift frame budget (ms, Medium tier), the same 2 ms the gondola and detachable lines are held to.</summary>
        public const double LineBudgetMs = 2.0;

        private static readonly float2 Base = new float2(1000f, 200f);

        private ModelVillageBenchmark _bench;
        private int _quality;

        [TearDown]
        public void TearDown()
        {
            _bench?.Dispose();
            _bench = null;
            QualitySettings.SetQualityLevel(_quality, true);
        }

        public static string ReportPath => Path.Combine(ModelVillageBenchmark.RepositoryRoot, "Builds", "TestResults", "cablecar-line.txt");

        private static CableCarModelInfo Info => AssetDatabase.LoadAssetAtPath<CableCarModelInfo>(CableCarViewTests.InfoPath);

        /// <summary>The 3,500 m line of CableCarViewTests: 3,130 m across a 0.5 slope, towers at 780, 1,565 and 2,350 m.</summary>
        private static (CableCar Car, Func<float, float, float> Ground) Line()
        {
            const float length = 3130f;
            Func<float, float, float> ground = (x, z) =>
            {
                var a = z - Base.y;
                var top = 1500f + length * 0.5f;
                return a < length ? 1500f + math.max(0f, a) * 0.5f : top + (a - length) * math.tan(math.radians(40f));
            };
            var towers = new[] { 780f, 1565f, 2350f }.Select(a => new CableCarTower(a, 60)).ToArray();
            var line = new CableCarLine(CableCarCatalogue.CableCar150Id, Base, Base + new float2(0f, length), towers);
            return (new CableCar(1, CableCarPath.Build(line, ground)), ground);
        }

        [UnityTest]
        [Category("Slow")]
        public IEnumerator ThreeAndAHalfKilometreCableCar150_StaysInsideTheTriangleAndFrameBudgets_DayAndNight()
        {
            ModelVillageBenchmark.RequireGraphics();
            _quality = QualitySettings.GetQualityLevel();
            var medium = Array.IndexOf(QualitySettings.names, "Medium");
            if (medium >= 0)
            {
                QualitySettings.SetQualityLevel(medium, true);
            }

            var info = Info;
            Assert.IsNotNull(info);
            var (car, ground) = Line();
            CableCarView view = null;
            _bench = new ModelVillageBenchmark("cablecar-line") { Count = 1 };
            _bench.Setup((i, at) =>
            {
                view = CableCarView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, info, car, ground);
                view.enabled = false;
                view.Refresh();
                return view.gameObject;
            });
            var full = view.FullDetailTriangles();
            var baseTarget = view.BaseStation.transform.position + Vector3.up * 4f;
            var tower = view.transform.TransformPoint(view.TowerHead(1));
            var views = new[] { ("150m-base", baseTarget, 150f), ("350m-tower", tower, 350f) };
            var times = new[] { ("noon", NightLightPresenterTests.At(2026, 12, 21, 12, 0)), ("21h", NightLightPresenterTests.At(2026, 12, 21, 21, 0)) };

            var rows = new List<string>();
            var added = new List<(string Label, double Gpu, double Cpu)>();
            foreach (var (name, target, distance) in views)
            {
                foreach (var (time, seconds) in times)
                {
                    var rotation = Quaternion.Euler(40f, 60f, 0f);
                    _bench.Camera.transform.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
                    view.SetTowerLod(Vector3.Distance(_bench.Camera.transform.position, tower) > CableCarView.TowerLod1Distance ? 1 : 0);
                    view.gameObject.SetActive(true);
                    var with = $"{name}-{time}-line";
                    yield return _bench.Measure(with, seconds);
                    var a = _bench[with];
                    rows.Add(a.Row);
                    view.gameObject.SetActive(false);
                    var without = $"{name}-{time}-empty";
                    yield return _bench.Measure(without, seconds);
                    var b = _bench[without];
                    rows.Add(b.Row);
                    added.Add(($"{name} {time}", a.GpuMs - b.GpuMs, a.CpuMs - b.CpuMs));
                }
            }

            view.gameObject.SetActive(true);
            var text = $"== {DateTime.Now:yyyy-MM-dd HH:mm} 3,500 m Cable car 150: {car.Line.Towers.Count} towers, 2 cabins, " +
                       $"{full:N0} triangles at full detail (cap {LineTriangleCap:N0}), {QualitySettings.names[QualitySettings.GetQualityLevel()]}, {SystemInfo.graphicsDeviceName}\n" +
                       ModelVillageBenchmark.Header + "\n" + string.Join("\n", rows) + "\n" +
                       string.Join("\n", added.ConvertAll(x => $"line adds at {x.Label}: {x.Gpu:0.00} ms gpu-synced, {x.Cpu:0.00} ms cpu render (budget {LineBudgetMs} ms)")) + "\n";
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath)!);
            File.AppendAllText(ReportPath, text);
            Debug.Log("[CableCarLine]\n" + text);

            Assert.LessOrEqual(full, LineTriangleCap, "whole line at full detail");
            foreach (var (label, gpu, _) in added)
            {
                Assert.Less(gpu, LineBudgetMs, $"{label}: the line inside the lift frame budget");
            }
        }
    }
}
#endif
