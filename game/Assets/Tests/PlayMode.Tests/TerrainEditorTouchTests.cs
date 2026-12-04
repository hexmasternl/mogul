using System.Collections;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Session;
using Mogul.Tools.Terrain;
using Mogul.UI.Build;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The terrain editor with touch alone (game-play-terrain-editor task 4.4): open Terrain, tap Larger, tap to pin,
    /// drag the square, tap Confirm and tap Close. No mouse or keyboard exists during the test.
    /// </summary>
    public sealed class TerrainEditorTouchTests : MogulUiFixture
    {
        private InputTestFixture _input;
        private Touchscreen _touch;

        [TearDown]
        public void ResetInput()
        {
            _input?.TearDown();
            _input = null;
        }

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static GameSceneController Hud => Object.FindAnyObjectByType<GameSceneController>();

        private static TerrainEditorTool Tool => Object.FindAnyObjectByType<TerrainEditorTool>();

        private static GameSession Session => SimulationRunner.Current.Session;

        private IEnumerator Tap(Vector2 screen)
        {
            _input.BeginTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
            _input.EndTouch(1, screen, queueEventOnly: true, screen: _touch);
            yield return null;
            yield return null;
        }

        private IEnumerator Drag(Vector2 from, Vector2 to)
        {
            _input.BeginTouch(1, from, queueEventOnly: true, screen: _touch);
            yield return null;
            for (var i = 1; i <= 12; i++)
            {
                _input.MoveTouch(1, Vector2.Lerp(from, to, i / 12f), queueEventOnly: true, screen: _touch);
                yield return null;
            }

            _input.EndTouch(1, to, queueEventOnly: true, screen: _touch);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TouchAlone_OpensResizesPinsDragsConfirmsAndCloses()
        {
            _input = new InputTestFixture();
            _input.Setup();
            _touch = InputSystem.AddDevice<Touchscreen>();
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"), touch: true);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true }
                                       && Hud != null && Hud.BuildMenu != null && SimulationRunner.Current?.Session != null, "Game scene");
            yield return null;
            yield return null;
            Session.InPlayArea = _ => true;

            // Open Terrain from the build menu.
            var menu = Hud.BuildMenu;
            Click(menu.BuildButton, touch: true);
            yield return null;
            Click(menu.TileOf(BuildCategory.Slopes), touch: true);
            yield return null;
            yield return null;
            Assert.IsTrue(Tool.IsActive, "a tap on Slopes opens the terrain editor");
            Click(Tool.Panel.FlattenOption, touch: true); // Draw slope is selected first (game-play-slope-creator 5.1)
            yield return null;

            // Tap Larger: 16 → 18 → 20 → 24.
            for (var i = 0; i < 3; i++)
            {
                Click(Tool.Panel.LargerButton, touch: true);
                yield return null;
            }

            Assert.AreEqual(24f, Tool.Option.Side, "Larger by touch");

            // Tap to pin on a valid spot.
            Vector2 spot = default;
            var found = false;
            for (var y = 0.4f; y <= 0.65f && !found; y += 0.025f)
            {
                for (var x = 0.3f; x <= 0.7f && !found; x += 0.025f)
                {
                    var screen = new Vector2(Screen.width * x, Screen.height * y);
                    if (Tool.ScreenToMap(screen, out var map) && Session.CheckFlatten(Session.PlanFlatten(map, 24f)).Count == 0
                        && Session.CheckFlatten(Session.PlanFlatten(map + new float2(20f, 0f), 24f)).Count == 0)
                    {
                        spot = screen;
                        found = true;
                    }
                }
            }

            if (!found)
            {
                Assert.Inconclusive("no valid flatten spot in view");
            }

            yield return Tap(spot);
            Assert.AreEqual(TerrainEditorState.Pinned, Tool.State, "a tap pins");

            // Drag the square a little.
            var before = Tool.Flatten.Centre;
            yield return Drag(spot, spot + new Vector2(Screen.height * 0.04f, 0f));
            Assert.Greater(math.distance(before, Tool.Flatten.Centre), 1f, "a drag on the square moves it");
            Assert.AreEqual(TerrainEditorState.Pinned, Tool.State);
            if (!Tool.Flatten.CanConfirm)
            {
                Assert.Inconclusive("the dragged-to spot is not valid: " + Tool.StepBar.Reason);
            }

            // Tap Confirm.
            var plan = Tool.Flatten.Plan;
            Click(Tool.StepBar.ConfirmButton, touch: true);
            yield return null;
            Assert.AreEqual(1, Session.Flattens.Count, "Confirm by touch applies the flatten");
            Assert.AreEqual(plan.FlatHeight, Session.Field.AltitudeAt(plan.Centre.x, plan.Centre.y), 0.05f, "the ground is flattened");
            Assert.IsTrue(Tool.IsActive, "the editor stays open");

            // Tap Close.
            Click(Tool.Panel.CloseButton, touch: true);
            yield return null;
            Assert.IsFalse(Tool.IsActive, "Close by touch ends the editor");
            Assert.IsTrue(menu.BuildButtonVisible, "the Build button is back");

            Assert.IsNull(Mouse.current, "no mouse was used");
            Assert.IsNull(Keyboard.current, "no keyboard was used");
        }
    }
}
