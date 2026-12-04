#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>A screen rectangle standing in for a HUD element (pixels, origin bottom-left).</summary>
    public sealed class FakeHud : IPointerOverUi
    {
        public Rect Area;

        public bool IsOverUi(float2 screenPosition) => Area.Contains(new Vector2(screenPosition.x, screenPosition.y));
    }

    /// <summary>Mouse and keyboard camera input through the Input System test fixture (navigation task 3.3).</summary>
    public sealed class CameraMouseKeyboardTests : InputTestFixture
    {
        private CameraRigHarness _h;
        private Mouse _mouse;
        private Keyboard _keyboard;

        private CameraRig Rig => _h.Rig;

        private IEnumerator Build()
        {
            _mouse = InputSystem.AddDevice<Mouse>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _h = CameraRigHarness.Create();
            yield return null;
            yield return null;
        }

        public override void TearDown()
        {
            PointerOverUi.Current = null;
            CameraInput.PointerClaimed = false;
            CameraInput.ScrollClaimed = false;
            _h?.Dispose();
            _h = null;
            base.TearDown();
        }

        /// <summary>Queues the events for the next frame's input update, as a real device would deliver them.</summary>
        private IEnumerator MoveMouse(float2 to)
        {
            Move(_mouse.position, (Vector2)to, queueEventOnly: true);
            yield return null;
        }

        private IEnumerator PressLeft(bool down)
        {
            if (down)
            {
                Press(_mouse.leftButton, queueEventOnly: true);
            }
            else
            {
                Release(_mouse.leftButton, queueEventOnly: true);
            }

            yield return null;
        }

        /// <summary>Drags with the left button from <paramref name="from"/> by <paramref name="by"/> in 20 steps (released or not).</summary>
        private IEnumerator LeftDrag(float2 from, float2 by, bool release = true)
        {
            yield return MoveMouse(from);
            yield return PressLeft(true);
            for (var i = 1; i <= 20; i++)
            {
                yield return MoveMouse(from + by * (i / 20f));
            }

            if (release)
            {
                yield return PressLeft(false);
            }
        }

        private static IEnumerator Hold(float seconds)
        {
            var held = 0f;
            while (held < seconds)
            {
                yield return null;
                held += Time.unscaledDeltaTime;
            }
        }

        private float DragLength => math.min(300f, _h.ScreenSize.x * 0.6f);

        [UnityTest]
        public IEnumerator ALeftDrag_KeepsTheGrabbedGroundUnderThePointer()
        {
            yield return Build();
            var size = _h.ScreenSize;
            var from = new float2(size.x * 0.2f, size.y * 0.4f);
            var anchor = _h.GroundUnder(from);
            var before = Rig.View.Focus;
            var by = new float2(DragLength, 0f);

            yield return LeftDrag(from, by, release: false);
            yield return null;
            Assert.IsTrue(_h.Input.IsPanning);
            var screen = _h.ScreenOf(anchor);
            Assert.That(math.distance(screen, from + by), Is.LessThan(2f), $"the grabbed ground is at {screen}, the pointer at {from + by} ({DragLength} px drag)");
            Assert.That(Rig.View.Focus.x, Is.LessThan(before.x - 1f), "dragging right moves the view west");
            yield return PressLeft(false);
            Assert.IsFalse(_h.Input.IsPanning);
        }

        [UnityTest]
        public IEnumerator AShortClick_DoesNotMoveTheView()
        {
            yield return Build();
            yield return _h.Settle();
            var before = Rig.TargetView;
            var at = _h.ScreenSize * 0.5f;
            var threshold = _h.Settings.DragThreshold * CameraInput.ReferenceScale;
            yield return LeftDrag(at, new float2(0.4f, 0.3f) * threshold); // 0.5 × the threshold
            yield return null;
            Assert.That(math.distance(Rig.TargetView.Focus, before.Focus), Is.LessThan(0.01f));
            Assert.That(Rig.TargetView.Distance, Is.EqualTo(before.Distance).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator AScrollOverAShack_KeepsItUnderTheCursor()
        {
            yield return Build();
            var shack = _h.Loader.Shacks.OrderBy(s => math.distance(new float2(s.transform.position.x, s.transform.position.z), Rig.View.Focus)).First();
            var shackAt = (float3)shack.transform.position;
            var at = new float3(shackAt.x, _h.Rig.GroundY(shackAt.xz), shackAt.z); // where the shack stands on the ground
            Rig.IgnoreLimits = true; // the nearest shack may lie outside the start area
            Rig.SetView(new CameraView(at.xz + new float2(-60f, -40f), 0f, 40f, 400f));
            yield return _h.Settle();
            var pointer = _h.ScreenOf(at);
            Assert.That(math.distance(pointer, _h.ScreenSize * 0.5f), Is.GreaterThan(30f), "the shack is off the screen centre");
            var distance = Rig.View.Distance;

            yield return MoveMouse(pointer);
            Set(_mouse.scroll, new Vector2(0f, 1f), queueEventOnly: true);
            yield return null;
            yield return null;
            yield return _h.Settle();

            Assert.That(Rig.View.Distance, Is.EqualTo(distance * _h.Settings.ScrollStep).Within(distance * 0.01f), "one notch closer");
            var screen = _h.ScreenOf(at);
            Assert.That(math.distance(screen, pointer), Is.LessThan(4f), $"the shack is at {screen}, the pointer at {pointer}");
        }

        /// <summary>
        /// Typing "wasd" into a focused UI text field (the resort name) leaves the camera where it was
        /// (game-hud-resort-menu task 4.2). The UI sets <see cref="TextInputFocus"/> on focus; ResortMenuTests checks
        /// that focusing the name field does.
        /// </summary>
        [UnityTest]
        public IEnumerator TypingWasd_WhileATextFieldHasFocus_DoesNotMoveTheCamera()
        {
            yield return Build();
            Rig.SetView(new CameraView(new float2(2048f, 600f), 90f, 40f, 300f));
            yield return _h.Settle();
            var before = Rig.TargetView;
            TextInputFocus.Active = true;
            try
            {
                foreach (var key in new[] { _keyboard.wKey, _keyboard.aKey, _keyboard.sKey, _keyboard.dKey, _keyboard.qKey, _keyboard.rKey })
                {
                    Press(key, queueEventOnly: true);
                    yield return Hold(0.15f);
                    Release(key, queueEventOnly: true);
                    yield return null;
                }

                yield return _h.Settle();
                Assert.That(math.distance(Rig.TargetView.Focus, before.Focus), Is.LessThan(0.01f), "the focus stays");
                Assert.That(Rig.TargetView.Heading, Is.EqualTo(before.Heading).Within(0.01f), "the heading stays");
                Assert.That(Rig.TargetView.Pitch, Is.EqualTo(before.Pitch).Within(0.01f), "the tilt stays");
            }
            finally
            {
                TextInputFocus.Active = false;
            }

            Press(_keyboard.wKey, queueEventOnly: true);
            yield return Hold(0.3f);
            Release(_keyboard.wKey, queueEventOnly: true);
            yield return _h.Settle();
            Assert.That(math.distance(Rig.TargetView.Focus, before.Focus), Is.GreaterThan(1f), "the keys move the camera again after the field loses focus");
        }

        [UnityTest]
        public IEnumerator HoldingW_AtHeading90_MovesTheFocusEast()
        {
            yield return Build();
            Rig.SetView(new CameraView(new float2(2048f, 600f), 90f, 40f, 300f));
            yield return null;
            var before = Rig.View.Focus;
            Press(_keyboard.wKey, queueEventOnly: true);
            yield return Hold(0.3f);

            Release(_keyboard.wKey, queueEventOnly: true);
            yield return null;
            yield return _h.Settle();
            var moved = Rig.View.Focus - before;
            Assert.That(moved.x, Is.GreaterThan(5f), "east");
            Assert.That(math.abs(moved.y), Is.LessThan(moved.x * 0.01f), "not north or south");
        }

        [UnityTest]
        public IEnumerator QEAndRF_RotateAndTilt()
        {
            yield return Build();
            yield return _h.Settle();
            var before = Rig.TargetView;
            // One key per frame: each queued keyboard event carries the whole keyboard state.
            Press(_keyboard.eKey, queueEventOnly: true);
            yield return null;
            Press(_keyboard.fKey, queueEventOnly: true);
            yield return Hold(0.3f);
            Release(_keyboard.eKey, queueEventOnly: true);
            yield return null;
            Release(_keyboard.fKey, queueEventOnly: true);
            yield return null;
            Assert.That(CameraRigMath.DeltaHeading(before.Heading, Rig.TargetView.Heading), Is.GreaterThan(0.5f), "E turns clockwise");
            Assert.That(Rig.TargetView.Pitch, Is.LessThan(before.Pitch - 0.2f), "F flattens");
            Assert.That(math.distance(Rig.TargetView.Focus, before.Focus), Is.LessThan(0.01f), "the focus stays");
        }

        [UnityTest]
        public IEnumerator RightDrag_Rotates_AndCtrlRightDrag_Tilts()
        {
            yield return Build();
            yield return _h.Settle();
            var before = Rig.TargetView;
            var at = _h.ScreenSize * 0.5f;
            yield return MoveMouse(at);
            Press(_mouse.rightButton, queueEventOnly: true);
            yield return null;
            for (var i = 1; i <= 10; i++)
            {
                yield return MoveMouse(at - new float2(10f * i, 0f));
            }

            Release(_mouse.rightButton, queueEventOnly: true);
            yield return null;
            var turned = Rig.TargetView;
            Assert.That(math.abs(CameraRigMath.DeltaHeading(before.Heading, turned.Heading)), Is.GreaterThan(5f), "right-drag left turns");
            Assert.That(math.distance(turned.Focus, before.Focus), Is.LessThan(0.01f), "the focus stays");
            Assert.That(turned.Pitch, Is.EqualTo(before.Pitch).Within(0.01f), "no tilt without Ctrl");

            Press(_keyboard.leftCtrlKey, queueEventOnly: true);
            yield return null;
            Press(_mouse.rightButton, queueEventOnly: true);
            yield return null;
            for (var i = 1; i <= 10; i++)
            {
                yield return MoveMouse(at - new float2(100f, -10f * i));
            }

            Release(_mouse.rightButton, queueEventOnly: true);
            Release(_keyboard.leftCtrlKey, queueEventOnly: true);
            yield return null;
            Assert.That(Rig.TargetView.Pitch, Is.Not.EqualTo(turned.Pitch).Within(1f), "Ctrl + right-drag up tilts");
            Assert.That(Rig.TargetView.Heading, Is.EqualTo(turned.Heading).Within(0.01f), "and does not turn");
        }

        /// <summary>
        /// While a build tool claims the wheel (game-play-terrain-editor task 4.1), a notch leaves the camera alone but
        /// the on-screen zoom (the zoom buttons call <see cref="CameraRig.Zoom"/>) still works; cleared, the wheel zooms again.
        /// </summary>
        [UnityTest]
        public IEnumerator WithTheScrollClaimed_TheWheelDoesNotZoom_ButTheZoomButtonsDo()
        {
            yield return Build();
            var size = _h.ScreenSize;
            yield return _h.Settle();
            yield return MoveMouse(size * 0.5f);
            Tools.BuildPointer.ScrollClaimed = true;
            Assert.IsTrue(CameraInput.ScrollClaimed, "BuildPointer forwards to the camera");
            var distance = Rig.TargetView.Distance;
            Set(_mouse.scroll, new Vector2(0f, 1f), queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.That(Rig.TargetView.Distance, Is.EqualTo(distance).Within(0.001f), "a claimed notch does not zoom");

            Rig.Zoom(1f);
            yield return null;
            Assert.That(Rig.TargetView.Distance, Is.LessThan(distance - 1f), "the zoom-in button still zooms");

            var zoomed = Rig.TargetView.Distance;
            Tools.BuildPointer.ScrollClaimed = false;
            Set(_mouse.scroll, new Vector2(0f, 1f), queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.That(Rig.TargetView.Distance, Is.LessThan(zoomed - 1f), "after the claim is cleared the wheel zooms");
        }

        [UnityTest]
        public IEnumerator AScrollOverAHudPanel_DoesNotZoom()
        {
            yield return Build();
            var size = _h.ScreenSize;
            PointerOverUi.Current = new FakeHud { Area = new Rect(size.x * 0.75f, 0f, size.x * 0.25f, size.y) };
            yield return _h.Settle();
            var distance = Rig.TargetView.Distance;
            yield return MoveMouse(new float2(size.x * 0.9f, size.y * 0.5f));
            Set(_mouse.scroll, new Vector2(0f, 1f), queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.That(Rig.TargetView.Distance, Is.EqualTo(distance).Within(0.001f), "over the panel");

            yield return MoveMouse(new float2(size.x * 0.5f, size.y * 0.5f));
            Set(_mouse.scroll, new Vector2(0f, 1f), queueEventOnly: true);
            yield return null;
            yield return null;
            Assert.That(Rig.TargetView.Distance, Is.LessThan(distance - 1f), "off the panel it zooms");
        }

        [UnityTest]
        public IEnumerator APressOnTheHud_DoesNotPan_ButADragAcrossItKeepsPanning()
        {
            yield return Build();
            var size = _h.ScreenSize;
            var button = new Rect(size.x * 0.45f, 0f, size.x * 0.1f, size.y); // a band the drag crosses
            PointerOverUi.Current = new FakeHud { Area = button };
            yield return _h.Settle();

            // A drag that starts on the "button" is the button's.
            var before = Rig.TargetView.Focus;
            yield return LeftDrag(new float2(size.x * 0.5f, size.y * 0.4f), new float2(100f, 0f));
            Assert.That(math.distance(Rig.TargetView.Focus, before), Is.LessThan(0.01f), "a press on the HUD does not pan");

            // A drag from the ground across the "button" keeps panning.
            var from = new float2(size.x * 0.3f, size.y * 0.4f);
            var anchor = _h.GroundUnder(from);
            var by = new float2(size.x * 0.4f, 0f);
            yield return LeftDrag(from, by, release: false);
            yield return null;
            Assert.IsTrue(_h.Input.IsPanning, "still panning after crossing the button");
            Assert.That(math.distance(_h.ScreenOf(anchor), from + by), Is.LessThan(2f));
            yield return PressLeft(false);
        }

        [UnityTest]
        public IEnumerator ADragABuildToolClaimed_DoesNotPan()
        {
            yield return Build();
            yield return _h.Settle();
            var before = Rig.TargetView.Focus;
            CameraInput.PointerClaimed = true;
            yield return LeftDrag(_h.ScreenSize * 0.4f, new float2(120f, 0f));
            Assert.That(math.distance(Rig.TargetView.Focus, before), Is.LessThan(0.01f));
        }
    }
}
#endif
