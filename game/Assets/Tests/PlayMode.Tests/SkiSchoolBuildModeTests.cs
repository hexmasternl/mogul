using System.Collections;
using System.Linq;
using Mogul.Presentation.Buildings.Services;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Tools;
using Mogul.Tools.Services;
using Mogul.UI.Build;
using Mogul.UI.Build.Services;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// The Ski garden and Ski school cards of the one Services picker and their placement mode in the Game scene
    /// (assets-ski-school tasks 5.2 and 5.3): the locked school card, the first preview, rotate, mouse, touch and
    /// keyboard, validity feedback, Place, Back and Cancel.
    /// </summary>
    public sealed class SkiSchoolBuildModeTests : MogulUiFixture
    {
        private InputTestFixture _input;
        private Mouse _mouse;
        private Touchscreen _touch;
        private Keyboard _keyboard;

        [TearDown]
        public void ResetInput()
        {
            _input?.TearDown();
            _input = null;
        }

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private void AddDevices()
        {
            _input = new InputTestFixture();
            _input.Setup();
            _touch = InputSystem.AddDevice<Touchscreen>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static ServiceBuildTool Tool => Object.FindAnyObjectByType<ServiceBuildTool>();

        private static SkiSchoolBuildMode Mode => Object.FindAnyObjectByType<SkiSchoolBuildMode>();

        private static GameSession Session => SimulationRunner.Current.Session;

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && Hud != null && Hud.BuildMenu != null && SimulationRunner.Current != null, "Game scene with the HUD");
            yield return null;
            yield return null;
        }

        private static IEnumerator StartTool()
        {
            var menu = Hud.BuildMenu;
            if (!menu.IsOpen)
            {
                Click(menu.BuildButton);
            }

            yield return null;
            Click(menu.TileOf(BuildCategory.Services));
            yield return null;
            yield return null; // layout
        }

        /// <summary>Scrolls the picker to a card (the ski cards are on the second row) so a pointer can reach it.</summary>
        internal static IEnumerator ShowCard(string key)
        {
            Tool.Picker.Root.Q<ScrollView>().ScrollTo(Tool.Picker.CardOf(key));
            yield return null;
            yield return null;
        }

        private static IEnumerator StartPlacing(string key)
        {
            yield return StartTool();
            yield return ShowCard(key);
            Click(Tool.Picker.CardOf(key));
            yield return null;
            Assert.AreEqual(ServiceToolState.PlaceOther, Tool.State);
            Assert.IsTrue(Mode.IsPlacing);
        }

        /// <summary>The first spot on a coarse grid of the base map where a garden check gives what is wanted.</summary>
        internal static float2 GardenSpot(GameSession session, float yaw, System.Func<SkiGardenPlacementResult, bool> wanted, float2? avoid = null)
        {
            for (var z = 150f; z < MapAltitude.MapSize - 150f; z += 37f)
            {
                for (var x = 150f; x < MapAltitude.MapSize - 150f; x += 37f)
                {
                    var p = new float2(x, z);
                    if ((!avoid.HasValue || math.distance(p, avoid.Value) > 80f) && wanted(session.CheckSkiGarden(p, yaw)))
                    {
                        return p;
                    }
                }
            }

            Assert.Fail("no such garden spot on the base map");
            return default;
        }

        internal static float2 SchoolSpot(GameSession session, float yaw, float2 near)
        {
            for (var r = 40f; r < 600f; r += 15f)
            {
                for (var a = 0f; a < 360f; a += 20f)
                {
                    var p = near + r * new float2(math.sin(math.radians(a)), math.cos(math.radians(a)));
                    if (session.CheckSkiSchool(p, yaw).IsValid)
                    {
                        return p;
                    }
                }
            }

            Assert.Fail("no school spot near the garden");
            return default;
        }

        // --- 5.2 cards ----------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator TheGameScene_HasTheSkiSchoolMode_OnTheOneServicesTool()
        {
            yield return NewGame();
            Assert.AreEqual(1, Object.FindObjectsByType<SkiSchoolBuildMode>(FindObjectsInactive.Include).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<ServiceBuildTool>(FindObjectsInactive.Include).Length, "no second Services tool");
            Assert.AreSame(Tool, Mode.Tool);
            CollectionAssert.Contains(Tool.Modes.ToList(), Mode);
            var set = AssetDatabase.LoadAssetAtPath<SkiSchoolPrefabSet>(SkiSchoolPresentationTests.PrefabSetPath);
            Assert.AreSame(set, Mode.Prefabs);
            Assert.AreSame(set, Object.FindAnyObjectByType<SkiSchoolPresenter>().Prefabs);
            Assert.AreSame(set, Object.FindAnyObjectByType<SkiInstructorPresenter>().Prefabs);
            Assert.AreSame(SimulationRunner.Current, Mode.Runner);
        }

        [UnityTest]
        public IEnumerator NewGame_SchoolCardIsLocked_AndInert_CardsAreAtLeast44Px()
        {
            yield return NewGame();
            yield return StartTool();
            var garden = Tool.Picker.CardOf(SkiSchoolIssueText.GardenKey);
            var school = Tool.Picker.CardOf(SkiSchoolIssueText.SchoolKey);
            Assert.IsNotNull(garden);
            Assert.IsNotNull(school);
            Assert.IsFalse(Tool.Picker.IsLocked(SkiSchoolIssueText.GardenKey));
            CollectionAssert.IsSupersetOf(garden.Query<Label>().ToList().Select(l => l.text).ToList(), new[] { "Ski garden", "40 × 20 m", "30 m conveyor" });
            CollectionAssert.IsSupersetOf(school.Query<Label>().ToList().Select(l => l.text).ToList(), new[] { "Ski school", "3–10 instructors" });

            Assert.IsTrue(Tool.Picker.IsLocked(SkiSchoolIssueText.SchoolKey), "the school card is disabled while there is no garden");
            Assert.IsTrue(school.ClassListContains("build-card--disabled"), "the disabled card is dimmed");
            Assert.AreEqual("Place a ski garden first", Tool.Picker.LockedCaptionOf(SkiSchoolIssueText.SchoolKey));
            Assert.IsTrue(school.Q<Label>(ServicePicker.LockedName).visible);
            yield return ShowCard(SkiSchoolIssueText.SchoolKey);
            Click(school);
            yield return null;
            Assert.AreEqual(ServiceToolState.ChooseService, Tool.State, "choosing the locked card does nothing");
            Assert.IsFalse(Tool.Choose(SkiSchoolIssueText.SchoolKey));
            Assert.IsFalse(Mode.IsPlacing);

            foreach (var card in new[] { garden, school })
            {
                Assert.GreaterOrEqual(card.layout.width + 0.5f, 44f, card.name);
                Assert.GreaterOrEqual(card.layout.height + 0.5f, 44f, card.name);
            }
        }

        [UnityTest]
        public IEnumerator AfterTheFirstGarden_SchoolCardIsEnabled()
        {
            yield return NewGame();
            yield return StartTool();
            Assert.IsTrue(Tool.Picker.IsLocked(SkiSchoolIssueText.SchoolKey));
            var built = new BuildSkiGardenCommand(GardenSpot(Session, 0f, r => r.IsValid), 0f).Execute(Session);
            Assert.IsTrue(built.Built);
            yield return null;
            Assert.IsFalse(Tool.Picker.IsLocked(SkiSchoolIssueText.SchoolKey), "the open picker re-checks on SkiGardenBuilt");
            Assert.IsNull(Tool.Picker.LockedCaptionOf(SkiSchoolIssueText.SchoolKey));

            Click(Tool.Picker.CancelButton);
            yield return null;
            yield return StartPlacing(SkiSchoolIssueText.SchoolKey);
            Assert.AreEqual(SkiSchoolItemKind.SkiSchool, Mode.Kind);
            Assert.AreEqual(SkiSchoolIssueText.SchoolStep, Mode.StepBar.Title);
            Assert.IsNotNull(Mode.Preview.School);
        }

        // --- 5.3 placement ------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator FirstGardenPreview_AtTheScreenCentreHit_ConveyorUphill()
        {
            yield return NewGame();
            yield return StartPlacing(SkiSchoolIssueText.GardenKey);
            Assert.IsTrue(Tool.ScreenToMap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), out var centre));
            Assert.AreEqual(centre.x, Mode.Centre.x, 1e-2f);
            Assert.AreEqual(centre.y, Mode.Centre.y, 1e-2f);
            var uphill = (Tool.DownhillYaw(centre) + 180f) % 360f;
            Assert.AreEqual((math.round(uphill / 15f) * 15f) % 360f, Mode.YawDegrees, 1e-3f, "conveyor (+Z) points uphill, rounded to 15°");
            var forward = Quaternion.Euler(0f, Mode.YawDegrees, 0f) * Vector3.forward;
            var field = Session.Field;
            Assert.Greater(field.AltitudeAt(centre.x + forward.x * 10f, centre.y + forward.z * 10f),
                field.AltitudeAt(centre.x - forward.x * 10f, centre.y - forward.z * 10f) - 0.05f, "the top end is not below the bottom end");

            Assert.AreEqual(SkiSchoolIssueText.GardenStep, Mode.StepBar.Title);
            StringAssert.StartsWith("Ski garden", Mode.StepBar.Figures);
            Assert.AreEqual("Place", Mode.StepBar.ConfirmButton.text);
            Assert.IsNotNull(Mode.RotateLeftButton);
            Assert.IsNotNull(Mode.RotateRightButton);
            var view = Mode.Preview.Garden;
            Assert.AreEqual(centre.x, view.transform.position.x, 1e-2f);
            Assert.AreEqual(Mode.YawDegrees, view.transform.eulerAngles.y, 1e-2f);
            Assert.AreEqual(0, Session.SkiGardens.Count, "the preview is not built");
        }

        [UnityTest]
        public IEnumerator RotateButtons_AndQE_TurnBy15_EscapeGoesBack()
        {
            AddDevices();
            yield return NewGame();
            yield return StartPlacing(SkiSchoolIssueText.GardenKey);
            var yaw = Mode.YawDegrees;
            Click(Mode.RotateRightButton);
            yield return null;
            Assert.AreEqual((yaw + 15f) % 360f, Mode.YawDegrees, 1e-3f, "Rotate right turns 15° clockwise");
            Assert.AreEqual(Mode.YawDegrees, Mode.Preview.Garden.transform.eulerAngles.y, 1e-2f);
            Click(Mode.RotateLeftButton);
            yield return null;
            Assert.AreEqual(yaw, Mode.YawDegrees, 1e-3f);

            _input.PressAndRelease(_keyboard.eKey);
            yield return null;
            Assert.AreEqual((yaw + 15f) % 360f, Mode.YawDegrees, 1e-3f, "E rotates right");
            Assert.IsTrue(BuildPointer.RotateKeysClaimed);
            _input.PressAndRelease(_keyboard.qKey);
            yield return null;
            _input.PressAndRelease(_keyboard.qKey);
            yield return null;
            Assert.AreEqual((yaw + 345f) % 360f, Mode.YawDegrees, 1e-3f, "Q rotates left");

            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;
            yield return null;
            Assert.AreEqual(ServiceToolState.ChooseService, Tool.State, "Escape goes back to the picker, not out of the tool");
            Assert.IsFalse(Mode.IsPlacing);
            Assert.IsNull(Mode.Preview, "the preview is gone");
        }

        [UnityTest]
        public IEnumerator TouchTap_MovesThePreview_WithoutPlacing()
        {
            AddDevices();
            yield return NewGame();
            yield return StartPlacing(SkiSchoolIssueText.GardenKey);
            var before = Mode.Centre;
            Vector2? target = null;
            for (var x = 0.3f; x <= 0.7f && target == null; x += 0.05f)
            {
                var screen = new Vector2(Screen.width * x, Screen.height * 0.4f);
                if (Tool.ScreenToMap(screen, out var map) && math.distance(map, before) > 20f && Session.CheckSkiGarden(map, Mode.YawDegrees).IsValid)
                {
                    target = screen;
                }
            }

            if (target == null)
            {
                Assert.Inconclusive("no valid garden spot in view");
            }

            _input.BeginTouch(1, target.Value, queueEventOnly: true, screen: _touch);
            yield return null;
            _input.EndTouch(1, target.Value, queueEventOnly: true, screen: _touch);
            yield return null;
            yield return null;
            Assert.IsTrue(Tool.ScreenToMap(target.Value, out var expected));
            Assert.Less(math.distance(expected, Mode.Centre), 0.5f, "the preview moved to the tapped point");
            Assert.IsTrue(Mode.IsValid);
            Assert.AreEqual(0, Session.SkiGardens.Count, "a tap never places");
            Assert.IsTrue(Mode.IsPlacing);
        }

        [UnityTest]
        public IEnumerator PlaceOnAValidSpot_BuildsTheGarden_AndEndsTheTool()
        {
            yield return NewGame();
            yield return StartPlacing(SkiSchoolIssueText.GardenKey);
            var spot = GardenSpot(Session, Mode.YawDegrees, r => r.IsValid);
            Mode.MoveTo(spot);
            yield return null;
            Assert.IsTrue(Mode.IsValid);
            Assert.AreEqual(BuildStepBar.ValidIcon, Mode.StepBar.Icon);
            Assert.AreEqual(SkiSchoolIssueText.ValidGarden, Mode.StepBar.Reason);
            Assert.IsTrue(Mode.StepBar.ConfirmButton.enabledSelf);
            var yaw = Mode.YawDegrees;
            Click(Mode.StepBar.ConfirmButton);
            yield return null;
            yield return null;
            Assert.AreEqual(1, Session.SkiGardens.Count);
            Assert.AreEqual(spot, Session.SkiGardens.All[0].Centre);
            Assert.AreEqual(yaw, Session.SkiGardens.All[0].YawDegrees);
            Assert.IsFalse(Tool.IsActive, "one item per tool run");
            Assert.IsFalse(Mode.IsPlacing);
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible, "the Build button is back");
            Assert.AreEqual(1, Object.FindAnyObjectByType<SkiSchoolPresenter>().Gardens.Count, "the garden appears in the world");
        }

        [UnityTest]
        public IEnumerator InvalidSpot_DisablesPlace_WithTheReason()
        {
            yield return NewGame();
            yield return StartPlacing(SkiSchoolIssueText.GardenKey);
            var steep = GardenSpot(Session, Mode.YawDegrees, r => r.Issue == SkiPlacementIssue.TooSteep);
            Mode.MoveTo(steep);
            yield return null;
            Assert.AreEqual(SkiPlacementIssue.TooSteep, Mode.Issue);
            Assert.IsFalse(Mode.StepBar.ConfirmButton.enabledSelf, "Place is disabled");
            Assert.AreEqual(BuildStepBar.InvalidIcon, Mode.StepBar.Icon);
            Assert.AreEqual(SkiSchoolIssueText.TooSteep, Mode.StepBar.Reason);
            Assert.IsTrue(Mode.Preview.IsFullyTinted, "the preview turns to the invalid colour");
            Mode.Place();
            Assert.AreEqual(0, Session.SkiGardens.Count);

            Mode.MoveTo(new float2(-500f, -500f));
            Assert.AreEqual(SkiSchoolIssueText.OutsideMap, Mode.StepBar.Reason);
        }

        [UnityTest]
        public IEnumerator Back_ReturnsToThePicker_CancelBuildsNothing()
        {
            yield return NewGame();
            yield return StartPlacing(SkiSchoolIssueText.GardenKey);
            Click(Mode.StepBar.BackButton);
            yield return null;
            Assert.AreEqual(ServiceToolState.ChooseService, Tool.State);
            Assert.IsNotNull(Tool.Picker.CardOf(SkiSchoolIssueText.GardenKey));
            Assert.IsFalse(Mode.IsPlacing);

            yield return ShowCard(SkiSchoolIssueText.GardenKey);
            Click(Tool.Picker.CardOf(SkiSchoolIssueText.GardenKey));
            yield return null;
            Mode.MoveTo(GardenSpot(Session, Mode.YawDegrees, r => r.IsValid));
            Click(Mode.StepBar.CancelButton);
            yield return null;
            Assert.IsFalse(Tool.IsActive);
            Assert.AreEqual(0, Session.SkiGardens.Count, "Cancel builds nothing");
            Assert.IsTrue(Hud.BuildMenu.BuildButtonVisible);
            Assert.AreEqual(0, Hud.BuildMenu.Layer.childCount, "no trace of the placement");
        }
    }
}
