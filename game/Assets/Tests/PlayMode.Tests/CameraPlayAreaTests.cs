#if UNITY_EDITOR
using System.Collections;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The play area no longer confines the camera: it roams locked land too (game-camera-free-movement 2.2).</summary>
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

        [UnityTest]
        public IEnumerator PanIntoLockedLand()
        {
            // Start below the start area's north edge: dragging the ground down moves the view north (uphill).
            Rig.SetView(new CameraView(new float2(2048f, FootNorthEdge - 100f), 0f, 40f, 350f));
            yield return null;
            yield return Drag(new float2(0f, -_h.ScreenSize.y * 0.4f), 10);
            yield return _h.Settle();
            var focus = Rig.View.Focus;
            Assert.That(focus.y, Is.GreaterThan(FootNorthEdge + 100f), $"{focus} kept moving uphill past z = 1350 m");
            Assert.IsFalse(_h.PlayArea.Contains(focus), $"{focus} is in land that is not yet bought");
        }

        [UnityTest]
        public IEnumerator PanTowardsTheValley()
        {
            Rig.SetView(new CameraView(new float2(1980f, 1000f), 0f, 40f, 350f));
            yield return null;
            for (var i = 0; i < 300; i++)
            {
                Rig.KeyPan(new float2(0f, -1f), 1f / 30f);
                Rig.Step(1f / 30f);
            }

            yield return _h.Settle();
            Assert.That(Rig.View.Focus.y, Is.EqualTo(Rig.MapEdgeMargin).Within(0.05f), "kept moving south until the map edge");
        }

        [UnityTest]
        public IEnumerator ADiagonalDragPastTheStartArea_IsNotHeldAtItsEdge()
        {
            Rig.SetView(new CameraView(new float2(1900f, FootNorthEdge - 1f), 0f, 40f, 350f));
            yield return null;
            var before = Rig.View.Focus;
            // Down and to the left: the view moves north-east.
            yield return Drag(new float2(-_h.ScreenSize.x * 0.2f, -_h.ScreenSize.y * 0.2f), 2);
            yield return _h.Settle();
            Assert.That(Rig.View.Focus.y, Is.GreaterThan(FootNorthEdge + 20f), "moved north past the start area");
            Assert.That(Rig.View.Focus.x, Is.GreaterThan(before.x + 20f), "and east");
        }

        [UnityTest]
        public IEnumerator RevealingAnArea_DoesNotChangeWhereTheCameraMayGo()
        {
            Rig.SetView(new CameraView(new float2(2048f, 1600f), 0f, 40f, 350f));
            yield return _h.Settle();
            Assert.That(Rig.View.Focus.y, Is.EqualTo(1600f).Within(0.05f), "unrevealed land is open to the camera");
            Assert.IsTrue(_h.PlayArea.Reveal("lower-slopes"));
            yield return _h.Settle();
            Assert.That(Rig.View.Focus.y, Is.EqualTo(1600f).Within(0.05f), "revealing moves nothing");
        }
    }
}
#endif
