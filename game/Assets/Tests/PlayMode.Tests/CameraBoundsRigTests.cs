#if UNITY_EDITOR
using System.Collections;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The camera rig keeps its focus and heading inside the start bounds of a new level.</summary>
    public sealed class CameraBoundsRigTests
    {
        private CameraRigHarness _h;

        [UnitySetUp]
        public IEnumerator BuildTheRig()
        {
            _h = CameraRigHarness.Create(withInput: false);
            _h.Rig.Bounds = _h.Settings.StartBounds;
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

        private CameraBounds Bounds => _h.Settings.StartBounds;

        [UnityTest]
        public IEnumerator AViewOutsideTheBounds_IsBroughtInside()
        {
            _h.Rig.SetView(new CameraView(new float2(1500f, 300f), 90f, 30f, 450f));
            yield return null;
            var view = _h.Rig.View;
            Assert.That(view.Focus.x, Is.EqualTo(Bounds.FocusMin.x).Within(0.01f), "focus x");
            Assert.That(view.Focus.y, Is.EqualTo(Bounds.FocusMin.y).Within(0.01f), "focus z");
            Assert.That(math.abs(CameraRigMath.DeltaHeading(view.Heading, Bounds.HeadingTo)), Is.LessThan(0.01f), "heading");
        }

        [UnityTest]
        public IEnumerator PanningPastAnEdge_StopsAtTheEdge()
        {
            _h.Rig.SetView(new CameraView(new float2(2000f, 1000f), 0f, 25f, 450f));
            for (var i = 0; i < 120; i++)
            {
                _h.Rig.KeyPan(new float2(1f, 1f), 1f / 30f);
                _h.Rig.Step(1f / 30f);
            }

            yield return _h.Settle();
            var focus = _h.Rig.View.Focus;
            Assert.That(focus.x, Is.EqualTo(Bounds.FocusMax.x).Within(0.05f), "east edge");
            Assert.That(focus.y, Is.EqualTo(Bounds.FocusMax.y).Within(0.05f), "north edge");
        }

        [UnityTest]
        public IEnumerator PanningSouthInANewGame_StopsAt420m()
        {
            Assert.That(Bounds.FocusMin.y, Is.EqualTo(420f), "the committed start bounds reach z = 420 m, past the main road");
            _h.Rig.SetView(new CameraView(new float2(1980f, 1000f), 0f, 25f, 450f));
            for (var i = 0; i < 720; i++)
            {
                _h.Rig.KeyPan(new float2(0f, -1f), 1f / 30f);
                _h.Rig.Step(1f / 30f);
            }

            yield return _h.Settle();
            Assert.That(_h.Rig.View.Focus.y, Is.EqualTo(420f).Within(0.05f), "south edge");
        }

        [UnityTest]
        public IEnumerator PanningNorthInANewGame_StopsAt1350m()
        {
            Assert.That(Bounds.FocusMax.y, Is.EqualTo(1350f), "the committed start bounds reach z = 1350 m");
            _h.Rig.SetView(new CameraView(new float2(1980f, 1000f), 0f, 25f, 450f));
            for (var i = 0; i < 480; i++)
            {
                _h.Rig.KeyPan(new float2(0f, 1f), 1f / 30f);
                _h.Rig.Step(1f / 30f);
            }

            yield return _h.Settle();
            Assert.That(_h.Rig.View.Focus.y, Is.EqualTo(1350f).Within(0.05f), "north edge");
        }

        [UnityTest]
        public IEnumerator RotatingPastTheArc_StopsAtItsEnds()
        {
            _h.Rig.SetView(new CameraView(new float2(2000f, 1000f), 0f, 25f, 450f));
            _h.Rig.Rotate(45f);
            yield return _h.Settle();
            Assert.That(math.abs(CameraRigMath.DeltaHeading(_h.Rig.View.Heading, Bounds.HeadingTo)), Is.LessThan(0.05f), $"right: {_h.Rig.View.Heading}°");

            _h.Rig.Rotate(-90f);
            yield return _h.Settle();
            Assert.That(math.abs(CameraRigMath.DeltaHeading(_h.Rig.View.Heading, Bounds.HeadingFrom)), Is.LessThan(0.05f), $"left: {_h.Rig.View.Heading}°");

            _h.Rig.Rotate(10f);
            yield return _h.Settle();
            Assert.That(math.abs(CameraRigMath.DeltaHeading(_h.Rig.View.Heading, 350f)), Is.LessThan(0.05f), $"back inside: {_h.Rig.View.Heading}°");
        }

        [UnityTest]
        public IEnumerator WiderBounds_LetTheCameraFurther()
        {
            var wider = Bounds;
            wider.FocusMax = new float2(2500f, 1500f);
            wider.HeadingFrom = 300f;
            wider.HeadingTo = 60f;
            _h.Rig.Bounds = wider;
            _h.PlayArea.Reveal("lower-slopes"); // the play area still applies
            _h.Rig.SetView(new CameraView(new float2(2000f, 1300f), 45f, 25f, 450f));
            yield return null;
            var view = _h.Rig.View;
            Assert.That(view.Focus.y, Is.EqualTo(1300f).Within(0.01f), "focus");
            Assert.That(view.Heading, Is.EqualTo(45f).Within(0.01f), "heading");
        }

        [UnityTest]
        public IEnumerator IgnoreLimits_LiftsTheBounds()
        {
            _h.Rig.IgnoreLimits = true;
            _h.Rig.SetView(new CameraView(new float2(2000f, 1300f), 90f, 25f, 450f));
            yield return null;
            Assert.That(_h.Rig.View.Heading, Is.EqualTo(90f).Within(0.01f));
            Assert.That(_h.Rig.View.Focus.y, Is.EqualTo(1300f).Within(0.01f));
        }
    }
}
#endif
