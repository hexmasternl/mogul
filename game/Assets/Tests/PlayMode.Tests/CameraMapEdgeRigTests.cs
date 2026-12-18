#if UNITY_EDITOR
using System.Collections;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// The camera rig keeps its focus on the map, inside the map-edge margin, and turns freely
    /// (camera-navigation "The focus stays on the map" and "The camera roams the whole map", game-camera-free-movement 2.2).
    /// </summary>
    public sealed class CameraMapEdgeRigTests
    {
        private const float Margin = 100f;
        private const float FarEdge = 4096f - Margin; // 3,996 m on the 4,096 m map

        private CameraRigHarness _h;

        [UnitySetUp]
        public IEnumerator BuildTheRig()
        {
            _h = CameraRigHarness.Create(withInput: false);
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator RemoveTheRig()
        {
            _h?.Dispose();
            _h = null;
            yield return null;
        }

        private IEnumerator KeyPan(float2 move, int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                _h.Rig.KeyPan(move, 1f / 30f);
                _h.Rig.Step(1f / 30f);
            }

            yield return _h.Settle();
        }

        [UnityTest]
        public IEnumerator TheMapSize_ComesFromTheLoadedMap_AndTheMarginFromTheSettings()
        {
            Assert.That(_h.Rig.MapSize.x, Is.EqualTo(4096f).Within(0.5f));
            Assert.That(_h.Rig.MapSize.y, Is.EqualTo(4096f).Within(0.5f));
            Assert.That(_h.Rig.MapEdgeMargin, Is.EqualTo(Margin));
            yield return null;
        }

        [UnityTest]
        public IEnumerator AViewOffTheMap_IsBroughtOntoIt_WithItsHeading()
        {
            _h.Rig.SetView(new CameraView(new float2(-50f, 5000f), 135f, 30f, 450f));
            yield return null;
            var view = _h.Rig.View;
            Assert.That(view.Focus.x, Is.EqualTo(Margin).Within(0.01f), "focus x");
            Assert.That(view.Focus.y, Is.EqualTo(FarEdge).Within(0.01f), "focus z");
            Assert.That(view.Heading, Is.EqualTo(135f).Within(0.01f), "the heading is never clamped");
        }

        [UnityTest]
        public IEnumerator StopAtTheSouthEdge()
        {
            _h.Rig.SetView(new CameraView(new float2(1980f, 400f), 0f, 25f, 450f));
            yield return KeyPan(new float2(0f, -1f), 120);
            Assert.That(_h.Rig.View.Focus.y, Is.EqualTo(Margin).Within(0.05f), "stops at z = 100 m");
            Assert.That(_h.Rig.View.Focus.x, Is.EqualTo(1980f).Within(0.5f));
        }

        [UnityTest]
        public IEnumerator SlideAlongTheEdge()
        {
            _h.Rig.SetView(new CameraView(new float2(3000f, Margin), 0f, 25f, 450f));
            yield return null;
            // Right and back at heading 0: south-east, against the south edge.
            yield return KeyPan(new float2(1f, -1f), 30);
            Assert.That(_h.Rig.View.Focus.y, Is.EqualTo(Margin).Within(0.05f), "held at z = 100 m");
            Assert.That(_h.Rig.View.Focus.x, Is.GreaterThan(3100f), "slid east along the edge");

            yield return KeyPan(new float2(1f, -1f), 240);
            Assert.That(_h.Rig.View.Focus.x, Is.EqualTo(FarEdge).Within(0.05f), "reaches the east edge at x = 3,996 m");
            Assert.That(_h.Rig.View.Focus.y, Is.EqualTo(Margin).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator ZoomTowardsAPointBeyondTheEdge()
        {
            // At the west edge, looking west over the land beyond the map.
            _h.Rig.SetView(new CameraView(new float2(Margin, 2000f), 270f, 30f, 600f));
            yield return _h.Settle();
            var distance = _h.Rig.View.Distance;
            var beyond = _h.ScreenSize * new float2(0.4f, 0.7f);
            _h.Rig.ZoomAt(beyond, 2f);
            yield return _h.Settle();
            Assert.That(_h.Rig.View.Focus.x, Is.EqualTo(Margin).Within(0.05f), "the focus stays at x = 100 m");
            Assert.That(_h.Rig.View.Distance, Is.LessThan(distance - 1f), "the distance still shrinks");
        }

        [UnityTest]
        public IEnumerator MarginFromTheSettings()
        {
            _h.Settings.MapEdgeMargin = 0f;
            _h.Rig.SetView(new CameraView(new float2(1980f, 300f), 0f, 25f, 450f));
            yield return KeyPan(new float2(0f, -1f), 120);
            Assert.That(_h.Rig.View.Focus.y, Is.EqualTo(0f).Within(0.05f), "stops at z = 0 m");
        }

        [UnityTest]
        public IEnumerator FullTurnFromTheStart()
        {
            _h.Rig.SetView(_h.Settings.StartView);
            yield return _h.Settle();
            foreach (var (turn, expected) in new[] { (30f, 30f), (150f, 180f), (180f, 0f) })
            {
                _h.Rig.Rotate(turn);
                yield return _h.Settle();
                Assert.That(math.abs(CameraRigMath.DeltaHeading(_h.Rig.View.Heading, expected)), Is.LessThan(0.05f), $"{_h.Rig.View.Heading}° after turning to {expected}°");
            }
        }

        [UnityTest]
        public IEnumerator ATwoFingerTwist_TurnsPastTheOldArc()
        {
            _h.Rig.SetView(_h.Settings.StartView);
            yield return _h.Settle();
            var centre = _h.ScreenSize * 0.5f;
            Assert.IsTrue(_h.Rig.BeginDrag(centre), "grab the ground");
            for (var i = 0; i < 9; i++)
            {
                _h.Rig.Gesture(centre, 1f, 10f);
                yield return null;
            }

            _h.Rig.EndDrag();
            yield return _h.Settle();
            Assert.That(math.abs(CameraRigMath.DeltaHeading(_h.Rig.View.Heading, 90f)), Is.LessThan(0.5f), $"turned to {_h.Rig.View.Heading}°");
        }

        [UnityTest]
        public IEnumerator IgnoreLimits_LiftsTheMapEdge_AndTurningItOffBringsTheFocusBack()
        {
            _h.Rig.IgnoreLimits = true;
            _h.Rig.SetView(new CameraView(new float2(-500f, 2000f), 270f, 25f, 450f));
            yield return null;
            Assert.That(_h.Rig.View.Focus.x, Is.EqualTo(-500f).Within(0.01f), "the view goes beyond the map");

            _h.Rig.IgnoreLimits = false;
            yield return _h.Settle();
            Assert.That(_h.Rig.View.Focus.x, Is.EqualTo(Margin).Within(0.05f), "back inside the margin");
        }
    }
}
#endif
