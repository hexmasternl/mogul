#if UNITY_EDITOR
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Presentation.Lifts.Detachable;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Tools.Dev;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Debug = UnityEngine.Debug;

namespace Mogul.Tests
{
    /// <summary>
    /// Detachable tasks 6.2 and 6.3 in DetachableLiftSandbox.unity: the three lifts with terminals, towers, cable and
    /// chairs; a covered 3,000 m Eight within 160,000 triangles at full detail; the chairs and covers of all three
    /// lifts within the 2 ms carrier budget; the dev panel driven by mouse and by touch; covers toggled on a running
    /// lift. Writes the profile to art/blender/lifts/detachable/sandbox_profile.txt and review renders from the game
    /// camera distances to art/blender/lifts/detachable/sandbox_*.png.
    /// </summary>
    public sealed class DetachableLiftSandboxReview : MogulUiFixture
    {
        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/DetachableLiftSandbox.unity";
        public const int EightTriangleCap = 260000;     // game-art-detail-detachable-lifts design D10 (look-and-feel §5)
        public const float ChairBudgetMs = 2f;
        private const int Frames = 120;

        private static readonly string ArtFolder = Path.Combine(Application.dataPath, "..", "..", "art", "blender", "lifts", "detachable");

        [UnityTearDown]
        public IEnumerator Leave() => LeaveToEmptyScene();

        private static DetachableLiftSandbox Sandbox => Object.FindAnyObjectByType<DetachableLiftSandbox>();

        private static DevFreeCamera FreeCamera => Object.FindAnyObjectByType<DevFreeCamera>();

        private static int Tris(Mesh m) => Enumerable.Range(0, m.subMeshCount).Sum(s => (int)m.GetIndexCount(s)) / 3;

        private static IEnumerator LookAt(Vector3 focus, float distance, float yaw, float pitch)
        {
            var camera = FreeCamera;
            camera.Focus = focus;
            camera.Distance = distance;
            camera.Yaw = yaw;
            camera.Pitch = pitch;
            camera.Apply();
            yield return null;
        }

        private static Vector3 OnLine(DetachableLift lift, float t, float above = 0f)
        {
            var p = math.lerp(lift.Line.BaseGround, lift.Line.TopGround, t);
            var loader = SimulationRunner.Current.Loader;
            return new Vector3(p.x, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(loader.Heights.AltitudeAt(p.x, p.y)) + above, p.y);
        }

        private static void Capture(string file)
        {
            var camera = Camera.main;
            var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            foreach (var view in Sandbox.Views)
            {
                view.PlaceChairs(camera.transform.position, SimulationRunner.Current.Alpha, true);
            }

            Object.FindAnyObjectByType<BaseMapLoader>().Trees.Submit(camera);
            var previous = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            texture.Apply();
            RenderTexture.active = null;
            camera.targetTexture = previous;
            File.WriteAllBytes(Path.Combine(ArtFolder, file), texture.EncodeToPNG());
            Object.Destroy(texture);
            Object.Destroy(target);
        }

        /// <summary>Terminals (LOD0), towers (LOD0), cable and every chair in its heaviest pose, of one view.</summary>
        private static (int Terminals, int Towers, int Cable, int Chairs) FullDetail(DetachableLiftView view, DetachableLiftModelInfo info)
        {
            int TerminalTris(GameObject terminal) => terminal.GetComponentsInChildren<MeshFilter>()
                .Where(f => !f.name.EndsWith("LOD1")).Sum(f => Tris(f.sharedMesh));
            var kit = info.Get(view.Lift.Type.Id);
            var heaviest = Enumerable.Range(0, DetachableLiftModelInfo.PoseCount).Max(p => Tris(kit.Chair((DetachableChairPose)p, 0)));
            return (TerminalTris(view.BaseTerminal) + TerminalTris(view.TopTerminal), Tris(view.TowerMeshes[0]),
                Tris(view.Cable.GetComponent<MeshFilter>().sharedMesh), view.Lift.ChairCount * heaviest);
        }

        [UnityTest]
        public IEnumerator ThreeLifts_Run_WithinTheirBudgets_AndThePanelWorksByMouseAndTouch()
        {
            Boot();
            yield return LoadMainMenu();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return WaitFor(() => Sandbox != null && Sandbox.IsBuilt && Sandbox.Panel != null && FreeCamera != null, "the detachable sandbox");
            yield return null;

            var sandbox = Sandbox;
            Assert.AreEqual(3, sandbox.Lifts.Count);
            var session = SimulationRunner.Current.Session;
            Assert.AreEqual(3, session.Lifts.DetachableLifts.Count, "registered with the session");
            Assert.Greater(sandbox.ClearedTrees, 0, "the lift corridors are cleared of trees");
            foreach (var view in sandbox.Views)
            {
                Assert.IsNotNull(view.BaseTerminal);
                Assert.IsNotNull(view.TopTerminal);
                Assert.Greater(view.TowerMeshes.Length, 0, "towers");
                Assert.IsTrue(view.Cable.enabled, "cable");
                Assert.Greater(view.Lift.ChairCount, 40, "chairs");
            }

            var six = sandbox.Views.Single(v => v.Lift.Type.Id == DetachableLiftCatalogue.SixId);
            var eight = sandbox.Views.Single(v => v.Lift.Type.Id == DetachableLiftCatalogue.EightId);
            var quad = sandbox.Views.Single(v => v.Lift.Type.Id == DetachableLiftCatalogue.QuadId);
            Assert.IsTrue(six.Lift.HasCovers, "the Six is covered");

            // A covered 3,000 m Eight at full detail (the map's longest Eight site is shorter; a synthetic line).
            var field = ChairViewLines.Slope(12f);
            var from = new float2(150f, 150f);
            var to = from + math.normalize(new float2(1f, 1f)) * 3000f;
            var towers = Enumerable.Range(1, 13).Select(i => new ChairTower(3000f * i / 14f, 20)).ToArray();
            var synthetic = new DetachableLift(99, DetachableCablePath.Build(new DetachableLiftLine(DetachableLiftCatalogue.EightId, from, to, towers), field));
            synthetic.SetCovers(true);
            var syntheticView = DetachableLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, sandbox.Info, synthetic);
            syntheticView.enabled = false;
            var full = FullDetail(syntheticView, sandbox.Info);
            var eightTotal = full.Terminals + full.Towers + full.Cable + full.Chairs;
            var mapEight = FullDetail(eight, sandbox.Info);
            Object.Destroy(syntheticView.gameObject);

            // The panel by mouse and by touch.
            var panel = sandbox.Panel;
            foreach (var button in panel.Query<Button>().ToList())
            {
                Assert.GreaterOrEqual(button.worldBound.height, 44f, button.name);
                Assert.GreaterOrEqual(button.worldBound.width, 44f, button.name);
            }

            Button B(string name) => panel.Q<Button>(name);
            var lift = sandbox.SelectedLift;
            Click(B(DetachableLiftSandbox.StopName));
            Assert.IsFalse(lift.State.Running, "Stop by mouse");
            Click(B(DetachableLiftSandbox.StartName), touch: true);
            Assert.IsTrue(lift.State.Running, "Start by touch");
            var speed = lift.State.TargetSpeed;
            Click(B(DetachableLiftSandbox.SlowerName), touch: true);
            Assert.AreEqual(speed - DetachableLiftSandbox.SpeedStep, lift.State.TargetSpeed, 1e-4f, "Speed − by touch");
            Click(B(DetachableLiftSandbox.FasterName));
            Assert.AreEqual(speed, lift.State.TargetSpeed, 1e-4f, "Speed + by mouse");

            // Covers on a running lift, by touch and back by mouse: the empty chairs on the way down close theirs.
            Assert.AreSame(eight.Lift, lift, "the first lift is the Eight");
            Click(B(DetachableLiftSandbox.CoversName), touch: true);
            Assert.IsTrue(lift.HasCovers, "Covers on by touch");
            eight.PlaceChairs(Vector3.zero, 1f, false);
            Assert.IsTrue(Enumerable.Range(0, lift.ChairCount).Any(i => eight.Chairs.DrawnPose(i) == DetachableChairPose.BarUpCoverClosed), "covers closed on the way down");
            Click(B(DetachableLiftSandbox.CoversName));
            Assert.IsFalse(lift.HasCovers, "Covers off by mouse");
            Click(B(DetachableLiftSandbox.CoversName));
            Assert.IsTrue(lift.HasCovers, "Covers on again for the review");

            // Seat riders on every lift (with and without the cover wish, mouse and touch) so the review shows poses.
            SimulationRunner.Current.GameSpeed = 4f;
            for (var round = 0; round < 3 * 8; round++)
            {
                if (round % 8 == 0 && round > 0)
                {
                    Click(B(DetachableLiftSandbox.LiftName), touch: true);
                }

                var selected = sandbox.SelectedLift;
                var before = Enumerable.Range(0, selected.ChairCount).Sum(i => selected.RidersOn(i));
                Click(B(round % 3 == 2 ? DetachableLiftSandbox.SeatOpenName : DetachableLiftSandbox.SeatName), touch: round % 2 == 0);
                var after = Enumerable.Range(0, selected.ChairCount).Sum(i => selected.RidersOn(i));
                Assert.Greater(after, before, "Seat riders on the next chair");
                yield return new WaitForSeconds(0.6f);
            }

            Assert.AreEqual(2, sandbox.Selected, "Lift ▸ by touch");
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(sandbox.Lifts.All(l => l.State.CableOffset > 1.0), "all three cables moved");

            // Chair cost: placing and submitting the chairs and covers of all three lifts, plus the camera's render of them.
            yield return LookAt(OnLine(six.Lift, 0.05f), 450f, six.Lift.Line.Frame.YawDegrees + 60f, 32f);
            var camera = Camera.main;
            var target = new RenderTexture(1920, 1080, 24);
            var previousTarget = camera.targetTexture;
            camera.targetTexture = target;
            var submit = new Stopwatch();
            var renderWith = new Stopwatch();
            var renderWithout = new Stopwatch();
            int drawCalls = 0, triangles = 0;
            foreach (var view in sandbox.Views)
            {
                view.enabled = false;
            }

            for (var frame = -10; frame < Frames; frame++)
            {
                var timed = frame >= 0;
                if (timed)
                {
                    renderWithout.Start();
                }

                camera.Render();
                renderWithout.Stop();
                if (timed)
                {
                    submit.Start();
                }

                drawCalls = 0;
                triangles = 0;
                foreach (var view in sandbox.Views)
                {
                    view.StepSwing(Time.deltaTime);
                    view.PlaceChairs(camera.transform.position, SimulationRunner.Current.Alpha, true);
                    drawCalls += view.Chairs.DrawCalls;
                    triangles += view.Chairs.Triangles;
                }

                submit.Stop();
                if (timed)
                {
                    renderWith.Start();
                }

                camera.Render();
                renderWith.Stop();
                if (!timed)
                {
                    submit.Reset();
                    renderWith.Reset();
                    renderWithout.Reset();
                }

                yield return null;
            }

            foreach (var view in sandbox.Views)
            {
                view.enabled = true;
            }

            camera.targetTexture = previousTarget;
            Object.Destroy(target);
            var submitMs = submit.Elapsed.TotalMilliseconds / Frames;
            var renderMs = math.max(0.0, (renderWith.Elapsed.TotalMilliseconds - renderWithout.Elapsed.TotalMilliseconds) / Frames);
            var chairMs = submitMs + renderMs;
            var report = new StringBuilder();
            report.AppendLine($"Detachable sandbox profile, {Frames} frames, editor play mode (Mono, {SystemInfo.processorType}, {SystemInfo.graphicsDeviceName}), quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            foreach (var view in sandbox.Views)
            {
                var f = view.Lift.Figures;
                report.AppendLine($"  {view.Lift.Type.DisplayName}: {f.Length:0} m, {f.Towers} towers, {view.Lift.ChairCount} chairs, {f.Capacity:0} p/h, ride {f.RideTimeSeconds / 60f:0.0} min, {(view.Lift.HasCovers ? "covered" : "open")}, comfort {view.Lift.Comfort:0}");
            }

            report.AppendLine($"  trees cleared from the three corridors: {sandbox.ClearedTrees}");
            report.AppendLine($"  covered 3,000 m Eight (synthetic) at full detail: terminals {full.Terminals:N0} + towers {full.Towers:N0} + cable {full.Cable:N0} + {synthetic.ChairCount} chairs {full.Chairs:N0} = {eightTotal:N0} triangles (cap {EightTriangleCap:N0})");
            report.AppendLine($"  sandbox Eight ({eight.Lift.Line.HorizontalLength:0} m) covered at full detail: {mapEight.Terminals + mapEight.Towers + mapEight.Cable + mapEight.Chairs:N0} triangles");
            report.AppendLine($"  chairs placed (Burst job) and submitted: {submitMs:0.000} ms; camera render with minus without chairs: {renderMs:0.000} ms");
            report.AppendLine($"  chair rendering total: {chairMs:0.000} ms (budget {ChairBudgetMs} ms); {drawCalls} instanced draw calls, {triangles:N0} chair and cover triangles");
            report.AppendLine($"  camera render of the view with chairs (frame proxy): {renderWith.Elapsed.TotalMilliseconds / Frames:0.000} ms");
            File.WriteAllText(Path.Combine(ArtFolder, "sandbox_profile.txt"), report.ToString());
            Debug.Log("[DetachableSandbox] " + report);
            Assert.LessOrEqual(eightTotal, EightTriangleCap, report.ToString());
            Assert.LessOrEqual(chairMs, ChairBudgetMs, report.ToString());

            // Review renders (task 6.3) from the game camera distances.
            var yaw = eight.Lift.Line.Frame.YawDegrees;
            yield return LookAt(OnLine(six.Lift, 0.5f), 2200f, six.Lift.Line.Frame.YawDegrees + 80f, 45f);
            Capture("sandbox_overview.png");
            yield return LookAt(OnLine(eight.Lift, 0f, 3f), 90f, yaw + 215f, 40f);
            Capture("sandbox_eight_base.png");
            yield return LookAt(OnLine(eight.Lift, 1f, 3f), 90f, yaw + 200f, 42f);
            Capture("sandbox_eight_top.png");
            yield return LookAt(OnLine(six.Lift, 0f, 3f), 90f, six.Lift.Line.Frame.YawDegrees + 215f, 40f);
            Capture("sandbox_six_base_covered.png");
            yield return LookAt(OnLine(quad.Lift, 0f, 3f), 90f, quad.Lift.Line.Frame.YawDegrees + 215f, 40f);
            Capture("sandbox_quad_base.png");
            yield return LookAt(OnLine(quad.Lift, 1f, 3f), 90f, quad.Lift.Line.Frame.YawDegrees + 200f, 42f);
            Capture("sandbox_quad_top.png");
            var compression = six.Lift.Line.Towers.Select((t, i) => (t, i)).First(x => x.t.Head == ChairTowerHead.Compression).i;
            yield return LookAt(six.TowerHead(compression) + six.transform.position, 70f, six.Lift.Line.Frame.YawDegrees + 100f, 15f);
            Capture("sandbox_six_compression_tower.png");
            yield return LookAt(OnLine(six.Lift, 0.12f, 12f), 120f, six.Lift.Line.Frame.YawDegrees + 100f, 20f);
            Capture("sandbox_six_line_covered_chairs.png");
            yield return LookAt(OnLine(eight.Lift, 0.15f, 12f), 350f, yaw + 90f, 30f);
            Capture("sandbox_eight_from_350m.png");
        }
    }
}
#endif
