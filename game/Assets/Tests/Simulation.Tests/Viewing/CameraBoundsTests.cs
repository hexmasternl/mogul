using Mogul.Presentation.Viewing;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Viewing
{
    /// <summary>The camera's focus rectangle and heading arc for the current stage of a level.</summary>
    public sealed class CameraBoundsTests
    {
        private static readonly CameraBounds Start = CameraBounds.Start;

        [Test]
        public void TheStartBounds_AreTheInitialLevelSetup()
        {
            Assert.That(Start.FocusMin, Is.EqualTo(new float2(1800f, 420f)));
            Assert.That(Start.FocusMax, Is.EqualTo(new float2(2200f, 1350f)));
            Assert.That(Start.HeadingFrom, Is.EqualTo(340f));
            Assert.That(Start.HeadingTo, Is.EqualTo(20f));
            Assert.That(Start.HeadingArc, Is.EqualTo(40f).Within(1e-4f));
        }

        [TestCase(1980f, 1000f, 1980f, 1000f)]
        [TestCase(1700f, 1000f, 1800f, 1000f)]
        [TestCase(2300f, 1000f, 2200f, 1000f)]
        [TestCase(1980f, 380f, 1980f, 420f)]
        [TestCase(1980f, 465f, 1980f, 465f)]
        [TestCase(1980f, 850f, 1980f, 850f)]
        [TestCase(1980f, 1200f, 1980f, 1200f)]
        [TestCase(1980f, 1500f, 1980f, 1350f)]
        [TestCase(0f, 0f, 1800f, 420f)]
        [TestCase(4000f, 4000f, 2200f, 1350f)]
        public void TheFocus_IsClampedToTheRectangle(float x, float z, float expectedX, float expectedZ)
        {
            var clamped = Start.ClampFocus(new float2(x, z));
            Assert.That(clamped.x, Is.EqualTo(expectedX).Within(1e-3f));
            Assert.That(clamped.y, Is.EqualTo(expectedZ).Within(1e-3f));
            Assert.IsTrue(Start.ContainsFocus(clamped));
        }

        [Test]
        public void TheDefaultStartView_LiesInsideTheStartBounds()
        {
            var focus = CameraSettingsAsset.DefaultStartView.Focus;
            Assert.That(focus, Is.EqualTo(new float2(1980f, 1000f)));
            Assert.IsTrue(Start.ContainsFocus(focus));
            var settings = UnityEngine.ScriptableObject.CreateInstance<CameraSettingsAsset>();
            try
            {
                Assert.IsTrue(settings.StartBounds.ContainsFocus(settings.StartView.Focus), "the settings' field defaults");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(settings);
            }
        }

        [TestCase(0f, 0f)]
        [TestCase(10f, 10f)]
        [TestCase(20f, 20f)]
        [TestCase(340f, 340f)]
        [TestCase(355.5f, 355.5f)]
        [TestCase(360f, 0f)]
        [TestCase(-10f, 350f)]
        [TestCase(30f, 20f)]
        [TestCase(150f, 20f)]
        [TestCase(170f, 20f)]
        [TestCase(190f, 340f)]
        [TestCase(330f, 340f)]
        [TestCase(380f, 20f)]
        public void TheHeading_StaysOnTheArc_AtTheNearerEnd(float heading, float expected)
        {
            var clamped = Start.ClampHeading(heading);
            Assert.That(math.abs(CameraRigMath.DeltaHeading(clamped, expected)), Is.LessThan(1e-3f), $"{heading}° → {clamped}°");
            Assert.IsTrue(Start.ContainsHeading(clamped));
        }

        [TestCase(-5000f, 123f)]
        [TestCase(5000f, 271f)]
        public void Unbounded_ChangesNothing(float x, float heading)
        {
            var bounds = CameraBounds.Unbounded;
            Assert.IsTrue(bounds.AnyHeading);
            Assert.That(bounds.ClampFocus(new float2(x, -x)), Is.EqualTo(new float2(x, -x)));
            Assert.That(bounds.ClampHeading(heading), Is.EqualTo(heading).Within(1e-4f));
        }

        [Test]
        public void AnArcThatDoesNotCrossNorth_ClampsToo()
        {
            var bounds = new CameraBounds { FocusMin = float2.zero, FocusMax = new float2(100f, 100f), HeadingFrom = 90f, HeadingTo = 180f };
            Assert.That(bounds.ClampHeading(120f), Is.EqualTo(120f).Within(1e-4f));
            Assert.That(bounds.ClampHeading(60f), Is.EqualTo(90f).Within(1e-4f));
            Assert.That(bounds.ClampHeading(200f), Is.EqualTo(180f).Within(1e-4f));
            Assert.That(bounds.ClampHeading(300f), Is.EqualTo(180f).Within(1e-4f), "300° is 120° past the end, 150° before the start");
        }
    }
}
