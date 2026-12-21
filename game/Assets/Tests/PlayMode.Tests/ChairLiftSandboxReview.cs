#if UNITY_EDITOR
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Presentation.Lifts.Chair;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Chair;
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
    /// Chair tasks 6.2 and 6.3 in ChairLiftSandbox.unity: the three lifts with stations, towers, cable and chairs;
    /// the 2,000 m Quad within 180,000 triangles at full detail (detailed models, game-art-detail-chair-lifts 6.2); the chairs of all three lifts within the 2 ms carrier
    /// budget; the dev panel driven by mouse and by touch. Writes the profile to art/blender/lifts/chair/
    /// sandbox_profile.txt and review renders from the game camera distances to art/blender/lifts/chair/sandbox_*.png.
    /// </summary>
    public sealed class ChairLiftSandboxReview : MogulUiFixture
    {
        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/ChairLiftSandbox.unity";
        public const int QuadTriangleCap = 180000;   // game-art-detail-chair-lifts spec: detailed models
        public const float ChairBudgetMs = 2f;
        private const int Frames = 120;

        private static readonly string ArtFolder = Path.Combine(Application.dataPath, "..", "..", "art", "blender", "lifts", "chair");

        [UnityTearDown]
        public IEnumerator Leave() => LeaveToEmptyScene();

        private static ChairLiftSandbox Sandbox => Object.FindAnyObjectByType<ChairLiftSandbox>();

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

        /// <summary>A world point on the ground of a line, <paramref name="t"/> of the way from base to top.</summary>
        private static Vector3 OnLine(ChairLift lift, float t, float above = 0f)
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

        [UnityTest]
        public IEnumerator ThreeLifts_Run_WithinTheirBudgets_AndThePanelWorksByMouseAndTouch()
        {
            Boot();
            yield return LoadMainMenu();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return WaitFor(() => Sandbox != null && Sandbox.IsBuilt && Sandbox.Panel != null && FreeCamera != null, "the chairlift sandbox");
            yield return null;

            var sandbox = Sandbox;
            Assert.AreEqual(3, sandbox.Lifts.Count);
            var session = SimulationRunner.Current.Session;
            Assert.AreEqual(3, session.Lifts.ChairLifts.Count, "registered with the session");
            Assert.Greater(sandbox.ClearedTrees, 0, "the lift corridors are cleared of trees");
            foreach (var view in sandbox.Views)
            {
                Assert.IsNotNull(view.BaseStation);
                Assert.IsNotNull(view.TopStation);
                Assert.Greater(view.TowerMeshes.Length, 0, "towers");
                Assert.IsTrue(view.Cable.enabled, "cable");
                Assert.Greater(view.Lift.ChairCount, 20, "chairs");
            }

            // The 2,000 m Quad at full detail.
            var quad = sandbox.Views.Single(v => v.Lift.Type.Id == ChairLiftCatalogue.QuadId);
            int StationTris(GameObject station) => station.GetComponentsInChildren<MeshFilter>()
                .Where(f => !f.name.EndsWith("LOD1")).Sum(f => Tris(f.sharedMesh));
            var kit = sandbox.Info.Get(ChairLiftCatalogue.QuadId);
            var stations = StationTris(quad.BaseStation) + StationTris(quad.TopStation);
            var towers = Tris(quad.TowerMeshes[0]);
            var cable = Tris(quad.Cable.GetComponent<MeshFilter>().sharedMesh);
            var chairs = quad.Lift.ChairCount * Mathf.Max(Tris(kit.ChairBarUp[0]), Tris(kit.ChairBarDown[0]));
            var quadTotal = stations + towers + cable + chairs;

            // The panel by mouse and by touch.
            var panel = sandbox.Panel;
            foreach (var button in panel.Query<Button>().ToList())
            {
                Assert.GreaterOrEqual(button.worldBound.height, 44f, button.name);
                Assert.GreaterOrEqual(button.worldBound.width, 44f, button.name);
            }

            Button B(string name) => panel.Q<Button>(name);
            var lift = sandbox.SelectedLift;
            Click(B(ChairLiftSandbox.StopName));
            Assert.IsFalse(lift.State.Running, "Stop by mouse");
            Click(B(ChairLiftSandbox.StartName), touch: true);
            Assert.IsTrue(lift.State.Running, "Start by touch");
            var speed = lift.State.TargetSpeed;
            Click(B(ChairLiftSandbox.SlowerName), touch: true);
            Assert.AreEqual(speed - ChairLiftSandbox.SpeedStep, lift.State.TargetSpeed, 1e-4f, "Speed − by touch");
            Click(B(ChairLiftSandbox.FasterName));
            Assert.AreEqual(speed, lift.State.TargetSpeed, 1e-4f, "Speed + by mouse");
            Click(B(ChairLiftSandbox.LiftName), touch: true);
            Assert.AreEqual(1, sandbox.Selected, "next lift by touch");

            // Seat riders on every lift for a while (touch), so the review shows bars down.
            SimulationRunner.Current.GameSpeed = 4f;
            for (var round = 0; round < 3 * 8; round++)
            {
                if (round % 8 == 0 && round > 0)
                {
                    Click(B(ChairLiftSandbox.LiftName), touch: true);
                }

                var before = sandbox.SelectedLift.ChairCount == 0 ? 0 : Enumerable.Range(0, sandbox.SelectedLift.ChairCount).Sum(i => sandbox.SelectedLift.RidersOn(i));
                Click(B(ChairLiftSandbox.SeatName), touch: round % 2 == 0);
                var after = Enumerable.Range(0, sandbox.SelectedLift.ChairCount).Sum(i => sandbox.SelectedLift.RidersOn(i));
                Assert.Greater(after, before, "Seat riders on next chair");
                yield return new WaitForSeconds(0.5f);
            }

            yield return new WaitForSeconds(2f);
            Assert.IsTrue(sandbox.Lifts.All(l => l.State.CableOffset > 1.0), "all three cables moved");

            // Chair cost: placing and submitting the chairs of all three lifts, plus the camera's render of them.
            yield return LookAt(OnLine(quad.Lift, 0.1f), 420f, quad.Lift.Line.Frame.YawDegrees + 60f, 32f);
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
                view.enabled = false; // timed here instead of in LateUpdate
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
            report.AppendLine($"Chairlift sandbox profile, {Frames} frames, editor play mode (Mono, {SystemInfo.processorType}, {SystemInfo.graphicsDeviceName}), quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            foreach (var view in sandbox.Views)
            {
                var f = view.Lift.Figures;
                report.AppendLine($"  {view.Lift.Type.DisplayName}: {f.Length:0} m, {f.Towers} towers, {view.Lift.ChairCount} chairs, {f.Capacity:0} p/h, ride {f.RideTimeSeconds / 60f:0.0} min");
            }

            report.AppendLine($"  trees cleared from the three corridors: {sandbox.ClearedTrees}");
            report.AppendLine($"  Quad at full detail: stations {stations:N0} + towers {towers:N0} + cable {cable:N0} + chairs {chairs:N0} = {quadTotal:N0} triangles (cap {QuadTriangleCap:N0})");
            report.AppendLine($"  chairs placed (Burst job) and submitted: {submitMs:0.000} ms; camera render with minus without chairs: {renderMs:0.000} ms");
            report.AppendLine($"  chair rendering total: {chairMs:0.000} ms (budget {ChairBudgetMs} ms); {drawCalls} instanced draw calls, {triangles:N0} chair triangles");
            report.AppendLine($"  camera render of the line view with the chairs (frame proxy): {renderWith.Elapsed.TotalMilliseconds / Frames:0.000} ms");
            File.WriteAllText(Path.Combine(ArtFolder, "sandbox_profile.txt"), report.ToString());
            Debug.Log("[ChairSandbox] " + report);
            Assert.LessOrEqual(quadTotal, QuadTriangleCap, report.ToString());
            Assert.LessOrEqual(chairMs, ChairBudgetMs, report.ToString());

            // Review renders (task 6.3) from the game camera distances.
            var triple = sandbox.Views.Single(v => v.Lift.Type.Id == ChairLiftCatalogue.TripleId);
            var dbl = sandbox.Views.Single(v => v.Lift.Type.Id == ChairLiftCatalogue.DoubleId);
            var yaw = quad.Lift.Line.Frame.YawDegrees;
            yield return LookAt(Vector3.Lerp(OnLine(quad.Lift, 0.5f), OnLine(triple.Lift, 0.5f), 0.5f), 1500f, yaw + 80f, 40f);
            Capture("sandbox_overview.png");
            yield return LookAt(OnLine(quad.Lift, 0f, 3f), 80f, yaw + 215f, 40f);
            Capture("sandbox_quad_base.png");
            yield return LookAt(OnLine(quad.Lift, 1f, 3f), 80f, yaw + 200f, 42f);
            Capture("sandbox_quad_top.png");
            yield return LookAt(OnLine(triple.Lift, 0f, 3f), 80f, triple.Lift.Line.Frame.YawDegrees + 215f, 40f);
            Capture("sandbox_triple_base.png");
            yield return LookAt(OnLine(dbl.Lift, 0f, 3f), 80f, dbl.Lift.Line.Frame.YawDegrees + 215f, 40f);
            Capture("sandbox_double_base.png");
            var compression = triple.Lift.Line.Towers.Select((t, i) => (t, i)).First(x => x.t.Head == ChairTowerHead.Compression).i;
            yield return LookAt(triple.TowerHead(compression) + triple.transform.position, 70f, triple.Lift.Line.Frame.YawDegrees + 100f, 15f);
            Capture("sandbox_triple_compression_tower.png");
            yield return LookAt(OnLine(quad.Lift, 0.15f, 10f), 140f, yaw + 100f, 25f);
            Capture("sandbox_quad_line_chairs.png");
            yield return LookAt(OnLine(dbl.Lift, 0.2f, 10f), 350f, dbl.Lift.Line.Frame.YawDegrees + 90f, 30f);
            Capture("sandbox_double_from_350m.png");
        }
    }
}
#endif
