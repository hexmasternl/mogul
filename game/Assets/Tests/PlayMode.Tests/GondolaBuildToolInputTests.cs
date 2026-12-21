using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Lifts.Gondola;
using Mogul.Presentation.Viewing;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Session;
using Mogul.Tools.Lifts;
using Mogul.UI.Build;
using Mogul.UI.Build.TowLift;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// Touch and keyboard input of the gondola build tool in the Game scene (game-play-gondola-lift task 4.4): a Gondola 8
    /// with a mid-station is built on the base map with simulated touch only (taps on the terrain and the buttons, a
    /// drag of the base station preview), with Enter confirming step 1 and a tower and Escape going Back in steps 2 and 3.
    /// </summary>
    public sealed class GondolaBuildToolInputTests : MogulUiFixture
    {
        private InputTestFixture _input;
        private Touchscreen _touch;
        private Keyboard _keyboard;

        [UnityTearDown]
        public IEnumerator LeaveTheGame()
        {
            _input?.TearDown();
            _input = null;
            yield return LeaveToEmptyScene();
        }

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static TowLiftBuildTool Tool => Object.FindAnyObjectByType<TowLiftBuildTool>();

        private static GondolaBuildTool Gondola => Tool.Gondola;

        private static GameSession Session => SimulationRunner.Current.Session;

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"), touch: true);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && Hud != null && Hud.BuildMenu != null && SimulationRunner.Current != null, "Game scene with the HUD");
            yield return null;
            yield return null;
        }

        /// <summary>The world point on the terrain collider above a map position.</summary>
        private static Vector3 Ground(float2 at)
        {
            var top = new Vector3(at.x, 10000f, at.y);
            foreach (var hit in Physics.RaycastAll(top, Vector3.down, 20000f))
            {
                if (hit.collider is TerrainCollider)
                {
                    return hit.point;
                }
            }

            return new Vector3(at.x, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(Session.TowTerrain.AltitudeAt(at.x, at.y)), at.y);
        }

        /// <summary>Points the camera at a map position from above and up the slope, and returns its screen point.</summary>
        private static Vector2 Look(float2 at)
        {
            var camera = Tool.Camera;
            var ground = Ground(at);
            camera.transform.position = ground + new Vector3(0f, 250f, -180f);
            camera.transform.LookAt(ground);
            return camera.WorldToScreenPoint(ground);
        }

        private IEnumerator Tap(Vector2 screen)
        {
            _input.BeginTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
            _input.EndTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
        }

        private IEnumerator Drag(Vector2 from, Vector2 to, int steps = 8)
        {
            _input.BeginTouch(1, from, queueEventOnly: true, screen: _touch);
            yield return null;
            for (var i = 1; i <= steps; i++)
            {
                _input.MoveTouch(1, Vector2.Lerp(from, to, i / (float)steps), queueEventOnly: true, screen: _touch);
                yield return null;
            }

            _input.EndTouch(1, to, queueEventOnly: true, screen: _touch);
            yield return null;
        }

        /// <summary>Touch-ready hit targets: every tool button is at least 44 by 44 panel pixels as laid out.</summary>
        private static void AssertHitTargets(params UnityEngine.UIElements.Button[] buttons)
        {
            foreach (var button in buttons)
            {
                var size = button.layout.size;
                Assert.GreaterOrEqual(size.x + 0.5f, 44f, $"{button.name} width {size}"); // half a pixel of layout snapping, as the other input tests
                Assert.GreaterOrEqual(size.y + 0.5f, 44f, $"{button.name} height {size}");
            }
        }

        private IEnumerator Key(KeyControl key)
        {
            _input.Press(key, queueEventOnly: true);
            yield return null;
            _input.Release(key, queueEventOnly: true);
            yield return null;
        }

        /// <summary>
        /// A Gondola 8 line with a mid-station halfway that this session accepts once Fill in towers has placed its
        /// towers, and whose base passes facing one of the rotate control's steps from <paramref name="facing0"/>.
        /// </summary>
        private static (float2 Base, float2 Top, float Mid, List<float> Towers, int Turns) FindLine(float facing0)
        {
            var type = GondolaLiftCatalogue.Gondola8;
            var terrain = Session.TowTerrain;
            var site = Session.GondolaSite();
            var size = terrain.Size;
            var tried = 0;
            foreach (var length in new[] { 1600f, 1400f, 1800f, 1200f })
            {
                for (var z = 150f; z < size.y - 150f; z += 60f)
                {
                    for (var x = 150f; x < size.x - 150f; x += 60f)
                    {
                        var b = new float2(x, z);
                        if (terrain.SteepnessAt(b.x, b.y, 16f) > 8f)
                        {
                            continue;
                        }

                        var uphill = math.radians(Tool.UphillYaw(b));
                        var t = b + new float2(math.sin(uphill), math.cos(uphill)) * length;
                        if (math.any(t < 150f) || math.any(t > size - 150f))
                        {
                            continue;
                        }

                        var average = math.degrees(math.atan2(terrain.AltitudeAt(t.x, t.y) - terrain.AltitudeAt(b.x, b.y), length));
                        var m = math.lerp(b, t, 0.5f);
                        if (average < 6f || average > 28f || terrain.SteepnessAt(t.x, t.y, 16f) > 8f || terrain.SteepnessAt(m.x, m.y, 16f) > 8f)
                        {
                            continue;
                        }

                        var yaw = math.degrees(math.atan2(t.x - b.x, t.y - b.y));
                        var turns = ((int)math.round((yaw - facing0) / GondolaBuildTool.RotateStep) % 24 + 24) % 24;
                        if (GondolaLineChecker.CheckBase(type, b, facing0 + turns * GondolaBuildTool.RotateStep, terrain, site).Count > 0)
                        {
                            continue;
                        }

                        if (++tried > 250)
                        {
                            Assert.Inconclusive("no gondola site found on the base map");
                        }

                        var mid = length * 0.5f;
                        var towers = GondolaLineChecker.FillInTowers(type, b, t, mid, new List<float>(), terrain, site);
                        if (towers == null || towers.Count < 2 || !towers.Any(a => a < mid) || !towers.Any(a => a > mid))
                        {
                            continue;
                        }

                        if (Session.PlanGondolaLine(type, b, t, mid, towers).IsValid)
                        {
                            return (b, t, mid, towers.OrderBy(a => a).ToList(), turns);
                        }
                    }
                }
            }

            Assert.Inconclusive("no gondola site found on the base map");
            return default;
        }

        [UnityTest]
        public IEnumerator GondolaWithAMidStation_IsBuiltByTouch_AndTheKeyboardSubmitsAndGoesBack()
        {
            _input = new InputTestFixture();
            _input.Setup();
            _touch = InputSystem.AddDevice<Touchscreen>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return NewGame();
            Session.InPlayArea = _ => true; // the whole map, so the search can use any site
            foreach (var behaviour in Object.FindObjectsByType<CameraRig>(FindObjectsSortMode.None))
            {
                behaviour.enabled = false; // the test aims the camera itself
            }

            foreach (var behaviour in Object.FindObjectsByType<CameraInput>(FindObjectsSortMode.None))
            {
                behaviour.enabled = false;
            }

            foreach (var behaviour in Tool.Camera.GetComponents<Behaviour>())
            {
                if (behaviour.GetType().Name == "CinemachineBrain")
                {
                    behaviour.enabled = false; // it would move the camera back to the rig's virtual camera
                }
            }

            Session.Ledger.Set(200_000_000); // a gondola costs more than the starting balance

            // The type choice and the gondola card, by touch.
            var menu = Hud.BuildMenu;
            Click(menu.BuildButton, touch: true);
            yield return null;
            Click(menu.TileOf(BuildCategory.Lifts), touch: true);
            yield return null;
            Session.DebugInvent(GondolaLiftCatalogue.ResearchId); // the gondola needs research
            var gondolaCard = Tool.Picker.CardOf(GondolaLiftCatalogue.Gondola8);
            UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.ScrollView>(Tool.Picker.Root, "tow-picker-scroll").ScrollTo(gondolaCard); // 13 cards: the gondola may sit below the fold
            yield return null;
            yield return null;
            Click(gondolaCard, touch: true);
            yield return null;
            Assert.AreEqual(TowLiftToolState.Gondola, Tool.State);
            Assert.AreEqual(GondolaToolState.PlaceBase, Gondola.State);

            var (b, t, mid, towers, turns) = FindLine(Gondola.FacingDegrees);
            var frame = new float2(t - b);
            var dir = math.normalize(frame);

            // Step 1: a tap beside the spot, then a drag of the preview onto it; the rotate control by touch.
            var beside = b + new float2(dir.y, -dir.x) * 25f;
            var besideScreen = Look(beside);
            yield return Tap(besideScreen);
            Assert.Less(math.distance(Gondola.BasePosition, beside), 0.5f, "a tap moves the base station preview");
            var target = Tool.Camera.WorldToScreenPoint(Ground(b));
            yield return Drag(besideScreen, target);
            Assert.Less(math.distance(Gondola.BasePosition, b), 0.5f, "a drag moves it");
            yield return null;
            AssertHitTargets(Gondola.RotateButton, Gondola.StepBar.ConfirmButton);
            for (var i = 0; i < turns; i++)
            {
                Click(Gondola.RotateButton, touch: true);
            }

            Assert.IsEmpty(Gondola.BaseIssues, string.Join(", ", Gondola.BaseIssues));
            yield return Key(_keyboard.enterKey);
            Assert.AreEqual(GondolaToolState.PlaceTowers, Gondola.State, "Enter confirms step 1");

            // Escape in step 2 goes back to step 1; Enter again.
            yield return Key(_keyboard.escapeKey);
            Assert.AreEqual(GondolaToolState.PlaceBase, Gondola.State, "Escape in step 2 goes back");
            Assert.AreEqual(TowLiftToolState.Gondola, Tool.State, "the tool stays");
            yield return Key(_keyboard.enterKey);
            Assert.AreEqual(GondolaToolState.PlaceTowers, Gondola.State);

            // Step 2: towers by tap and Confirm tower (one by Enter), the mid-station by tap and Mid-station here.
            AssertHitTargets(Gondola.ConfirmTowerButton, Gondola.UndoTowerButton, Gondola.MidStationButton, Gondola.NextButton);
            yield return null;
            var confirmed = 0;
            foreach (var along in towers.Where(a => a < mid))
            {
                yield return Tap(Look(b + dir * along));
                Assert.IsEmpty(Gondola.PreviewIssues, $"tower at {along:0} m: {string.Join(", ", Gondola.PreviewIssues)}");
                if (confirmed == 0)
                {
                    yield return Key(_keyboard.enterKey);
                }
                else
                {
                    Click(Gondola.ConfirmTowerButton, touch: true);
                }

                Assert.AreEqual(++confirmed, Gondola.Towers.Count, "Confirm tower");
            }

            yield return Tap(Look(b + dir * mid));
            Click(Gondola.MidStationButton, touch: true);
            Assert.IsTrue(Gondola.HasMidStation, $"Mid-station here: {Gondola.StepBar.Reason}");
            Assert.AreEqual(mid, Gondola.MidAlong, 1f);
            foreach (var along in towers.Where(a => a > mid))
            {
                yield return Tap(Look(b + dir * along));
                Assert.IsEmpty(Gondola.PreviewIssues, $"tower at {along:0} m: {string.Join(", ", Gondola.PreviewIssues)}");
                Click(Gondola.ConfirmTowerButton, touch: true);
            }

            Assert.AreEqual(towers.Count, Gondola.Towers.Count);
            yield return null;
            Click(Gondola.NextButton, touch: true);
            Assert.AreEqual(GondolaToolState.PlaceEnd, Gondola.State, "Next: end station");

            // Step 3: Escape goes back to step 2 keeping the towers and the mid-station.
            yield return Key(_keyboard.escapeKey);
            Assert.AreEqual(GondolaToolState.PlaceTowers, Gondola.State, "Escape in step 3 goes back");
            Assert.AreEqual(towers.Count, Gondola.Towers.Count, "towers kept");
            Assert.IsTrue(Gondola.HasMidStation, "mid-station kept");
            yield return null;
            Click(Gondola.NextButton, touch: true);
            Assert.AreEqual(GondolaToolState.PlaceEnd, Gondola.State);

            // The end station by tap; Fill in towers if a span needs it; Confirm by tap builds the gondola.
            yield return Tap(Look(t));
            Assert.Less(math.distance(Gondola.EndPosition, t), 6f, "the end station on the line at the tap");
            if (Gondola.FillInButton.enabledSelf)
            {
                Click(Gondola.FillInButton, touch: true);
            }

            Assert.IsTrue(Gondola.Plan.IsValid, string.Join(", ", Gondola.Plan.Issues));
            Assert.IsTrue(Gondola.StepBar.ConfirmButton.enabledSelf);
            AssertHitTargets(Gondola.StepBar.ConfirmButton);
            var balance = Session.Ledger.BalanceTaler;
            var price = Gondola.Quote.TotalTaler;
            yield return null;
            Click(Gondola.StepBar.ConfirmButton, touch: true);
            Assert.IsFalse(Tool.IsActive, "the tool ends");
            Assert.AreEqual(1, Session.Lifts.GondolaLifts.Count, "built");
            var lift = Session.Lifts.GondolaLifts[0];
            Assert.IsTrue(lift.HasMidStation);
            Assert.AreEqual(GondolaLiftCatalogue.Gondola8Id, lift.Type.Id);
            Assert.AreEqual(balance - price, Session.Ledger.BalanceTaler, "the price is charged");
            yield return null;
            var presenter = Object.FindAnyObjectByType<GondolaLiftPresenter>();
            Assert.IsNotNull(presenter, "the Game scene draws gondolas");
            Assert.IsTrue(presenter.Views.Any(v => v.Lift == lift && v.MidStation != null), "the built gondola is shown with its mid-station");
        }
    }
}
