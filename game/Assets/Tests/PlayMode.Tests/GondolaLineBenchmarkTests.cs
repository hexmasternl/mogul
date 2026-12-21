#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using Mogul.Presentation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Gondola;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The detailed gondola line (game-art-detail-gondolas 3.2, 3.3, design D3, D4): the synthetic 5,000 m Gondola 10
    /// with a mid-station of <see cref="GondolaSandboxReview.Longest"/> stays within 340,000 triangles at full detail,
    /// and on the Medium tier its rendering (the camera render with the line minus without it, GPU-synced) stays
    /// inside the lift frame budget, framed by the game camera from 150 m and 350 m over the mid-station at noon on
    /// 21 December. Appends the figures to Builds/TestResults/gondola-line.txt. A colour change keeps the cabins on
    /// the palette detail material with the same draws.
    /// </summary>
    public sealed class GondolaLineBenchmarkTests
    {
        /// <summary>Whole-line triangle cap at full detail (specs/gondola-models, design D3).</summary>
        public const int LineTriangleCap = 340000;

        /// <summary>
        /// The lift frame budget (ms, Medium tier): what the line may add to a frame, the same 2 ms the detachable chair
        /// rendering is held to (DetachableLiftSandboxReview).
        /// </summary>
        public const double LineBudgetMs = 2.0;

        private ModelVillageBenchmark _bench;
        private int _quality;
        private GameObject _view;

        [TearDown]
        public void TearDown()
        {
            _bench?.Dispose();
            _bench = null;
            if (_view != null)
            {
                Object.Destroy(_view);
            }

            QualitySettings.SetQualityLevel(_quality, true);
        }

        public static string ReportPath => Path.Combine(ModelVillageBenchmark.RepositoryRoot, "Builds", "TestResults", "gondola-line.txt");

        private static GondolaLiftModelInfo Info => AssetDatabase.LoadAssetAtPath<GondolaLiftModelInfo>("Assets/Mogul/Content/Prefabs/Lifts/Gondola/GondolaLiftModelInfo.asset");

        [Test]
        public void ColourChange_KeepsTheCabinsOnThePaletteDetailMaterial_WithTheSameDraws()
        {
            _quality = QualitySettings.GetQualityLevel();
            var info = Info;
            Assert.IsNotNull(info);
            Assert.AreEqual("Mogul/PaletteDetail", info.Palette.shader.name, "cabins and towers on the palette detail material");
            Assert.IsTrue(info.Palette.enableInstancing, "cabins are drawn instanced");
            var lift = GondolaSandboxReview.Longest();
            var view = GondolaLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, info, lift);
            view.enabled = false;
            _view = view.gameObject;
            var kit = info.Get(lift.Type.Id);
            var body = kit.CabinClosed[0];
            Assert.IsTrue(body.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), "the body keeps its Detail UV");
            Assert.IsTrue(body.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), "and its AO colour");
            foreach (var towers in view.TowerMeshes)
            {
                Assert.IsTrue(towers.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), $"{towers.name}: merged with the Detail UV");
                Assert.IsTrue(towers.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), $"{towers.name}: and the AO colour");
            }

            Assert.AreEqual(lift.Id, view.SignNumber, "the stations' lift signs show the lift's number");

            view.PlaceCabins(Vector3.zero, 1f, true);
            var materials = view.Cabins.Materials;
            var draws = view.Cabins.DrawCalls;
            for (var colour = 1; colour < GondolaCabinColours.Count; colour++)
            {
                Assert.IsTrue(lift.SetCabinColour(colour));
                view.PlaceCabins(Vector3.zero, 1f, true);
                Assert.AreEqual(colour, view.Cabins.DrawnColour);
                Assert.AreEqual(info.ColourOffsets[colour], view.Cabins.DrawnOffset, "through the palette offset on UV0");
                Assert.AreEqual(materials, view.Cabins.Materials, "no new material");
                Assert.AreEqual(draws, view.Cabins.DrawCalls, "the same four draws per bucket");
            }
        }

        [UnityTest]
        [Category("Slow")]
        public IEnumerator FiveKilometreGondola10_WithAMidStation_StaysInsideTheTriangleAndFrameBudgets()
        {
            ModelVillageBenchmark.RequireGraphics();
            _quality = QualitySettings.GetQualityLevel();
            var medium = Array.IndexOf(QualitySettings.names, "Medium");
            if (medium >= 0)
            {
                QualitySettings.SetQualityLevel(medium, true);
            }

            var info = Info;
            var lift = GondolaSandboxReview.Longest();
            GondolaLiftView view = null;
            _bench = new ModelVillageBenchmark("gondola-line") { Count = 1 };
            _bench.Setup((i, at) =>
            {
                view = GondolaLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, info, lift);
                view.enabled = false;
                return view.gameObject;
            });
            var full = view.FullDetailTriangles();
            var target = view.MidStation.transform.position + Vector3.up * 4f;
            var cabinTris = 0;
            var draws = 0;
            _bench.BeforeRender = () =>
            {
                if (view.gameObject.activeSelf)
                {
                    view.PlaceCabins(_bench.Camera.transform.position, 1f, true);
                    cabinTris = view.Cabins.Triangles;
                    draws = view.Cabins.DrawCalls;
                }
            };

            var rows = new System.Collections.Generic.List<string>();
            var added = new System.Collections.Generic.List<(string Label, double Gpu, double Cpu)>();
            var noon = NightLightPresenterTests.At(2026, 12, 21, 12, 0);
            foreach (var distance in new[] { 150f, 350f })
            {
                var rotation = Quaternion.Euler(40f, 60f, 0f);
                _bench.Camera.transform.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
                view.gameObject.SetActive(true);
                var with = $"{distance:0}m-line";
                yield return _bench.Measure(with, noon);
                var a = _bench[with];
                rows.Add($"{a.Row}\tcabins {cabinTris} triangles, {draws} instanced draws");
                view.gameObject.SetActive(false);
                var without = $"{distance:0}m-empty";
                yield return _bench.Measure(without, noon);
                var b = _bench[without];
                rows.Add(b.Row);
                added.Add(($"{distance:0} m", a.GpuMs - b.GpuMs, a.CpuMs - b.CpuMs));
            }

            view.gameObject.SetActive(true);
            var text = $"== {DateTime.Now:yyyy-MM-dd HH:mm} 5,000 m Gondola 10 with a mid-station: {lift.Line.Towers.Count} towers, {lift.CabinCount} cabins, " +
                       $"{full:N0} triangles at full detail (cap {LineTriangleCap:N0}), {QualitySettings.names[QualitySettings.GetQualityLevel()]}, {SystemInfo.graphicsDeviceName}\n" +
                       ModelVillageBenchmark.Header + "\n" + string.Join("\n", rows) + "\n" +
                       string.Join("\n", added.ConvertAll(x => $"line adds at {x.Label}: {x.Gpu:0.00} ms gpu-synced, {x.Cpu:0.00} ms cpu render (budget {LineBudgetMs} ms)")) + "\n";
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath)!);
            File.AppendAllText(ReportPath, text);
            Debug.Log("[GondolaLine]\n" + text);

            Assert.LessOrEqual(full, LineTriangleCap, "whole line at full detail");
            foreach (var (label, gpu, _) in added)
            {
                Assert.Less(gpu, LineBudgetMs, $"{label}: the line inside the lift frame budget");
            }
        }
    }
}
#endif
