#if UNITY_EDITOR
using System.Collections;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The play area confines the camera's focus through the rig (navigation task 3.5).</summary>
    public sealed class CameraPlayAreaTests
    {
        /// <summary>The north edge of the placeholder start area <c>foot</c>.</summary>
        private const float FootNorthEdge = 1350f;

        private CameraRigHarness _h;

        private CameraRig Rig => _h.Rig;

        [UnitySetUp]
        public IEnumerator BuildTheRig()
        {
            _h = CameraRigHarness.Create(withInput: false);
            yield return null;
            Rig.SetView(new CameraView(new float2(2048f, 950f), 0f, 40f, 350f));
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator RemoveTheRig()
        {
            _h?.Dispose();
            _h = null;
            yield return null;
        }

        /// <summary>Drags the ground at the screen centre by <paramref name="by"/> pixels, in 10 steps, several times.</summary>
        private IEnumerator Drag(float2 by, int times = 1)
        {
            var c = _h.ScreenSize * 0.5f;
            for (var n = 0; n < times; n++)
            {
                Assert.IsTrue(Rig.BeginDrag(c), "grab the ground");
                for (var i = 1; i <= 10; i++)
                {
                    Rig.Drag(c + by * (i / 10f));
                    yield return null;
                }

                Rig.EndDrag();
                yield return null;
            }
        }

        /// <summary>
        /// At the edge or just inside it: the easing ends within a few centimetres, and a released drag slides the focus
        /// along the view ray onto the ground, about a metre towards the camera.
        /// </summary>
        private void AssertAtTheNorthEdge(string what)
        {
            var focus = Rig.View.Focus;
            Assert.That(math.distance(_h.PlayArea.ClosestPointInside(focus), focus), Is.LessThan(0.05f), $"{what}: {focus} is in the play area");
            Assert.That(focus.y, Is.InRange(FootNorthEdge - 2f, FootNorthEdge + 0.05f), $"{what}: {focus} is at the north edge");
        }

        [UnityTest]
        public IEnumerator PanningPastTheStartAreasEdge_StopsTheFocusAtTheEdge()
        {
            // Start below the edge: dragging the ground down moves the view north (uphill).
            Rig.SetView(new CameraView(new float2(2048f, FootNorthEdge - 100f), 0f, 40f, 350f));
            yield return null;
            yield return Drag(new float2(0f, -_h.ScreenSize.y * 0.4f), 10);
            yield return _h.Settle();
            AssertAtTheNorthEdge("stopped at the edge");

            // The camera itself may stand outside; the mountain beyond the edge is on screen.
            var beyond = new float3(2048f, Rig.GroundY(new float2(2048f, 1450f)), 1450f);
            Assert.IsFalse(_h.PlayArea.Contains(beyond.xz));
            var screen = _h.ScreenOf(beyond);
            Assert.That(screen.x, Is.InRange(0f, _h.ScreenSize.x));
            Assert.That(screen.y, Is.InRange(0f, _h.ScreenSize.y), "the scenery beyond the play area is shown");
        }

        [UnityTest]
        public IEnumerator ADiagonalDragAgainstTheEdge_SlidesAlongIt()
        {
            Rig.SetView(new CameraView(new float2(1900f, FootNorthEdge - 1f), 0f, 40f, 350f));
            yield return null;
            var before = Rig.View.Focus;
            // Down and to the left: the view moves north-east.
            yield return Drag(new float2(-_h.ScreenSize.x * 0.2f, -_h.ScreenSize.y * 0.2f), 2);
            yield return _h.Settle();
            AssertAtTheNorthEdge("held at the edge");
            Assert.That(Rig.View.Focus.x, Is.GreaterThan(before.x + 20f), "slid east along it");
        }

        [UnityTest]
        public IEnumerator RevealingTheLowerSlopes_LetsTheFocusMoveUphill_WithoutAReload()
        {
            Rig.SetView(new CameraView(new float2(2048f, FootNorthEdge - 100f), 0f, 40f, 350f));
            yield return null;
            yield return Drag(new float2(0f, -_h.ScreenSize.y * 0.4f), 8);
            yield return _h.Settle();
            Assert.That(Rig.View.Focus.y, Is.LessThanOrEqualTo(FootNorthEdge + 0.5f));

            Assert.IsTrue(_h.PlayArea.Reveal("lower-slopes"));
            yield return Drag(new float2(0f, -_h.ScreenSize.y * 0.4f), 8);
            yield return _h.Settle();
            Assert.That(Rig.View.Focus.y, Is.GreaterThan(FootNorthEdge + 50f), "past the old edge");
            Assert.IsTrue(_h.PlayArea.Contains(Rig.View.Focus));
        }

        [UnityTest]
        public IEnumerator IgnoreLimits_LetsTheFocusLeave_AndTurningItOffBringsItBack()
        {
            Rig.IgnoreLimits = true;
            for (var i = 0; i < 360; i++)
            {
                Rig.KeyPan(new float2(0f, 1f), 1f / 30f);
                yield return null;
            }

            yield return _h.Settle();
            Assert.IsFalse(_h.PlayArea.Contains(Rig.View.Focus), $"the focus {Rig.View.Focus} left the play area");

            Rig.IgnoreLimits = false;
            yield return _h.Settle();
AssertAtTheNorthEdge("back inside");
        }
    }
}
#endif
