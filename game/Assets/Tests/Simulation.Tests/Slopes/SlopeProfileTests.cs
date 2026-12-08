using System;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Slopes;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Slopes
{
    /// <summary>Segments, steepness and colour (game-play-slope-creator task 1.2).</summary>
    public sealed class SlopeProfileTests
    {
        /// <summary>A straight profile of <paramref name="length"/> m whose ground falls by <paramref name="slopeAt"/>(d) degrees at each metre.</summary>
        internal static SlopeProfile Synthetic(int length, Func<float, float> slopeAt, Func<float, float> bump = null)
        {
            var points = new float2[length + 1];
            var heights = new float[length + 1];
            var h = 2000f;
            for (var i = 0; i <= length; i++)
            {
                points[i] = new float2(0f, -i);
                if (i > 0)
                {
                    h -= math.tan(math.radians(slopeAt(i - 0.5f)));
                }

                heights[i] = h + (bump?.Invoke(i) ?? 0f);
            }

            return SlopeProfile.FromPoints(points, heights);
        }

        [TestCase(11.8f, PisteColour.Green)]
        [TestCase(12.2f, PisteColour.Blue)]
        [TestCase(19.8f, PisteColour.Blue)]
        [TestCase(20.2f, PisteColour.Red)]
        [TestCase(27.8f, PisteColour.Red)]
        [TestCase(28.2f, PisteColour.Black)]
        public void ColourBoundariesOnAPlane(float degrees, PisteColour expected)
        {
            var field = TerrainFlattenTests.Field((x, z) => 1000f + z * math.tan(math.radians(degrees)), 601);
            var profile = SlopeProfile.Measure(new[] { new float2(600f, 1000f), new float2(600f, 400f) }, field);
            Assert.That(profile.Colour, Is.EqualTo(expected));
            Assert.That(profile.Steepest.SteepnessDegrees, Is.EqualTo(degrees).Within(0.1f));
            Assert.That(profile.Segments.Length, Is.EqualTo(60));
        }

        [Test]
        public void OneSteepPitchMakesTheSlopeRed()
        {
            var profile = Synthetic(600, d => d >= 400f && d < 440f ? 22f : 8f);
            Assert.That(profile.Colour, Is.EqualTo(PisteColour.Red));
            Assert.That(profile.Steepest.SteepnessDegrees, Is.EqualTo(22f).Within(0.5f));
            Assert.That(profile.Steepest.Middle, Is.InRange(400f, 440f));
            var green = 0;
            foreach (var s in profile.Segments)
            {
                if (s.Colour == PisteColour.Green)
                {
                    green++;
                }
            }

            Assert.That(green, Is.GreaterThan(50), "Segments away from the pitch keep their own colour.");
        }

        [Test]
        public void ShortBumpIsIgnored()
        {
            // A 1.5 m bump over 3 m (well over 20° locally) on an 8° slope.
            var profile = Synthetic(400, d => 8f, i => i >= 200 && i <= 203 ? 1.5f * math.sin((i - 200) / 3f * math.PI) : 0f);
            Assert.That(profile.Colour, Is.EqualTo(PisteColour.Green));
            Assert.That(profile.FirstUphill(), Is.EqualTo(-1f));
        }

        [Test]
        public void UphillStretchIsFound()
        {
            var profile = Synthetic(400, d => d >= 200f && d < 260f ? -4f : 10f);
            Assert.That(profile.FirstUphill(), Is.InRange(170f, 260f));
        }

        [Test]
        public void TooSteepAndLongFlatAreFound()
        {
            Assert.That(Synthetic(300, d => d >= 100f && d < 150f ? 40f : 15f).FirstTooSteep(), Is.GreaterThanOrEqualTo(0));
            Assert.That(Synthetic(300, d => 15f).FirstTooSteep(), Is.EqualTo(-1));
            Assert.That(Synthetic(400, d => d >= 100f && d < 260f ? 1f : 15f).FirstLongFlat(), Is.InRange(100f, 160f));
            Assert.That(Synthetic(400, d => d >= 100f && d < 160f ? 1f : 15f).FirstLongFlat(), Is.EqualTo(-1f));
        }
    }
}
