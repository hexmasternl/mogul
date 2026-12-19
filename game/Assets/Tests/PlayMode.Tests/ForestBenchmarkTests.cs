#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Presentation.Lighting;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The forest measurement of game-art-detail-nature 1.2 and 6.6 (design D7): a new game on the full base map, the
    /// default camera view at 40, 150 and 350 m and the overview (the maximum distance), Medium tier, at 12:00 and
    /// 21:00 on 21 December. Records the <see cref="TerrainTreeRenderer"/> CPU time (rebuild of the draw lists and
    /// submission of the draws), the frame time and the GPU frame time (FrameTimingManager, 0 where the editor does
    /// not report it), draw calls and triangles, and appends them to Builds/TestResults/forest.txt so the baseline and
    /// the detailed models stand side by side. Planted saplings are not included: game-play-forest-management has not
    /// landed (task 1.3); whichever change lands second re-runs this measurement.
    /// </summary>
    [Category("Slow")]
    public sealed class ForestBenchmarkTests : MogulUiFixture
    {
        /// <summary>Design D7: the forest's share of the frame on the Medium tier.</summary>
        public const double ForestBudgetMs = 4.0;

        /// <summary>A hard check on the scene's draw calls; instancing keeps them independent of the tree count.</summary>
        public const int MaxDrawCalls = 1500;

        private const int SettleFrames = 12;
        private const int MeasureFrames = 40;

        private int _quality;

        public static string ReportPath => Path.Combine(ModelVillageBenchmark.RepositoryRoot, "Builds", "TestResults", "forest.txt");

        private static BaseMapLoader Loader => UnityEngine.Object.FindAnyObjectByType<BaseMapLoader>();

        [UnityTearDown]
        public IEnumerator LeaveTheGame()
        {
            QualitySettings.SetQualityLevel(_quality, true);
            yield return LeaveToEmptyScene();
        }

        public struct Row
        {
            public string Label;
            public int Trees;
            public string PerLod;
            public double RebuildMs;
            public double DrawMs;
            public double FrameMs;
            public double GpuMs;
            public long DrawCalls;
            public long Triangles;

            public override string ToString() =>
                $"{Label}\t{Trees}\t{PerLod}\t{RebuildMs:0.00}\t{DrawMs:0.00}\t{FrameMs:0.00}\t{GpuMs:0.00}\t{DrawCalls}\t{Triangles}";
        }

        public const string Header = "view\ttrees drawn\tper LOD\trebuild ms\tsubmit ms\tcpu render ms\tgpu-synced ms\tdraw calls\ttriangles";

        [UnityTest]
        public IEnumerator DefaultView_At40_150_350m_AndTheOverview_ByDayAndAtNight()
        {
            ModelVillageBenchmark.RequireGraphics();
            _quality = QualitySettings.GetQualityLevel();
            var medium = Array.IndexOf(QualitySettings.names, "Medium");
            if (medium >= 0)
            {
                QualitySettings.SetQualityLevel(medium, true);
            }

            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && CameraRig.Current != null, "Game scene with the camera rig");
            yield return Frames(3);

            var rig = CameraRig.Current;
            var trees = Loader.Trees;
            Assert.IsNotNull(trees, "the tree renderer");
            var daylight = UnityEngine.Object.FindAnyObjectByType<DaylightPresenter>();
            var start = rig.Settings.StartView;
            var limits = rig.Limits;

            using var drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var rows = new List<Row>();
            foreach (var hour in new[] { 12, 21 })
            {
                if (daylight != null)
                {
                    daylight.PinnedGameSeconds = NightLightPresenterTests.At(2026, 12, 21, hour, 0);
                }

                foreach (var distance in new[] { 40f, 150f, 350f, limits.MaxDistance })
                {
                    var d = Mathf.Clamp(distance, limits.MinDistance, limits.MaxDistance);
                    rig.SetView(new CameraView(start.Focus, start.Heading, CameraRigMath.BasePitch(d, limits), d));
                    for (var i = 0; i < SettleFrames; i++)
                    {
                        yield return null;
                    }

                    // The batch-mode player shows no game view: render the rig's camera into a texture by hand, with
                    // the tree draws submitted for it, and time the render on the CPU and GPU-synced (read-back).
                    var camera = Camera.main;
                    var previousTarget = camera.targetTexture;
                    var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
                    camera.targetTexture = rt;
                    var pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    trees.Submit(camera);
                    camera.Render();
                    yield return null;
                    var calls = drawCalls.LastValue;
                    var tris = triangles.LastValue;
                    var rebuild = trees.LastRebuildMilliseconds;
                    var frames = new List<double>();
                    var gpus = new List<double>();
                    var draws = new List<double>();
                    for (var i = 0; i < MeasureFrames / 4; i++)
                    {
                        var watch = System.Diagnostics.Stopwatch.StartNew();
                        trees.Submit(camera);
                        draws.Add(trees.LastDrawMilliseconds);
                        camera.Render();
                        watch.Stop();
                        frames.Add(watch.Elapsed.TotalMilliseconds);
                        yield return null;
                        Read(rt, pixel);
                        watch.Restart();
                        trees.Submit(camera);
                        camera.Render();
                        Read(rt, pixel);
                        watch.Stop();
                        gpus.Add(watch.Elapsed.TotalMilliseconds);
                        yield return null;
                    }

                    camera.targetTexture = previousTarget;
                    UnityEngine.Object.Destroy(rt);
                    UnityEngine.Object.Destroy(pixel);
                    var frame = Median(frames);
                    var gpu = Median(gpus);
                    var draw = Median(draws);

                    var row = new Row
                    {
                        Label = $"{(distance >= limits.MaxDistance ? "overview" : $"{distance:0}m")}-{hour:00}-00",
                        Trees = trees.VisiblePerLod.Sum(),
                        PerLod = string.Join("/", trees.VisiblePerLod),
                        RebuildMs = rebuild,
                        DrawMs = draw,
                        FrameMs = frame,
                        GpuMs = gpu,
                        DrawCalls = calls,
                        Triangles = tris,
                    };
                    rows.Add(row);
                }
            }

            var text = $"== {DateTime.Now:yyyy-MM-dd HH:mm} {Describe()} {trees.InstanceCount} instances, " +
                       $"{QualitySettings.names[QualitySettings.GetQualityLevel()]}, {SystemInfo.graphicsDeviceName}\n" +
                       Header + "\n" + string.Join("\n", rows) + "\n";
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath)!);
            File.AppendAllText(ReportPath, text);
            Debug.Log("[Forest]\n" + text);

            Assert.That(trees.InstanceCount, Is.GreaterThan(1000), "the base map's forest");
            foreach (var row in rows)
            {
                Assert.That(row.Trees, Is.GreaterThan(0), row.Label + " draws trees");
                Assert.That(row.DrawCalls, Is.LessThanOrEqualTo(MaxDrawCalls), row.Label + " draw calls");
                if (row.RebuildMs + row.DrawMs > ForestBudgetMs)
                {
                    Debug.LogWarning($"[Forest] {row.Label}: tree renderer CPU {row.RebuildMs + row.DrawMs:0.00} ms over the {ForestBudgetMs} ms budget");
                }
            }
        }

        private static void Read(RenderTexture rt, Texture2D pixel)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
            RenderTexture.active = previous;
        }

        private static double Median(List<double> values)
        {
            var sorted = values.OrderBy(v => v).ToList();
            return sorted.Count == 0 ? 0 : sorted[sorted.Count / 2];
        }

        /// <summary>Which models the measurement ran on: the nature material marks the detailed models.</summary>
        private static string Describe()
        {
            var material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Mogul/Content/Materials/MogulNatureDetail.mat");
            return material != null ? "detailed nature models," : "palette nature models (baseline),";
        }
    }
}
#endif
