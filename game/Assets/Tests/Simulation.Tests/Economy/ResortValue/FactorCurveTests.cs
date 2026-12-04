using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>The piecewise-linear curve helper (game-resort-value task 3.1).</summary>
    public sealed class FactorCurveTests
    {
        private static readonly ScoreCurve Ratio = ResortValueTuning.CreateDefault().RatioCurve;

        [Test]
        public void EndPoints_AreTheFirstAndLastValues_AndFlatOutside()
        {
            Assert.AreEqual(0f, PiecewiseLinear.Evaluate(Ratio, 0f));
            Assert.AreEqual(0f, PiecewiseLinear.Evaluate(Ratio, -3f));
            Assert.AreEqual(100f, PiecewiseLinear.Evaluate(Ratio, 1.2f));
            Assert.AreEqual(100f, PiecewiseLinear.Evaluate(Ratio, 50f));
        }

        [Test]
        public void BetweenPoints_Interpolates()
        {
            Assert.AreEqual(80f, PiecewiseLinear.Evaluate(Ratio, 1f), 1e-4f);
            Assert.AreEqual(65f, PiecewiseLinear.Evaluate(Ratio, 0.85f), 1e-4f);
            Assert.AreEqual(10f, PiecewiseLinear.Evaluate(Ratio, 0.2f), 1e-4f);
        }

        [Test]
        public void Score_ClampsToZeroToHundred()
        {
            var wide = new ScoreCurve(new[] { 0f, 1f }, new[] { -50f, 150f });
            Assert.AreEqual(0f, PiecewiseLinear.Score(wide, 0f));
            Assert.AreEqual(100f, PiecewiseLinear.Score(wide, 1f));
            Assert.AreEqual(50f, PiecewiseLinear.Score(wide, 0.5f), 1e-4f);
            Assert.AreEqual(0f, PiecewiseLinear.ClampScore(float.NaN));
        }

        [Test]
        public void ADescendingCurve_Works()
        {
            var vfm = ResortValueTuning.CreateDefault().ValueForMoneyCurve;
            Assert.AreEqual(100f, PiecewiseLinear.Evaluate(vfm, 0.5f));
            Assert.AreEqual(75f, PiecewiseLinear.Evaluate(vfm, 1f), 1e-4f);
            Assert.AreEqual(0f, PiecewiseLinear.Evaluate(vfm, 3f));
        }
    }
}
