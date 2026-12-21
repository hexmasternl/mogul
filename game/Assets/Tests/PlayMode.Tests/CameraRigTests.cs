#if UNITY_EDITOR
using System.Collections;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The camera rig on the base map (navigation task 3.2).</summary>
    public sealed class CameraRigTests
    {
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

        [UnityTest]
        public IEnumerator TheRigStartsAtTheStartView_AndDrivesTheMainCamera()
        {
            var start = _h.Settings.StartView;
            var view = _h.Rig.View;
            Assert.That(math.distance(view.Focus, start.Focus), Is.LessThan(1f), "focus");
            Assert.That(math.abs(CameraRigMath.DeltaHeading(view.Heading, start.Heading)), Is.LessThan(0.5f), "heading");
            Assert.That(view.Pitch, Is.EqualTo(start.Pitch).Within(0.5f), "pitch");
            Assert.That(view.Distance, Is.EqualTo(start.Distance).Within(1f), "distance");
            Assert.That(CameraControls.Current, Is.SameAs(_h.Rig));
            Assert.That(CameraRig.Current, Is.SameAs(_h.Rig));

            yield return null;
            var expected = (Vector3)_h.Rig.CameraPosition;
            Assert.That(Vector3.Distance(_h.Output.transform.position, expected), Is.LessThan(0.05f), "the Brain puts the main camera where the rig is");
            Assert.That(_h.Output.fieldOfView, Is.EqualTo(50f).Within(0.01f));
            var focus = (Vector3)_h.Rig.FocusPosition;
            var onScreen = _h.Output.WorldToViewportPoint(focus);
            Assert.That(onScreen.x, Is.EqualTo(0.5f).Within(0.001f), "the focus is at the screen centre");
            Assert.That(onScreen.y, Is.EqualTo(0.5f).Within(0.001f), "the focus is at the screen centre");
        }

        [UnityTest]
        public IEnumerator TheSameZoomAt30And144Fps_GivesTheSameDistance()
        {
            yield return null;
            var rig = _h.Rig;
            var start = _h.Settings.StartView;

            float Run(float fps, float seconds)
            {
                rig.SetView(start);
                rig.Zoom(3f);
                var frames = Mathf.RoundToInt(seconds * fps);
                for (var i = 0; i < frames; i++)
                {
                    rig.Step(1f / fps);
                }

                return rig.View.Distance;
            }

            foreach (var seconds in new[] { 1f / 6f, 1f / 3f, 1f }) // whole frames at both rates
            {
                var slow = Run(30f, seconds);
                var fast = Run(144f, seconds);
                Assert.That(math.abs(slow - fast) / fast, Is.LessThan(0.01f), $"after {seconds} s: {slow} m at 30 fps, {fast} m at 144 fps");
            }

            Assert.That(rig.View.Distance, Is.EqualTo(start.Distance * math.pow(_h.Settings.ScrollStep, 3f)).Within(0.5f), "three notches");
            Assert.That(rig.View.Distance, Is.LessThan(start.Distance));
        }

        [UnityTest]
        public IEnumerator TheFocusAltitudeFollowsTheTerrain()
        {
            var rig = _h.Rig;
            yield return _h.Settle();
            Assert.That(rig.FocusY, Is.EqualTo(rig.GroundY(rig.View.Focus)).Within(0.05f));

            // From the valley floor onto the apron (spec "Focus point follows the ground").
            rig.SetView(new CameraView(new float2(2048f, 300f), 0f, 40f, 300f));
            var valley = rig.FocusY;
            for (var i = 0; i < 120; i++)
            {
                rig.KeyPan(new float2(0f, 1f), 1f / 60f);
                yield return null;
            }

            yield return _h.Settle();
            Assert.That(rig.View.Focus.y, Is.GreaterThan(750f), "moved north onto the apron");
            Assert.That(rig.FocusY, Is.EqualTo(rig.GroundY(rig.View.Focus)).Within(0.05f));
            Assert.That(Mogul.Simulation.Terrain.MapProfile.Base.FromWorldY(rig.FocusY), Is.EqualTo(_h.Loader.Heights.AltitudeAt(rig.View.Focus.x, rig.View.Focus.y)).Within(0.05f));
            Assert.That(rig.FocusY, Is.Not.EqualTo(valley).Within(2f), "the altitude changed with the ground");
        }

        [UnityTest]
        public IEnumerator OrbitingAtTheFootOfASteepSlope_TheCameraStaysAboveTheClearance()
        {
            var rig = _h.Rig;
            var heights = _h.Loader.Heights;
            var clearance = _h.Settings.Limits.Clearance;

            // The point in the start area with the steepest rise within 250 m to the north.
            var foot = float2.zero;
            var best = float.MinValue;
            for (var z = 200f; z <= 1040f; z += 20f)
            {
                for (var x = 1460f; x <= 2640f; x += 20f)
                {
                    var rise = heights.AltitudeAt(x, z + 250f) - heights.AltitudeAt(x, z);
                    if (rise > best && _h.PlayArea.Contains(new float2(x, z)))
                    {
                        best = rise;
                        foot = new float2(x, z);
                    }
                }
            }

            Assert.That(best, Is.GreaterThan(60f), "there is a slope above the apron");
            rig.SetView(new CameraView(foot, 0f, _h.Settings.Limits.MinPitch, 300f));
            rig.Tilt(-90f); // flattest the limits allow
            var raised = 0f;
            var lowest = float.MaxValue;
            for (var i = 0; i < 360; i++)
            {
                rig.Rotate(2f);
                rig.Step(1f / 60f);
                var camera = rig.CameraPosition;
                lowest = math.min(lowest, camera.y - rig.GroundY(camera.xz));
                raised = math.max(raised, rig.ClearanceRaise);
                yield return null;
            }

            Assert.That(lowest, Is.GreaterThanOrEqualTo(clearance - 0.01f), "lowest clearance while orbiting");
            Assert.That(raised, Is.GreaterThan(1f), "the slope made the rig raise the camera");
            Assert.That(rig.TargetView.Pitch, Is.EqualTo(_h.Settings.Limits.MinPitch).Within(0.01f), "the player's tilt is kept");
        }

        [UnityTest]
        public IEnumerator ResetHeading_TurnsBackToNorth_WithinASecond_WithoutMovingTheFocus()
        {
            var rig = _h.Rig;
            rig.SetView(new CameraView(_h.Settings.StartView.Focus, 135f, 40f, 350f));
            var focus = rig.View.Focus;
            rig.ResetHeading();
            var seconds = 0f;
            while (seconds < 1f)
            {
                yield return null;
                seconds += Time.unscaledDeltaTime;
            }

            Assert.That(math.abs(CameraRigMath.DeltaHeading(rig.View.Heading, 0f)), Is.LessThan(0.5f));
            Assert.That(math.distance(rig.View.Focus, focus), Is.LessThan(0.01f));
        }
    }
}
#endif
