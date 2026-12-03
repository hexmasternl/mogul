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
    /// <summary>Touch gestures with simulated touches (navigation task 3.4).</summary>
    public sealed class CameraTouchTests : InputTestFixture
    {
        private CameraRigHarness _h;
        private Touchscreen _screen;
        private Mouse _mouse;

        private CameraRig Rig => _h.Rig;

        private IEnumerator Build()
        {
            _screen = InputSystem.AddDevice<Touchscreen>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _h = CameraRigHarness.Create();
            yield return null;
            yield return null;
            yield return _h.Settle();
        }

        public override void TearDown()
        {
            PointerOverUi.Current = null;
            _h?.Dispose();
            _h = null;
            base.TearDown();
        }

        private float2 Centre => _h.ScreenSize * new float2(0.5f, 0.4f);

        /// <summary>Lands, moves (20 steps) and optionally lifts fingers; positions per finger at progress t.</summary>
        private IEnumerator Fingers(System.Func<int, float, float2> at, int count, bool lift = true)
        {
            for (var f = 0; f < count; f++)
            {
                BeginTouch(f + 1, (Vector2)at(f, 0f), queueEventOnly: true, screen: _screen);
            }

            yield return null;
            for (var i = 1; i <= 20; i++)
            {
                for (var f = 0; f < count; f++)
                {
                    MoveTouch(f + 1, (Vector2)at(f, i / 20f), queueEventOnly: true, screen: _screen);
                }

                yield return null;
            }

            if (lift)
            {
                yield return Lift(count);
            }
        }

        private IEnumerator Lift(int count)
        {
            for (var f = 0; f < count; f++)
            {
                EndTouch(f + 1, Vector2.zero, queueEventOnly: true, screen: _screen);
            }

            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator OneFingerPan_MatchesAMouseDrag()
        {
            yield return Build();
            var start = Rig.View;
            var from = Centre - new float2(_h.ScreenSize.x * 0.2f, 0f);
            var by = new float2(_h.ScreenSize.x * 0.35f, _h.ScreenSize.y * 0.1f);

            Move(_mouse.position, (Vector2)from, queueEventOnly: true);
            yield return null;
            Press(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            for (var i = 1; i <= 20; i++)
            {
                Move(_mouse.position, (Vector2)(from + by * (i / 20f)), queueEventOnly: true);
                yield return null;
            }

            Release(_mouse.leftButton, queueEventOnly: true);
            yield return null;
            var mouse = Rig.View.Focus;
            Assert.That(math.distance(mouse, start.Focus), Is.GreaterThan(10f), "the mouse drag panned");

            Rig.SetView(start);
            yield return null;
            yield return null;
            var anchor = _h.GroundUnder(from);
            yield return Fingers((f, t) => from + by * t, 1, lift: false);
            Assert.That(math.distance(_h.ScreenOf(anchor), from + by), Is.LessThan(2f), "the ground stays under the finger");
            yield return Lift(1);
            Assert.That(math.distance(Rig.View.Focus, mouse), Is.LessThan(0.5f), $"touch {Rig.View.Focus} vs mouse {mouse}");
        }

        [UnityTest]
        public IEnumerator SpreadingTwoFingers_ZoomsInAboutTheCentroid()
        {
            yield return Build();
            var c = Centre;
            var anchor = _h.GroundUnder(c);
            var before = Rig.View.Distance;
            yield return Fingers((f, t) => c + new float2(f == 0 ? -1f : 1f, 0f) * math.lerp(40f, 140f, t), 2, lift: false);
            Assert.That(Rig.View.Distance, Is.LessThan(before * 0.6f), "spreading zooms in");
            Assert.That(math.distance(_h.ScreenOf(anchor), c), Is.LessThan(4f), "about the point between the fingers");
            yield return Lift(2);
            Assert.That(math.distance(_h.ScreenOf(anchor), c), Is.LessThan(4f), "lifting does not move the picture");
        }

        [UnityTest]
        public IEnumerator A45DegreeTwist_TurnsTheHeadingAbout45Degrees()
        {
            yield return Build();
            var c = Centre;
            var before = Rig.View;
            yield return Fingers((f, t) =>
            {
                var angle = math.radians(-45f * t) + (f == 0 ? math.PI : 0f); // clockwise on screen
                return c + 100f * new float2(math.cos(angle), math.sin(angle));
            }, 2);
            var turned = math.abs(CameraRigMath.DeltaHeading(before.Heading, Rig.View.Heading));
            Assert.That(turned, Is.EqualTo(45f).Within(3f));
            Assert.That(Rig.View.Distance, Is.EqualTo(before.Distance).Within(before.Distance * 0.02f), "no zoom");
        }

        [UnityTest]
        public IEnumerator TwoFingersUpTogether_ChangeOnlyThePitch()
        {
            yield return Build();
            var c = Centre;
            var before = Rig.TargetView;
            yield return Fingers((f, t) => c + new float2(f == 0 ? -60f : 60f, 150f * t), 2);
            var after = Rig.TargetView;
            Assert.That(math.abs(after.Pitch - before.Pitch), Is.GreaterThan(2f), "the pitch changed");
            Assert.That(math.abs(CameraRigMath.DeltaHeading(before.Heading, after.Heading)), Is.LessThan(0.01f), "heading kept");
            Assert.That(after.Distance, Is.EqualTo(before.Distance).Within(0.01f), "distance kept");
            Assert.That(math.distance(after.Focus, before.Focus), Is.LessThan(0.01f), "focus kept");
        }

        [UnityTest]
        public IEnumerator LiftingOneOfTwoFingers_DoesNotJump_AndThePanGoesOn()
        {
            yield return Build();
            var c = Centre;
            // Two fingers pan sideways (not vertical, so no tilt lock).
            yield return Fingers((f, t) => c + new float2((f == 0 ? -60f : 60f) + 120f * t, 0f), 2, lift: false);
            var before = Rig.View.Focus;
            EndTouch(2, Vector2.zero, queueEventOnly: true, screen: _screen);
            yield return null;
            yield return null;
            Assert.That(math.distance(Rig.View.Focus, before), Is.LessThan(0.5f), "no jump when a finger lifts");

            var remaining = c + new float2(60f, 0f);
            for (var i = 1; i <= 10; i++)
            {
                MoveTouch(1, (Vector2)(remaining + new float2(10f * i, 0f)), queueEventOnly: true, screen: _screen);
                yield return null;
            }

            Assert.That(math.distance(Rig.View.Focus, before), Is.GreaterThan(5f), "the remaining finger keeps panning");
            yield return Lift(1);
        }

        [UnityTest]
        public IEnumerator ATouchThatLandsOnTheHud_IsIgnored()
        {
            yield return Build();
            var size = _h.ScreenSize;
            PointerOverUi.Current = new FakeHud { Area = new Rect(0f, 0f, size.x * 0.5f, size.y) };
            var before = Rig.TargetView.Focus;
            yield return Fingers((f, t) => new float2(size.x * 0.25f, size.y * 0.5f) + new float2(150f * t, 0f), 1);
            Assert.That(math.distance(Rig.TargetView.Focus, before), Is.LessThan(0.01f));
        }
    }
}
#endif
