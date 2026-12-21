#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// Tow lifts task 7.3: a profiling scene of 10 T-bars of 1,500 m and 10 Button lifts of 500 m, all running
    /// with a third of the up-side carriers ridden, on the Medium quality tier. Carrier rendering (placing the
    /// carriers and submitting the instanced draws, plus the camera render of them) must stay within the 2 ms
    /// visitor-and-carrier budget and one simulation step of all 20 lifts within 0.2 ms (engine.md §10).
    /// Writes Builds/TestResults/tow_profile.txt.
    /// </summary>
    public sealed class TowLiftProfilingTests
    {
        public const float CarrierBudgetMs = 2f;
        public const float StepBudgetMs = 0.2f;
        private const int Frames = 240;

        private readonly List<Object> _created = new List<Object>();
        private int _quality;

        [SetUp]
        public void Medium()
        {
            _quality = QualitySettings.GetQualityLevel();
            var medium = System.Array.IndexOf(QualitySettings.names, "Medium");
            Assert.GreaterOrEqual(medium, 0, "a Medium quality tier");
            QualitySettings.SetQualityLevel(medium, true);
        }

        [TearDown]
        public void TearDown()
        {
            QualitySettings.SetQualityLevel(_quality, true);
            foreach (var o in _created.Where(o => o != null))
            {
                Object.Destroy(o);
            }

            _created.Clear();
        }

        [UnityTest]
        public IEnumerator TwentyLifts_StayWithinTheCarrierAndSimulationBudgets()
        {
            var terrain = new SlopeTowTerrain();
            var set = TowLiftViewTests.LoadSet();
            var root = new GameObject("Tow lift profiling scene");
            _created.Add(root);
            var lifts = new List<TowLift>();
            var views = new List<TowLiftView>();
            var cos = math.cos(math.radians(15f));
            for (var i = 0; i < 20; i++)
            {
                var tbar = i < 10;
                var type = tbar ? TowLiftCatalogue.TBar : TowLiftCatalogue.Button;
                var length = tbar ? 1500f : 500f;
                var x = tbar ? 400f + 45f * i : 1200f + 45f * (i - 10);
                var plan = TowLineSolver.Solve(new TowLineRequest(type, new float2(x, 200f), new float2(x, 200f + length * cos)), terrain);
                var lift = new TowLift(i + 1, plan);
                for (var c = 0; c < lift.CarrierCount; c += 3)
                {
                    lift.SetRidden(c, true);
                }

                var view = TowLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, root.transform, set, plan, lift, terrain);
                view.enabled = false; // driven and timed below
                lifts.Add(lift);
                views.Add(view);
            }

            // A camera over the bottom of the lines, looking up them: near carriers in LOD0, the rest in LOD1.
            var camera = new GameObject("Profiling camera").AddComponent<Camera>();
            _created.Add(camera.gameObject);
            camera.enabled = false;
            camera.fieldOfView = 50f;
            camera.farClipPlane = 6000f;
            var centre = views[9].transform.TransformPoint((Vector3)views[9].Plan.BaseWheel);
            camera.transform.position = centre + new Vector3(250f, 120f, -150f);
            camera.transform.LookAt(views[9].transform.TransformPoint((Vector3)views[9].Plan.TopWheel));
            var target = new RenderTexture(1920, 1080, 24);
            _created.Add(target);
            camera.targetTexture = target;
            yield return null;

            var step = new Stopwatch();
            var carriers = new Stopwatch();
            var renderWith = new Stopwatch();
            var renderWithout = new Stopwatch();
            var carrierCount = lifts.Sum(l => l.CarrierCount);
            var drawCalls = 0;
            var triangles = 0;
            for (var frame = -20; frame < Frames; frame++) // 20 warm-up frames
            {
                var timed = frame >= 0;
                if (timed)
                {
                    step.Start();
                }

                TowLiftSystem.Step(lifts, 0.1f);
                step.Stop();
                if (!timed)
                {
                    step.Reset();
                }

                // Render once without carriers and once with, so the camera's own cost for them is counted too.
                if (timed)
                {
                    renderWithout.Start();
                }

                camera.Render();
                renderWithout.Stop();

                if (timed)
                {
                    carriers.Start();
                }

                drawCalls = 0;
                triangles = 0;
                foreach (var view in views)
                {
                    view.DrawCarriers(camera.transform.position, 0.5f);
                    drawCalls += view.Carriers.DrawCalls;
                    triangles += view.Carriers.Triangles;
                }

                carriers.Stop();
                if (timed)
                {
                    renderWith.Start();
                }

                camera.Render();
                renderWith.Stop();
                if (!timed)
                {
                    carriers.Reset();
                    renderWith.Reset();
                    renderWithout.Reset();
                }

                yield return null;
            }

            var stepMs = step.Elapsed.TotalMilliseconds / Frames;
            var submitMs = carriers.Elapsed.TotalMilliseconds / Frames;
            var renderMs = math.max(0.0, (renderWith.Elapsed.TotalMilliseconds - renderWithout.Elapsed.TotalMilliseconds) / Frames);
            var carrierMs = submitMs + renderMs;
            var report = new StringBuilder();
            report.AppendLine($"Tow lift profile, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, {Frames} frames, editor play mode (Mono, {SystemInfo.processorType}, {SystemInfo.graphicsDeviceName})");
            report.AppendLine($"  20 lifts (10 T-bars x 1,500 m, 10 Button lifts x 500 m), {carrierCount} carriers, a third of the up side ridden");
            report.AppendLine($"  simulation step, all 20 lifts: {stepMs:0.000} ms (budget {StepBudgetMs} ms)");
            report.AppendLine($"  carriers placed and submitted: {submitMs:0.000} ms; camera render with minus without carriers: {renderMs:0.000} ms");
            report.AppendLine($"  carrier rendering total: {carrierMs:0.000} ms (budget {CarrierBudgetMs} ms); {drawCalls} instanced draw calls, {triangles:N0} triangles");
            var dir = Path.Combine(Application.dataPath, "..", "..", "Builds", "TestResults");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "tow_profile.txt"), report.ToString());
            Debug.Log("[TowProfile] " + report);

            camera.targetTexture = null;
            Assert.LessOrEqual(stepMs, StepBudgetMs, report.ToString());
            Assert.LessOrEqual(carrierMs, CarrierBudgetMs, report.ToString());
        }
    }
}
#endif
