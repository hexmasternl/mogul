using System.Collections;
using System.Linq;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>The on-screen camera controls in the Game HUD (navigation task 5.1).</summary>
    public sealed class CameraControlsPanelTests : MogulUiFixture
    {
        private RenderTexture _texture;

        [UnityTearDown]
        public IEnumerator LeaveTheGame()
        {
            if (_texture != null)
            {
                if (App != null && App.Ui != null && App.Ui.Panel != null)
                {
                    App.Ui.Panel.targetTexture = null;
                }

                Object.Destroy(_texture);
                _texture = null;
            }

            yield return LeaveToEmptyScene();
        }

        private static CameraControlsPanel Panel => GameUi.CameraControlsPanel;
        private static CameraRig Rig => CameraRig.Current;

        private IEnumerator NewGame(int width = 1920, int height = 1080)
        {
            Boot();
            _texture = UseScreenSize(width, height);
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && GameUi != null && GameUi.CameraControlsPanel != null
                                       && Object.FindAnyObjectByType<BaseMapLoader>() is { IsLoaded: true } && CameraRig.Current != null, "Game scene");
            yield return Frames(3);
            Rig.Bounds = CameraBounds.Unbounded; // these tests turn and pan past the start bounds
        }

        private static IEnumerator Settle()
        {
            for (var i = 0; i < 180; i++)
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

        private static Button[] AllButtons() => new[]
        {
            Panel.Compass, Panel.ZoomIn, Panel.ZoomOut, Panel.RotateLeft, Panel.RotateRight, Panel.TiltUp, Panel.TiltDown, Panel.Collapse,
        };

        [UnityTest]
        public IEnumerator EveryButtonIsAtLeast44Square_At1080p() => HitTargets(1920, 1080);

        [UnityTest]
        public IEnumerator EveryButtonIsAtLeast44Square_At720p() => HitTargets(1280, 720);

        private IEnumerator HitTargets(int width, int height)
        {
            yield return NewGame(width, height);
            foreach (var button in AllButtons())
            {
                var layout = button.layout;
                Assert.That(layout.width >= 44f - 0.01f && layout.height >= 44f - 0.01f, Is.True, $"{button.name} is {layout.size} at {width}x{height}");
                Assert.IsTrue(IsShown(button), $"{button.name} is shown");
            }
        }

        [UnityTest]
        public IEnumerator TappingRotateZoomAndTilt_ChangesTheView([Values(false, true)] bool touch)
        {
            yield return NewGame();
            yield return Settle();
            var before = Rig.TargetView;

            Click(Panel.RotateLeft, touch);
            yield return null;
            Assert.That(CameraRigMath.DeltaHeading(before.Heading, Rig.TargetView.Heading), Is.EqualTo(-CameraControlsPanel.TapRotateDegrees).Within(0.1f), "rotate left: one step");

            before = Rig.TargetView;
            Click(Panel.ZoomIn, touch);
            yield return null;
            Assert.That(Rig.TargetView.Distance, Is.LessThan(before.Distance - 1f), "zoom in: closer");

            yield return Settle();
            before = Rig.TargetView;
            Click(Panel.TiltDown, touch);
            yield return null;
            Assert.That(Rig.TargetView.Pitch, Is.GreaterThan(before.Pitch + 1f), "tilt down: steeper");

            yield return Settle();
            before = Rig.TargetView;
            Click(Panel.TiltUp, touch);
            yield return null;
            Assert.That(Rig.TargetView.Pitch, Is.LessThan(before.Pitch - 1f), "tilt up: flatter");
        }

        [UnityTest]
        public IEnumerator HoldingZoomIn_RepeatsUntilTheClosestZoom()
        {
            yield return NewGame();
            var button = Panel.ZoomIn;
            var position = button.worldBound.center;
            var down = new Event { type = EventType.MouseDown, mousePosition = position, button = 0, clickCount = 1 };
            using (var e = PointerDownEvent.GetPooled(down))
            {
                button.SendEvent(e);
            }

            yield return new WaitForSecondsRealtime(0.15f);
            var afterTap = Rig.TargetView.Distance;
            yield return new WaitForSecondsRealtime(4f);
            Assert.That(Rig.TargetView.Distance, Is.LessThan(afterTap - 10f), "holding keeps zooming");
            Assert.That(Rig.TargetView.Distance, Is.EqualTo(Rig.Settings.Limits.MinDistance).Within(0.5f), "until the closest zoom");

            var up = new Event { type = EventType.MouseUp, mousePosition = position, button = 0, clickCount = 1 };
            using (var e = PointerUpEvent.GetPooled(up))
            {
                button.SendEvent(e);
            }

            // Released, it stops: zoom out a few notches and nothing else happens.
            Rig.Zoom(-3f);
            var released = Rig.TargetView.Distance;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.That(Rig.TargetView.Distance, Is.EqualTo(released).Within(0.01f), "release stops the repeat");
        }

        [UnityTest]
        public IEnumerator TheCompass_ShowsNorth_AndTurnsTheViewBackToNorth_WithoutMovingTheFocus()
        {
            yield return NewGame();
            var start = Rig.View;
            Rig.SetView(new CameraView(start.Focus, 135f, start.Pitch, start.Distance));
            yield return new WaitForSecondsRealtime(0.1f); // the panel refreshes the needle every 16 ms
            Assert.That(Mathf.DeltaAngle(Panel.CompassRotation, -135f), Is.EqualTo(0f).Within(1f), "the needle points north");

            var focus = Rig.View.Focus;
            Click(Panel.Compass, touch: true);
            var waited = 0f;
            while (math.abs(CameraRigMath.DeltaHeading(Rig.View.Heading, 0f)) > 0.5f && waited < 1f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.That(math.abs(CameraRigMath.DeltaHeading(Rig.View.Heading, 0f)), Is.LessThan(0.5f), $"north within 1 s (after {waited:F2} s)");
            Assert.That(math.distance(Rig.View.Focus, focus), Is.LessThan(0.5f), "the focus stays");
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.That(Mathf.DeltaAngle(Panel.CompassRotation, 0f), Is.EqualTo(0f).Within(1f));
        }

        [UnityTest]
        public IEnumerator Collapsing_LeavesOnlyTheChevronAndTheCompass()
        {
            yield return NewGame();
            Click(Panel.Collapse, touch: true);
            yield return null;
            Assert.IsTrue(Panel.IsCollapsed);
            var shown = Buttons(Panel.Root).Select(b => b.name).OrderBy(n => n).ToArray();
            CollectionAssert.AreEqual(new[] { CameraControlsPanel.CollapseName, CameraControlsPanel.CompassName }, shown);

            Click(Panel.Collapse);
            yield return null;
            Assert.IsFalse(Panel.IsCollapsed);
            Assert.That(Buttons(Panel.Root).Count, Is.EqualTo(8));
        }

        [UnityTest]
        public IEnumerator TheStripOverlapsNoOtherHudButton([Values(1440, 2520)] int width)
        {
            yield return NewGame(width, 1080);
            var strip = Panel.Strip.worldBound;
            AssertInside(GameUi.Root.worldBound, strip, $"the strip at {width}x1080");
            foreach (var name in new[] { "main-menu", "build", SnowDebugPanel.ToggleName, CameraDebugPanel.ToggleName })
            {
                var other = GameUi.Root.Q<Button>(name);
                Assert.That(other, Is.Not.Null, name);
                Assert.IsFalse(strip.Overlaps(other.worldBound), $"the strip {strip} overlaps {name} {other.worldBound} at {width}x1080");
            }
        }

        [UnityTest]
        public IEnumerator TheHudTellsTheCameraWhichPointsAreOverIt()
        {
            yield return NewGame();
            Assert.That(PointerOverUi.Current, Is.SameAs(GameUi.PointerQuery));
            var query = GameUi.PointerQuery;
            Assert.IsTrue(query.IsOverUiAt(Panel.ZoomIn.worldBound.center), "a camera button");
            Assert.IsTrue(query.IsOverUiAt(Panel.Strip.worldBound.center + new Vector2(0f, 0f)), "the strip panel");
            var root = GameUi.Root.worldBound;
            Assert.IsFalse(query.IsOverUiAt(new Vector2(root.width * 0.4f, root.height * 0.5f)), "the open map");
        }
    }
}
