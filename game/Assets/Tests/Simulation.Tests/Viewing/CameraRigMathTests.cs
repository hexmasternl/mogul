using System;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Viewing
{
    /// <summary>The orbit camera's maths (navigation tasks 1.1–1.3).</summary>
    public sealed class CameraRigMathTests
    {
        private static readonly CameraLimits Limits = CameraLimits.Default;
        private static readonly ScreenFrame Frame = new ScreenFrame(new float2(1920f, 1080f), 50f);

        // --- 1.1 ------------------------------------------------------------------------------------------------

        [TestCase(0f, 30f, 350f)]
        [TestCase(90f, 45f, 120f)]
        [TestCase(225f, 15f, 1800f)]
        [TestCase(359f, 80f, 40f)]
        public void TheCameraIsAtDistanceFromTheFocus_AtTheHeadingAndPitch(float heading, float pitch, float distance)
        {
            var view = new CameraView(new float2(1000f, 2000f), heading, pitch, distance);
            var focus = CameraRigMath.FocusPoint(view, 37f);
            var camera = CameraRigMath.CameraPosition(view, 37f);
            Assert.That(math.distance(camera, focus), Is.EqualTo(distance).Within(distance * 1e-5f));

            var offset = camera - focus;
            Assert.That(math.degrees(math.asin(offset.y / distance)), Is.EqualTo(pitch).Within(0.01f), "pitch below the horizon");
            // The camera stands behind the focus: looking along the heading means the focus is in that direction.
            var look = -offset.xz;
            var lookHeading = CameraRigMath.WrapHeading(math.degrees(math.atan2(look.x, look.y)));
            Assert.That(math.abs(CameraRigMath.DeltaHeading(lookHeading, heading)), Is.LessThan(0.01f), "heading");
        }

        [Test]
        public void HeadingZeroLooksNorth_AndNinetyLooksEast()
        {
            Assert.That(CameraRigMath.Forward(0f, 0f).z, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(CameraRigMath.Forward(90f, 0f).x, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(CameraRigMath.Up(37f, 20f).y, Is.GreaterThan(0.9f), "up is up");
            Assert.That(CameraRigMath.Right(0f).x, Is.EqualTo(1f).Within(1e-5f), "right of north is east");
        }

        [Test]
        public void HeadingWrapsPast360()
        {
            var view = new CameraView(float2.zero, 359f, 30f, 100f);
            Assert.That(CameraRigMath.Orbit(view, 2f).Heading, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(CameraRigMath.Orbit(view, -720f).Heading, Is.EqualTo(359f).Within(1e-3f));
            Assert.That(CameraRigMath.DeltaHeading(350f, 10f), Is.EqualTo(20f).Within(1e-3f), "shortest arc");
            Assert.That(CameraRigMath.DeltaHeading(10f, 350f), Is.EqualTo(-20f).Within(1e-3f), "shortest arc");
        }

        [Test]
        public void DistanceAndPitchNeverLeaveTheLimits()
        {
            var random = new Unity.Mathematics.Random(7);
            var distance = 350f;
            var offset = 0f;
            for (var i = 0; i < 2000; i++)
            {
                var k = random.NextFloat(0.2f, 5f);
                distance *= CameraRigMath.ClampZoomFactor(distance, k, Limits);
                offset = CameraRigMath.Tilt(offset, random.NextFloat(-60f, 60f), distance, Limits);
                var pitch = CameraRigMath.EffectivePitch(distance, offset, Limits);
                Assert.That(distance, Is.InRange(Limits.MinDistance - 1e-3f, Limits.MaxDistance + 1e-3f));
                Assert.That(pitch, Is.InRange(Limits.MinPitch - 1e-3f, Limits.MaxPitch + 1e-3f));
            }
        }

        [Test]
        public void TiltingPastALimit_StopsThere_AndRespondsAtOnceWhenTurned()
        {
            var offset = CameraRigMath.Tilt(0f, -200f, 350f, Limits);
            Assert.That(CameraRigMath.EffectivePitch(350f, offset, Limits), Is.EqualTo(Limits.MinPitch).Within(1e-3f));
            offset = CameraRigMath.Tilt(offset, 5f, 350f, Limits);
            Assert.That(CameraRigMath.EffectivePitch(350f, offset, Limits), Is.EqualTo(Limits.MinPitch + 5f).Within(1e-3f));
        }

        [Test]
        public void PitchFollowsZoom_FlatterAtTheMinimumDistance()
        {
            var near = CameraRigMath.EffectivePitch(Limits.MinDistance, 0f, Limits);
            var far = CameraRigMath.EffectivePitch(Limits.MaxDistance, 0f, Limits);
            Assert.That(near, Is.LessThan(far));
            Assert.That(near, Is.EqualTo(Limits.PitchAtMinDistance).Within(1e-3f));
            Assert.That(far, Is.EqualTo(Limits.PitchAtMaxDistance).Within(1e-3f));

            // The tilt offset stays on top of the base.
            Assert.That(CameraRigMath.EffectivePitch(Limits.MinDistance, 10f, Limits), Is.EqualTo(near + 10f).Within(1e-3f));

            var off = Limits;
            off.PitchFollowsZoom = false;
            Assert.That(CameraRigMath.EffectivePitch(Limits.MinDistance, 40f, off), Is.EqualTo(CameraRigMath.EffectivePitch(Limits.MaxDistance, 40f, off)));
        }

        [Test]
        public void ZoomLevelIsLogScale_ZeroAtMaximumAndOneAtMinimum()
        {
            Assert.That(CameraRigMath.ZoomLevel(Limits.MaxDistance, Limits), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(CameraRigMath.ZoomLevel(Limits.MinDistance, Limits), Is.EqualTo(1f).Within(1e-5f));
            var middle = math.sqrt(Limits.MinDistance * Limits.MaxDistance);
            Assert.That(CameraRigMath.ZoomLevel(middle, Limits), Is.EqualTo(0.5f).Within(1e-4f));
        }

        // --- 1.2 ------------------------------------------------------------------------------------------------

        private static float Flat(float2 _) => 0f;

        private static float Slope(float2 p) => 0.25f * p.y + 30f * math.sin(p.x * 0.01f);

        [Test]
        public void AfterA300PixelPan_TheAnchorIsUnderThePointer()
        {
            var view = new CameraView(new float2(1000f, 1000f), 30f, 40f, 400f);
            const float focusY = 12f;
            Func<float2, float> ground = Slope;
            var start = new float2(800f, 500f);
            CameraRigMath.ScreenRay(view, focusY, start, Frame, out var origin, out var direction);
            Assert.IsTrue(CameraRigMath.RaycastGround(origin, direction, ground, out var anchor));

            for (var dx = 10f; dx <= 300f; dx += 10f)
            {
                view = CameraRigMath.Pan(view, focusY, anchor, start + new float2(dx, dx * 0.3f), Frame);
            }

            var pointer = start + new float2(300f, 90f);
            Assert.IsTrue(CameraRigMath.WorldToScreen(view, focusY, anchor, Frame, out var screen));
            Assert.That(math.distance(screen, pointer), Is.LessThan(2f), $"anchor at {screen}, pointer at {pointer}");
            Assert.That(view.Focus.x, Is.LessThan(1000f), "dragging right moves the view west at heading 30°");
        }

        [Test]
        public void AfterAZoomStep_TheAnchorIsUnderThePointer()
        {
            Func<float2, float> ground = Slope;
            var view = new CameraView(new float2(1500f, 800f), 20f, 0f, 600f);
            const float tilt = 3f;
            view.Pitch = CameraRigMath.EffectivePitch(view.Distance, tilt, Limits);
            var pointer = new float2(1300f, 350f);
            for (var step = 0; step < 6; step++)
            {
                var focusY = ground(view.Focus);
                CameraRigMath.ScreenRay(view, focusY, pointer, Frame, out var origin, out var direction);
                Assert.IsTrue(CameraRigMath.RaycastGround(origin, direction, ground, out var anchor));
                var before = view.Distance;
                view = CameraRigMath.ZoomAbout(view, focusY, tilt, ground, anchor, pointer, Frame, 0.85f, Limits);
                Assert.That(view.Distance / before, Is.EqualTo(0.85f).Within(0.03f), "about one notch (the focus slides onto the ground)");
                Assert.That(view.Pitch, Is.EqualTo(CameraRigMath.EffectivePitch(before * 0.85f, tilt, Limits)).Within(0.01f), "the pitch follows the zoom");
                Assert.IsTrue(CameraRigMath.WorldToScreen(view, ground(view.Focus), anchor, Frame, out var screen));
                Assert.That(math.distance(screen, pointer), Is.LessThan(1f), $"step {step}: anchor at {screen}, pointer at {pointer}");
            }
        }

        [Test]
        public void ZoomFactorIsClampedToTheLimits()
        {
            var view = new CameraView(new float2(500f, 500f), 0f, 30f, 45f);
            var anchor = new float3(520f, 0f, 520f);
            view = CameraRigMath.ZoomAbout(view, 0f, 0f, Flat, anchor, new float2(960f, 540f), Frame, 0.5f, Limits);
            Assert.That(view.Distance, Is.EqualTo(Limits.MinDistance).Within(1e-3f));
        }

        [Test]
        public void ARayAboveTheHorizon_LeavesTheViewUnchanged()
        {
            var view = new CameraView(new float2(1000f, 1000f), 0f, 15f, 400f);
            var anchor = new float3(1000f, 0f, 1000f);
            var top = new float2(960f, 1079f); // 15° pitch, 25° half field of view: the top row looks up
            var panned = CameraRigMath.Pan(view, 0f, anchor, top, Frame);
            Assert.That(panned, Is.EqualTo(view));
        }

        [Test]
        public void ScreenRayAndProjectionAgree()
        {
            var view = new CameraView(new float2(300f, 400f), 123f, 33f, 250f);
            var point = new float2(1700f, 200f);
            CameraRigMath.ScreenRay(view, 5f, point, Frame, out var origin, out var direction);
            Assert.IsTrue(CameraRigMath.WorldToScreen(view, 5f, origin + direction * 300f, Frame, out var back));
            Assert.That(math.distance(back, point), Is.LessThan(0.01f));
            Assert.IsTrue(CameraRigMath.WorldToScreen(view, 5f, CameraRigMath.FocusPoint(view, 5f), Frame, out var centre));
            Assert.That(math.distance(centre, Frame.Size * 0.5f), Is.LessThan(0.01f), "the focus is at the screen centre");
        }

        // --- 1.3 ------------------------------------------------------------------------------------------------

        /// <summary>A 70 m ridge running east–west 150 m south of the origin, and a 75 m knoll 290 m south.</summary>
        private static float Ridge(float2 p) =>
            70f * math.exp(-math.pow((p.y + 150f) / 40f, 2f)) + 75f * math.exp(-math.pow((p.y + 290f) / 30f, 2f));

        [Test]
        public void ClearanceRaisesThePitch_UntilTheCameraIsAboveTheRidge()
        {
            var view = new CameraView(float2.zero, 0f, 15f, 300f); // looking north: the camera is south, behind the ridge
            const float focusY = 0f;
            Assert.IsFalse(CameraRigMath.IsClear(view, focusY, Ridge, Limits.Clearance), "the low view is blocked");

            var pitch = CameraRigMath.ApplyClearance(view, focusY, Ridge, Limits.Clearance);
            Assert.That(pitch, Is.GreaterThan(view.Pitch));
            Assert.That((pitch - view.Pitch) / CameraRigMath.ClearanceStep, Is.LessThanOrEqualTo(CameraRigMath.ClearanceIterations));
            var raised = view;
            raised.Pitch = pitch;
            var camera = CameraRigMath.CameraPosition(raised, focusY);
            Assert.That(camera.y - Ridge(camera.xz), Is.GreaterThanOrEqualTo(Limits.Clearance));
            Assert.IsTrue(CameraRigMath.IsClear(raised, focusY, Ridge, Limits.Clearance));
            Assert.That(math.distance(camera, CameraRigMath.FocusPoint(raised, focusY)), Is.EqualTo(300f).Within(0.01f), "distance kept");
        }

        [Test]
        public void ClearanceLeavesTheTiltOffset_SoTheViewDropsBackOnOpenGround()
        {
            const float distance = 300f;
            var offset = CameraRigMath.TiltOffsetFor(15f, distance, Limits);
            var view = new CameraView(float2.zero, 0f, CameraRigMath.EffectivePitch(distance, offset, Limits), distance);
            var blocked = CameraRigMath.ApplyClearance(view, 0f, Ridge, Limits.Clearance);
            Assert.That(blocked, Is.GreaterThan(view.Pitch));
            Assert.That(CameraRigMath.EffectivePitch(distance, offset, Limits), Is.EqualTo(view.Pitch), "the stored offset still gives the player's pitch");
            Assert.That(CameraRigMath.ApplyClearance(view, 0f, Flat, Limits.Clearance), Is.EqualTo(view.Pitch), "open ground: no raise");
        }
    }
}
