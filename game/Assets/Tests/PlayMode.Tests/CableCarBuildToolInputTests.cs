using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Session;
using Mogul.Tools.Lifts;
using Mogul.UI.Build;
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
    /// Touch and keyboard input of the cable car build tool in the Game scene (game-play-cable-car task 7.3): a Cable
    /// car 100 with an extra tower is built on the base map with simulated touch only (taps on the terrain and the
    /// buttons, a drag of a tower along the line), towers keep a 44 px hit target when zoomed out, and Escape leaves
    /// the Towers step, then goes Back, then cancels.
    /// </summary>
    public sealed class CableCarBuildToolInputTests : MogulUiFixture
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

        private static CableCarBuildTool Car => Tool.CableCarTool;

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
            Session.InPlayArea = _ => true;
            Session.DebugInvent(CableCarCatalogue.ResearchId); // cable cars need research (game-play-tbar-start-lift)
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
                    behaviour.enabled = false;
                }
            }
        }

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

        /// <summary>Points the camera at a map position from <paramref name="height"/> m above, and returns its screen point.</summary>
        private static Vector2 Look(float2 at, float height = 250f)
        {
            var camera = Tool.Camera;
            var ground = Ground(at);
            camera.transform.position = ground + new Vector3(0f, height, -height * 0.72f);
            camera.transform.LookAt(ground);
            return camera.WorldToScreenPoint(ground);
        }

        private static Vector2 ScreenOf(float2 at) => Tool.Camera.WorldToScreenPoint(Ground(at));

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

        private IEnumerator Key(KeyControl key)
        {
            _input.Press(key, queueEventOnly: true);
            yield return null;
            _input.Release(key, queueEventOnly: true);
            yield return null;
        }

        private static void AssertHitTargets(params UnityEngine.UIElements.Button[] buttons)
        {
            foreach (var button in buttons)
            {
                var size = button.layout.size;
                Assert.GreaterOrEqual(size.x + 0.5f, 44f, $"{button.name} width {size}");
                Assert.GreaterOrEqual(size.y + 0.5f, 44f, $"{button.name} height {size}");
            }
        }

        private IEnumerator OpenCableCarTool()
        {
            var menu = Hud.BuildMenu;
            if (!menu.IsOpen)
            {
                Click(menu.BuildButton, touch: true);
                yield return null;
            }

            Click(menu.TileOf(BuildCategory.Lifts), touch: true);
            yield return null;
            if (Tool.Picker == null)
            {
                menu.Choose(BuildCategory.Lifts); // the menu was left open by the last tool, so the tile tap closed it
                yield return null;
            }

            Assert.IsNotNull(Tool.Picker, "the lift type choice");
            var card = Tool.Picker.CardOf(CableCarCatalogue.CableCar100);
            UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.ScrollView>(Tool.Picker.Root, "tow-picker-scroll").ScrollTo(card);
            yield return null;
            Click(card, touch: true);
            yield return null;
            Assert.AreEqual(TowLiftToolState.CableCar, Tool.State);
            Assert.AreEqual(CableCarToolState.PlaceBase, Car.State);
        }

        [UnityTest]
        public IEnumerator CableCarWithAnExtraTower_IsBuiltByTouch_AndEscapeStepsBack()
        {
            _input = new InputTestFixture();
            _input.Setup();
            _touch = InputSystem.AddDevice<Touchscreen>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return NewGame();
            Session.Ledger.Set(1_000_000_000); // a cable car costs far more than the starting balance
            yield return OpenCableCarTool();

            var line = CableCarSites.Find(Session, CableCarCatalogue.CableCar100, roomForAnExtraTower: true);

            // Step 1: a tap places the base station; Confirm by tap.
            yield return Tap(Look(line.Base));
            Assert.Less(math.distance(Car.BasePosition, line.Base), 0.5f, "a tap moves the base station preview");
            Assert.IsTrue(Car.StepBar.IsValid, Car.StepBar.Reason);
            yield return null;
            AssertHitTargets(Car.StepBar.ConfirmButton, Car.StepBar.CancelButton);
            Click(Car.StepBar.ConfirmButton, touch: true);
            Assert.AreEqual(CableCarToolState.PlaceTop, Car.State);

            // Step 2: the camera moves up the mountain freely; a tap places the top station; towers are suggested.
            yield return Tap(Look(line.Top));
            Assert.Less(math.distance(Car.TopPosition, line.Top), 0.5f, "a tap moves the top station preview");
            Assert.Less(math.distance(line.Base, Car.BasePosition), 0.5f, "the base stays in place");
            yield return WaitFor(() => !Car.FindingTowers, "the tower suggestion");
            Assert.IsTrue(Car.Plan.IsValid, string.Join(", ", Car.Plan.Issues));
            var suggested = Car.Towers.Count;
            var preview = Car.Preview as CableCarBuildPreview;
            Assert.IsNotNull(preview?.Line, "the 3D line preview");
            Assert.AreEqual(suggested, preview.Line.Path.Line.Towers.Count, "with the suggested towers");
            yield return null;
            AssertHitTargets(Car.EditTowersButton, Car.StepBar.BackButton, Car.StepBar.ConfirmButton);

            // Escape in step 2 goes Back to step 1 with the base where it was; Enter confirms it again; the top again.
            yield return Key(_keyboard.escapeKey);
            Assert.AreEqual(CableCarToolState.PlaceBase, Car.State, "Escape in step 2 goes back");
            Assert.AreEqual(TowLiftToolState.CableCar, Tool.State, "the tool stays");
            Assert.Less(math.distance(line.Base, Car.BasePosition), 0.5f);
            yield return Key(_keyboard.enterKey);
            Assert.AreEqual(CableCarToolState.PlaceTop, Car.State, "Enter confirms step 1");
            yield return Tap(Look(line.Top));
            yield return WaitFor(() => !Car.FindingTowers, "the tower suggestion");
            Assert.AreEqual(suggested, Car.Towers.Count);

            // Towers step: Add tower by tap, select a tower by tap, drag it along the line.
            Click(Car.EditTowersButton, touch: true);
            Assert.AreEqual(CableCarToolState.Towers, Car.State);
            yield return null;
            AssertHitTargets(Car.AddTowerButton, Car.RemoveTowerButton, Car.ResetButton, Car.DoneButton);
            var mid = CableCarSites.MidLongestSpan(Car.Towers.Select(t => t.Along).ToList(), line.HorizontalLength);
            Click(Car.AddTowerButton, touch: true);
            Assert.AreEqual(suggested + 1, Car.Towers.Count, "Add tower");
            var added = Car.Towers.ToList().FindIndex(t => math.abs(t.Along - mid) < 0.01f);
            Assert.GreaterOrEqual(added, 0, "in the middle of the longest span");

            Car.SelectTower(-1);
            yield return Tap(Look(Car.TowerPosition(added)));
            Assert.AreEqual(added, Car.SelectedTower, "a tap selects the tower");
            var from = Look(Car.TowerPosition(added));
            yield return null;
            var to = ScreenOf(line.At(line.ExtraAt) + new float2(line.Direction.y, -line.Direction.x) * 15f); // a little off the line
            yield return Drag(from, to);
            var moved = Car.Towers.ToList().FindIndex(t => math.abs(t.Along - line.ExtraAt) < 4f);
            Assert.GreaterOrEqual(moved, 0, $"the drag moves the tower along the line: {string.Join(", ", Car.Towers)}");
            Assert.AreEqual(suggested + 1, Car.Towers.Count);

            // Zoomed far out, a tap 12 px beside a tower still picks it (44 × 44 px hit target).
            Car.SelectTower(-1);
            var far = Look(Car.TowerPosition(moved), 3000f);
            yield return null; // the tool updates its pick radius for the zoom
            yield return Tap(far + new Vector2(12f, 0f));
            Assert.AreEqual(moved, Car.SelectedTower, "the tower's hit target stays 44 px when zoomed out");

            // Escape leaves the Towers step; Edit towers again and Done by tap.
            yield return Key(_keyboard.escapeKey);
            Assert.AreEqual(CableCarToolState.PlaceTop, Car.State, "Escape leaves the Towers step");
            Assert.AreEqual(suggested + 1, Car.Towers.Count, "the towers stay as adjusted");
            yield return null;
            Click(Car.EditTowersButton, touch: true);
            yield return null; // Done is laid out once the Towers step shows it
            Click(Car.DoneButton, touch: true);
            Assert.AreEqual(CableCarToolState.PlaceTop, Car.State);
            Assert.IsTrue(Car.Plan.IsValid, string.Join(", ", Car.Plan.Issues));

            // Confirm by tap builds it and charges the shown price.
            var balance = Session.Ledger.BalanceTaler;
            var price = Car.Quote.TotalTaler;
            var shown = Car.Towers.ToList();
            yield return null;
            Click(Car.StepBar.ConfirmButton, touch: true);
            Assert.IsFalse(Tool.IsActive, "the tool ends");
            Assert.AreEqual(1, Session.Lifts.CableCars.Count);
            CollectionAssert.AreEqual(shown, Session.Lifts.CableCars[0].Line.Towers);
            Assert.AreEqual(balance - price, Session.Ledger.BalanceTaler);
            yield return null;
            var views = Object.FindAnyObjectByType<Mogul.Presentation.Lifts.CableCar.CableCarPresenter>().Views;
            Assert.AreEqual(1, views.Count, "the cable car is shown");
            Assert.AreEqual(Session.Lifts.CableCars[0], views[0].Car);
            Assert.IsNull(Object.FindObjectsByType<Mogul.Presentation.Lifts.CableCar.CableCarView>(FindObjectsSortMode.None).FirstOrDefault(v => v.Car == null),
                "the preview is gone");

            // A second tool: Escape in step 1 cancels with nothing built.
            yield return OpenCableCarTool();
            yield return Key(_keyboard.escapeKey);
            Assert.IsFalse(Tool.IsActive, "then Cancel");
            Assert.AreEqual(1, Session.Lifts.CableCars.Count);
        }
    }
}
