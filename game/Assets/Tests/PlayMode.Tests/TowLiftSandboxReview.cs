#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Tools.Dev;
using Mogul.Tools.Lifts;
using Mogul.UI.Build;
using Mogul.UI.Game;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Tow lifts task 7.1, the review run in TowLiftSandbox.unity: a T-bar and a Button lift built by taps alone
    /// (build menu, type card, tap the base, Confirm, move the free camera up the hill, tap the top, Confirm),
    /// running with heavy snowfall on. Saves review renders to art/blender/lifts/tow/sandbox_*.png.
    /// </summary>
    public sealed class TowLiftSandboxReview : MogulUiFixture
    {
        public const string ScenePath = "Assets/Mogul/Content/Scenes/Dev/TowLiftSandbox.unity";

        [UnityTearDown]
        public IEnumerator Leave() => LeaveToEmptyScene();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static TowLiftBuildTool Tool => Object.FindAnyObjectByType<TowLiftBuildTool>();

        private static DevFreeCamera FreeCamera => Object.FindAnyObjectByType<DevFreeCamera>();

        private static GameSession Session => SimulationRunner.Current.Session;

        private static Vector2 ScreenOf(float2 at)
        {
            var ground = new Vector3(at.x, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(Session.TowTerrain.AltitudeAt(at.x, at.y)), at.y);
            return Camera.main.WorldToScreenPoint(ground);
        }

        /// <summary>Moves the free camera to look at a spot (as the player pans up the hill) and lets it settle.</summary>
        private static IEnumerator LookAt(float2 at, float distance = 260f, float yaw = 20f, float pitch = 38f)
        {
            var camera = FreeCamera;
            camera.Focus = new Vector3(at.x, 0f, at.y);
            camera.Distance = distance;
            camera.Yaw = yaw;
            camera.Pitch = pitch;
            camera.Apply();
            yield return null;
        }

        private IEnumerator BuildByTaps(TowLiftType type, float2 basePosition, float2 top)
        {
            var menu = Hud.BuildMenu;
            // Each tap waits until its target is shown and laid out: the build group comes back when the previous
            // lift's tool ends, and a tap on it before its first layout pass (zero bounds) does not click.
            yield return WaitFor(() => menu.BuildButtonVisible && menu.BuildButton.worldBound.width > 0f, "the Build button");
            Click(menu.BuildButton, touch: true);
            var tile = menu.TileOf(BuildCategory.Lifts);
            yield return WaitFor(() => menu.IsOpen && tile.worldBound.width > 0f, "the build row");
            Click(tile, touch: true);
            yield return WaitFor(() => Tool.IsActive && Tool.Picker != null, "the lift tool");
            Click(Tool.Picker.CardOf(type), touch: true);
            yield return null;

            yield return LookAt(basePosition);
            Tool.TapScreen(ScreenOf(basePosition));
            Assert.IsTrue(Tool.StepBar.IsValid, Tool.StepBar.Reason);
            Click(Tool.StepBar.ConfirmButton, touch: true);
            Assert.AreEqual(TowLiftToolState.PlaceTop, Tool.State);

            yield return LookAt(top); // up the hill
            Tool.TapScreen(ScreenOf(top));
            yield return null;
            Assert.IsTrue(Tool.StepBar.IsValid, Tool.StepBar.Reason);
            Capture($"sandbox_{TowLiftTypePickerKey(type)}_preview.png");
            Click(Tool.StepBar.ConfirmButton, touch: true);
            Assert.IsFalse(Tool.IsActive);
            yield return null;
        }

        private static string TowLiftTypePickerKey(in TowLiftType type) => type.Id == TowLiftCatalogue.ButtonId ? "button" : "tbar";

        private static void Capture(string file)
        {
            var camera = Camera.main;
            var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            // Instanced draws (carriers, trees) are queued in LateUpdate; this runs before it, so queue them here.
            foreach (var view in Object.FindObjectsByType<TowLiftView>(FindObjectsSortMode.None))
            {
                view.DrawCarriers(camera.transform.position, SimulationRunner.Current.Alpha);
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
            File.WriteAllBytes(Path.Combine(Application.dataPath, "..", "..", "art", "blender", "lifts", "tow", file), texture.EncodeToPNG());
            Object.Destroy(texture);
            Object.Destroy(target);
        }

        [UnityTest]
        public IEnumerator BuildAButtonLiftAndATBar_ByTapsAlone_AndWatchThemRun()
        {
            Boot();
            yield return LoadMainMenu();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return WaitFor(() => Hud != null && Hud.BuildMenu != null && SimulationRunner.Current != null && SimulationRunner.Current.Session != null
                                       && Tool != null && FreeCamera != null, "the sandbox");
            yield return null;
            yield return null;

            // Inside the lift opening hours (game-play-lift-opening-hours): the sandbox starts at 08:00, before 08:30.
            Session.Calendar.Set(Mogul.Simulation.Visitors.VisitorSystem.At(
                Mogul.Simulation.Visitors.VisitorSystem.DayOf(Session.Calendar.GameSeconds), 10.0));

            // The T-bar through the forest above (300, 300).
            var tbarBase = new float2(300f, 300f);
            var tbarTop = new float2(300f, 720f);
            yield return BuildByTaps(TowLiftCatalogue.TBar, tbarBase, tbarTop);

            // A Button lift on a nearby slope that is valid next to the T-bar.
            var terrain = Session.TowTerrain;
            float2 buttonBase = default, buttonTop = default;
            var found = false;
            for (var z = 250f; z < 1400f && !found; z += 30f)
            {
                for (var x = 380f; x < 1400f && !found; x += 30f)
                {
                    var b = new float2(x, z);
                    if (TowLineSolver.CheckBase(b, terrain, Session.Lifts).Count > 0)
                    {
                        continue;
                    }

                    var a = math.radians(Tool.UphillYaw(b));
                    var t = b + new float2(math.sin(a), math.cos(a)) * 260f;
                    if (Session.PlanTowLine(TowLiftCatalogue.Button, b, t).IsValid)
                    {
                        (buttonBase, buttonTop, found) = (b, t, true);
                    }
                }
            }

            Assert.IsTrue(found, "a valid Button lift line near the T-bar");
            yield return BuildByTaps(TowLiftCatalogue.Button, buttonBase, buttonTop);

            Assert.AreEqual(2, Session.Lifts.TowLifts.Count);
            Assert.IsTrue(Session.Lifts.TowLifts.All(l => l.State.Running));

            // Riders on every third carrier for the review, heavy snowfall, and let them run.
            foreach (var lift in Session.Lifts.TowLifts)
            {
                for (var i = 0; i < lift.CarrierCount; i += 3)
                {
                    lift.SetRidden(i, true);
                }
            }

            Click(Hud.SnowDebug.Toggle, touch: true);
            yield return null;
            var heavy = Hud.Root.Q<Button>(SnowDebugPanel.HeavyName);
            Click(heavy, touch: true);
            SimulationRunner.Current.Session.Speed.Select(Mogul.Simulation.Session.GameSpeed.Play); // games start paused (game-hud-time-controls)
            SimulationRunner.Current.GameSpeed = 4f;
            yield return new WaitForSeconds(3f);
            Assert.IsTrue(Session.Lifts.TowLifts.All(l => l.State.CableOffset > 1.0), "both cables moved");

            var tbar = Session.Lifts.TowLifts[0];
            var button = Session.Lifts.TowLifts[1];
            var mid = (tbarBase + buttonBase) * 0.5f;
            yield return LookAt(mid + new float2(0f, 200f), 900f, 10f, 35f);
            Capture("sandbox_overview.png");
            yield return LookAt(buttonBase + new float2(0f, 12f), 45f, 210f, 22f);
            Capture("sandbox_button_base.png");
            yield return LookAt(tbarBase + new float2(0f, 10f), 45f, 220f, 22f);
            Capture("sandbox_tbar_base.png");
            yield return LookAt(tbarTop - new float2(0f, 8f), 70f, 200f, 42f);
            Capture("sandbox_tbar_top.png");
            yield return LookAt(math.lerp(tbarBase, tbarTop, 0.4f), 110f, 100f, 38f);
            Capture("sandbox_tbar_line_riders.png");
            Debug.Log($"[TowSandbox] T-bar {tbar.Plan.Length:0} m from {tbarBase}, Button lift {button.Plan.Length:0} m from {buttonBase}");
        }
    }
}
#endif
