#if UNITY_EDITOR
using System.Collections;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The left-button-only path (navigation task 5.3, spec camera-navigation): in a new game, with nothing but a mouse
    /// and only its left button (no keyboard, wheel, right or middle button), the player pans by dragging the map and
    /// zooms, rotates, tilts and turns back to north with the on-screen controls.
    /// </summary>
    public sealed class LeftButtonOnlyTests : MogulUiFixture
    {
        private InputTestFixture _input;
        private Mouse _mouse;

        [SetUp]
        public void OnlyAMouse()
        {
            _input = new InputTestFixture();
            _input.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
        }

        [UnityTearDown]
        public IEnumerator LeaveTheGame()
        {
            yield return LeaveToEmptyScene();
            _input?.TearDown();
            _input = null;
        }

        private static CameraRig Rig => CameraRig.Current;
        private static CameraControlsPanel Controls => GameUi.CameraControlsPanel;

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && GameUi != null && GameUi.CameraControlsPanel != null
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true } && CameraRig.Current != null, "Game scene");
            yield return Frames(3);
        }

        private IEnumerator MoveMouse(float2 to)
        {
            _input.Move(_mouse.position, (Vector2)to, queueEventOnly: true);
            yield return null;
        }

        private IEnumerator LeftButton(bool down)
        {
            if (down)
            {
                _input.Press(_mouse.leftButton, queueEventOnly: true);
            }
            else
            {
                _input.Release(_mouse.leftButton, queueEventOnly: true);
            }

            yield return null;
        }

        private static IEnumerator Settle()
        {
            yield return null;
            var until = Time.realtimeSinceStartup + 3f;
            while (Time.realtimeSinceStartup < until)
            {
                var v = Rig.View;
                var t = Rig.TargetView;
                if (math.distance(v.Focus, t.Focus) < 0.05f && math.abs(CameraRigMath.DeltaHeading(v.Heading, t.Heading)) < 0.05f
                    && math.abs(v.Pitch - t.Pitch) < 0.05f && math.abs(v.Distance - t.Distance) < 0.05f)
                {
                    yield break;
                }

                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator PanZoomRotateTiltAndResetHeading_WithTheLeftButtonOnly()
        {
            yield return NewGame();
            Assert.That(Keyboard.current, Is.Null, "no keyboard");
            Assert.That(Touchscreen.current, Is.Null, "no touchscreen");
            yield return Settle();

            // Pan: drag the map to the right with the left button.
            var size = new float2(Screen.width, Screen.height);
            var from = new float2(size.x * 0.3f, size.y * 0.45f);
            Assert.IsFalse(GameUi.PointerQuery.IsOverUi(from), "the drag starts on the map");
            var before = Rig.View.Focus;
            yield return MoveMouse(from);
            yield return LeftButton(true);
            for (var i = 1; i <= 20; i++)
            {
                yield return MoveMouse(from + new float2(size.x * 0.25f * i / 20f, 0f));
            }

            yield return LeftButton(false);
            yield return Settle();
            Assert.That(Rig.View.Focus.x, Is.LessThan(before.x - 1f), "dragging right moves the view west");

            // Zoom, rotate and tilt: left clicks on the on-screen controls.
            // The camera controls start hidden behind the compass button (game-ui-hud-updates): open them first.
            Click(Controls.Toggle);
            yield return null;
            yield return null;
            var view = Rig.TargetView;
            Click(Controls.ZoomIn);
            yield return Settle();
            Assert.That(Rig.View.Distance, Is.LessThan(view.Distance - 1f), "zoom in");

            view = Rig.TargetView;
            Click(Controls.ZoomOut);
            Click(Controls.ZoomOut);
            yield return Settle();
            Assert.That(Rig.View.Distance, Is.GreaterThan(view.Distance + 1f), "zoom out");

            view = Rig.TargetView;
            Click(Controls.RotateRight);
            Click(Controls.RotateRight);
            yield return Settle();
            Assert.That(CameraRigMath.DeltaHeading(view.Heading, Rig.View.Heading), Is.EqualTo(2f * CameraControlsPanel.TapRotateDegrees).Within(0.5f), "rotate right");

            view = Rig.TargetView;
            Click(Controls.TiltDown);
            yield return Settle();
            Assert.That(Rig.View.Pitch, Is.GreaterThan(view.Pitch + 1f), "tilt down");

            view = Rig.TargetView;
            Click(Controls.TiltUp);
            Click(Controls.TiltUp);
            yield return Settle();
            Assert.That(Rig.View.Pitch, Is.LessThan(view.Pitch - 1f), "tilt up");

            // Back to north with the compass, the focus staying where it is.
            var focus = Rig.View.Focus;
            Click(Controls.North);
            yield return Settle();
            Assert.That(math.abs(CameraRigMath.DeltaHeading(Rig.View.Heading, 0f)), Is.LessThan(0.5f), "reset heading");
            Assert.That(math.distance(Rig.View.Focus, focus), Is.LessThan(0.5f), "the focus stays");
        }
    }
}
#endif
