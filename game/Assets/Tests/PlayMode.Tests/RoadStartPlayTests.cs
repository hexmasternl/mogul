using System.Collections;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Infrastructure;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Terrain;
using Mogul.UI.Build;
using Mogul.Tools.Services;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Mogul.Tests
{
    /// <summary>
    /// Starting a road (game-play-main-road-cars task 4.3): the roads inside the play area are highlighted while the road
    /// tool waits for its first point, Show road moves the camera to the main road, and a tap there starts the road, by
    /// mouse and by touch alone.
    /// </summary>
    public sealed class RoadStartPlayTests : MogulUiFixture
    {
        private InputTestFixture _input;
        private Mouse _mouse;
        private Touchscreen _touch;

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        [TearDown]
        public void ResetInput()
        {
            _input?.TearDown();
            _input = null;
        }

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static ServiceBuildTool Tool => Object.FindAnyObjectByType<ServiceBuildTool>();

        private static InfrastructureBuildMode Mode => Object.FindAnyObjectByType<InfrastructureBuildMode>();

        private static GameSession Session => SimulationRunner.Current.Session;

        private IEnumerator StartRoadTool(bool touch)
        {
            _input = new InputTestFixture();
            _input.Setup();
            _touch = InputSystem.AddDevice<Touchscreen>();
            _mouse = InputSystem.AddDevice<Mouse>();
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"), touch);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded
                                       && Hud != null && Hud.BuildMenu != null && SimulationRunner.Current != null, "Game scene with the HUD");
            yield return Frames(2);
            SimulationRunner.Current.GameSpeed = 0f;
            var menu = Hud.BuildMenu;
            Click(menu.BuildButton, touch);
            yield return null;
            Click(menu.TileOf(BuildCategory.Services), touch);
            yield return null;
            var card = Tool.Picker.CardOf(InfrastructureBuildMode.RoadKey);
            Tool.Picker.Root.Q<ScrollView>("service-picker-scroll").ScrollTo(card); // the Road card sits below the fold, as the player scrolls to it
            yield return Frames(2);
            Click(card, touch);
            yield return Frames(2);
            Assert.AreEqual(InfrastructureKind.Road, Mode.Kind, "the road tool is placing");
        }

        private IEnumerator ShowRoad(bool touch)
        {
            Click(Mode.ShowRoadButton, touch);
            var target = Mode.ShowRoadTarget;
            Assert.IsTrue(target.HasValue, "Show road picked a point");
            for (var i = 0; i < 600 && math.distance(CameraControls.Current.FocusPosition.xz, target.Value) >= 1f; i++)
            {
                yield return null;
            }

            Assert.Less(math.distance(CameraControls.Current.FocusPosition.xz, target.Value), 10f,
                $"the camera on the main road: focus {CameraControls.Current.FocusPosition}, target {target.Value}, in play area {Session.InPlayArea(target.Value)}, current area {PlayArea.Current?.Contains(target.Value)}");
            yield return Frames(2);
        }

        private static Vector2 ScreenOf(float2 map)
        {
            var y = Session.Profile.ToWorldY(Session.Field.AltitudeAt(map.x, map.y));
            var screen = Camera.main.WorldToScreenPoint(new Vector3(map.x, y, map.y));
            Assert.Greater(screen.z, 0f, "in front of the camera");
            return new Vector2(screen.x, screen.y);
        }

        [UnityTest]
        public IEnumerator HighlightOnStart_RoadsInThePlayAreaPulse_WithTheHintAndAShowRoadButton()
        {
            yield return StartRoadTool(false);
            var mode = Mode;
            Assert.Greater(mode.HighlightedPieces, 0, "the main road inside the play area is highlighted");
            var expected = 0;
            foreach (var e in Session.Roads.Edges)
            {
                var a = Session.Roads.Nodes[e.A].Position;
                var b = Session.Roads.Nodes[e.B].Position;
                var pieces = math.max(1, (int)math.ceil(math.distance(a, b) / InfrastructureBuildMode.HighlightPieceM));
                for (var i = 0; i < pieces; i++)
                {
                    if (Session.InPlayArea(math.lerp(a, b, (i + 0.5f) / pieces)))
                    {
                        expected++;
                    }
                }
            }

            Assert.AreEqual(expected, mode.HighlightedPieces, "only the pieces inside the play area");
            Assert.AreEqual(InfrastructureBuildMode.AddPointText, mode.StepBar.Figures, "the hint");
            var button = mode.ShowRoadButton;
            Assert.IsTrue(IsShown(button), "Show road is shown");
            Assert.AreEqual(InfrastructureBuildMode.ShowRoadText, button.text);
            Assert.GreaterOrEqual(button.layout.width + 0.5f, 44f, "44 reference pixels wide");
            Assert.GreaterOrEqual(button.layout.height + 0.5f, 44f, "and high");
        }

        [UnityTest]
        public IEnumerator ShowRoadByTouch_MovesTheCameraToTheMainRoadInsideThePlayArea()
        {
            yield return StartRoadTool(true);
            yield return ShowRoad(true);
            var target = Mode.ShowRoadTarget.Value;
            Assert.That(Session.Roads.DistanceTo(target), Is.LessThan(0.01f), "a point on a road");
            Assert.That(Session.Roads.MainRoad.Points.Count, Is.GreaterThan(1));
            Assert.IsTrue(Session.InPlayArea(target), "inside the play area");
        }

        [UnityTest]
        public IEnumerator StartOnTheMainRoad_ByMouse()
        {
            yield return StartRoadTool(false);
            yield return ShowRoad(false);
            var screen = ScreenOf(Mode.ShowRoadTarget.Value);
            _input.Move(_mouse.position, screen, queueEventOnly: true);
            yield return Frames(2);
            _input.Press(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            _input.Release(_mouse.leftButton, queueEventOnly: true);
            yield return Frames(2);
            AssertStarted();
        }

        [UnityTest]
        public IEnumerator StartOnTheMainRoad_ByTouchAlone()
        {
            yield return StartRoadTool(true);
            yield return ShowRoad(true);
            var screen = ScreenOf(Mode.ShowRoadTarget.Value);
            _input.BeginTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
            _input.EndTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return Frames(2);
            AssertStarted();
        }

        private static void AssertStarted()
        {
            var mode = Mode;
            Assert.AreEqual(1, mode.Points.Count, "the tap added the first point");
            Assert.AreEqual(RoadIssue.None, Session.CheckRoadStart(mode.Points[0]), "a valid start on the main road");
            Assert.AreEqual(0, mode.HighlightedPieces, "the highlight goes once the road has started");
            Assert.IsFalse(IsShown(mode.ShowRoadButton), "and Show road with it");
        }
    }
}
