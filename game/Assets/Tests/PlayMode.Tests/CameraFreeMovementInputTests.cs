#if UNITY_EDITOR
using System.Collections;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// camera-navigation "Same with every input" (game-camera-free-movement 2.2): left-drag, the arrow keys, a one-finger
    /// drag and zooming towards a point each take the focus out of the play area, through the real input devices.
    /// </summary>
    public sealed class CameraFreeMovementInputTests : InputTestFixture
    {
        /// <summary>The north edge of the start area <c>foot</c>.</summary>
        private const float FootNorthEdge = 1350f;

        private CameraRigHarness _h;
        private Mouse _mouse;
        private Keyboard _keyboard;
        private Touchscreen _screen;

        private CameraRig Rig => _h.Rig;

        private IEnumerator Build()
        {
            _mouse = InputSystem.AddDevice<Mouse>();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _screen = InputSystem.AddDevice<Touchscreen>();
            _h = CameraRigHarness.Create();
            yield return null;
            yield return null;
            Rig.SetView(new CameraView(new float2(1980f, FootNorthEdge - 20f), 0f, 40f, 400f));
            yield return _h.Settle();
            Assert.IsTrue(_h.PlayArea.Contains(Rig.View.Focus), "the focus starts in the play area");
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

        private void AssertOutsideThePlayArea(string input)
        {
            var focus = Rig.View.Focus;
            Assert.IsFalse(_h.PlayArea.Contains(focus), $"{input}: the focus {focus} moved outside the play area");
        }

        private float2 From => _h.ScreenSize * new float2(0.5f, 0.6f);

        private float2 By => new float2(0f, -_h.ScreenSize.y * 0.4f);

        [UnityTest]
        public IEnumerator LeftDrag()
        {
            yield return Build();
            Move(_mouse.position, (Vector2)From, queueEventOnly: true);
            yield return null;
            Press(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            for (var i = 1; i <= 20; i++)
            {
                Move(_mouse.position, (Vector2)(From + By * (i / 20f)), queueEventOnly: true);
                yield return null;
            }

            Release(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            yield return _h.Settle();
            AssertOutsideThePlayArea("left-drag");
        }

        [UnityTest]
        public IEnumerator ArrowKeys()
        {
            yield return Build();
            Press(_keyboard.upArrowKey, queueEventOnly: true);
            var until = Time.realtimeSinceStartup + 0.6f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Release(_keyboard.upArrowKey, queueEventOnly: true);
            yield return null;
            yield return _h.Settle();
            AssertOutsideThePlayArea("arrow keys");
        }

        [UnityTest]
        public IEnumerator OneFingerDrag()
        {
            yield return Build();
            BeginTouch(1, (Vector2)From, queueEventOnly: true, screen: _screen);
            yield return null;
            for (var i = 1; i <= 20; i++)
            {
                MoveTouch(1, (Vector2)(From + By * (i / 20f)), queueEventOnly: true, screen: _screen);
                yield return null;
            }

            EndTouch(1, (Vector2)(From + By), queueEventOnly: true, screen: _screen);
            yield return null;
            yield return null;
            yield return _h.Settle();
            AssertOutsideThePlayArea("one-finger drag");
        }

        [UnityTest]
        public IEnumerator ZoomTowardsAPointOutsideThePlayArea()
        {
            yield return Build();
            var point = _h.ScreenSize * new float2(0.5f, 0.8f); // up the hill, beyond the start area
            var ground = _h.GroundUnder(point);
            Assert.IsFalse(_h.PlayArea.Contains(ground.xz), $"the zoom point {ground.xz} lies outside the play area");
            Move(_mouse.position, (Vector2)point, queueEventOnly: true);
            yield return null;
            for (var i = 0; i < 4; i++)
            {
                Set(_mouse.scroll, new Vector2(0f, 1f), queueEventOnly: true);
                yield return null;
                yield return null;
            }

            yield return _h.Settle();
            AssertOutsideThePlayArea("zoom towards a point");
        }
    }
}
#endif
