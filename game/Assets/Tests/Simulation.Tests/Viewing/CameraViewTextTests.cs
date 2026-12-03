using System.Globalization;
using System.Threading;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Viewing
{
    /// <summary>The copy format of a camera view (navigation task 1.4).</summary>
    public sealed class CameraViewTextTests
    {
        [Test]
        public void FormatThenParse_RoundTrips()
        {
            var random = new Random(11);
            for (var i = 0; i < 500; i++)
            {
                var view = new CameraView(random.NextFloat2(0f, 4096f), random.NextFloat(0f, 360f), random.NextFloat(-30f, 89f), random.NextFloat(5f, 5000f));
                var text = CameraViewText.Format(view);
                Assert.IsTrue(CameraViewText.TryParse(text, out var back, out var error), error);
                Assert.That(back.Focus.x, Is.EqualTo(view.Focus.x).Within(0.05f));
                Assert.That(back.Focus.y, Is.EqualTo(view.Focus.y).Within(0.05f));
                Assert.That(back.Heading, Is.EqualTo(view.Heading).Within(0.05f));
                Assert.That(back.Pitch, Is.EqualTo(view.Pitch).Within(0.05f));
                Assert.That(back.Distance, Is.EqualTo(view.Distance).Within(0.05f));
            }
        }

        [Test]
        public void TheFormatIsOneLineInTheDesignedShape()
        {
            var text = CameraViewText.Format(new CameraView(new float2(2048f, 700f), 0f, 32.5f, 350f));
            Assert.That(text, Is.EqualTo("view focus=2048.00,700.00 heading=0.00 pitch=32.50 distance=350.00"));
        }

        [Test]
        public void FormatAndParseIgnoreTheThreadCulture()
        {
            var previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("nl-NL");
                var text = CameraViewText.Format(new CameraView(new float2(1.5f, 2.25f), 3.5f, 4.5f, 5.5f));
                StringAssert.Contains("focus=1.50,2.25", text);
                Assert.IsTrue(CameraViewText.TryParse(text, out var view, out _));
                Assert.That(view.Distance, Is.EqualTo(5.5f));
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Test]
        public void ExtraWhitespaceAndAnyKeyOrderAreAccepted()
        {
            Assert.IsTrue(CameraViewText.TryParse("  view  distance=350 pitch=30 heading=90  focus=10,20 \n", out var view, out var error), error);
            Assert.That(view, Is.EqualTo(new CameraView(new float2(10f, 20f), 90f, 30f, 350f)));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("hello")]
        [TestCase("focus=1,2 heading=0 pitch=30 distance=100")]
        [TestCase("view focus=1 heading=0 pitch=30 distance=100")]
        [TestCase("view focus=1,2,3 heading=0 pitch=30 distance=100")]
        [TestCase("view focus=1,2 heading=north pitch=30 distance=100")]
        [TestCase("view focus=1,2 heading=0 pitch=30")]
        [TestCase("view focus=1,2 heading=0 pitch=30 distance=-5")]
        [TestCase("view focus=1,2 heading=0 pitch=30 distance=NaN")]
        [TestCase("view focus=1,2 heading=0 pitch=30 distance=100 zoom=3")]
        [TestCase("view focus=1,2 heading=0 heading=1 pitch=30 distance=100")]
        [TestCase("view focus=1;2 heading=0 pitch=30 distance=100")]
        [TestCase("view focus=1,5,2 heading=0 pitch=30 distance=100")]
        [TestCase("view focus 1,2 heading=0 pitch=30 distance=100")]
        public void MalformedLinesAreRejected(string text)
        {
            Assert.IsFalse(CameraViewText.TryParse(text, out var view, out var error));
            Assert.That(error, Is.Not.Null.And.Not.Empty);
            Assert.That(view, Is.EqualTo(default(CameraView)));
        }
    }
}
