#if UNITY_EDITOR
using System.Collections;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>camera-navigation "Follow a target" (game-play-visitor-inspect task 4.1).</summary>
    public sealed class CameraFollowTests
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

        private static readonly float2 Start = new float2(2048f, 900f);

        /// <summary>A skier moving 10 m/s north; returns the focus after <paramref name="seconds"/> at <paramref name="fps"/>.</summary>
        private float2 Run(float fps, float seconds)
        {
            var rig = _h.Rig;
            rig.SetView(new CameraView(Start, 0f, 40f, 300f));
            var t = 0f;
            rig.Follow(() => Start + new float2(0f, 10f * t));
            var frames = (int)(seconds * fps);
            for (var i = 0; i < frames; i++)
            {
                t += 1f / fps;
                rig.Step(1f / fps);
            }

            return rig.View.Focus;
        }

        [UnityTest]
        public IEnumerator TheFocusConverges_OnAMovingTarget_At30And144FpsAlike()
        {
            yield return null;
            var slow = Run(30f, 4f);
            var fast = Run(144f, 4f);
            Assert.That(math.distance(slow, fast), Is.LessThan(1.5f), $"{slow} at 30 fps, {fast} at 144 fps");
            var target = Start + new float2(0f, 40f);
            Assert.That(math.distance(fast, target), Is.LessThan(3f), "the skier stays near the centre of the view");
        }

        [UnityTest]
        public IEnumerator ZoomAndRotate_KeepFollowing_AndAPanEndsIt()
        {
            yield return null;
            var rig = _h.Rig;
            rig.SetView(new CameraView(Start, 0f, 40f, 300f));
            var ended = 0;
            rig.FollowEnded += () => ended++;
            rig.Follow(() => Start + new float2(30f, 0f));
            rig.Zoom(2f);
            rig.Rotate(20f);
            for (var i = 0; i < 60; i++)
            {
                rig.Step(1f / 60f);
            }

            Assert.IsTrue(rig.IsFollowing, "zoom and rotate keep following");
            Assert.That(math.distance(rig.View.Focus, Start + new float2(30f, 0f)), Is.LessThan(1f));

            rig.KeyPan(new float2(1f, 0f), 1f / 60f);
            Assert.IsFalse(rig.IsFollowing, "a pan ends following");
            Assert.AreEqual(1, ended);
            var held = rig.TargetView.Focus;
            for (var i = 0; i < 30; i++)
            {
                rig.Step(1f / 60f);
            }

            Assert.That(math.distance(rig.TargetView.Focus, held), Is.LessThan(0.01f), "the camera stays where it is");
        }

        [UnityTest]
        public IEnumerator ATargetThatReturnsNothing_EndsFollowing_AndTheRegistryHoldsTheRig()
        {
            yield return null;
            Assert.That(CameraFollow.Current, Is.SameAs(_h.Rig));
            _h.Rig.Follow(() => null);
            _h.Rig.Step(1f / 60f);
            Assert.IsFalse(_h.Rig.IsFollowing);
        }
    }
}
#endif
