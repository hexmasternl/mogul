using Mogul.Simulation.Progression;

namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>What every factor provider reads besides its own inputs: the numbers and the expected peak visitors D.</summary>
    public readonly struct FactorContext
    {
        public FactorContext(ResortValueTuning tuning, float peakDemand)
        {
            Tuning = tuning;
            PeakDemand = peakDemand;
        }

        public ResortValueTuning Tuning { get; }

        /// <summary>The expected peak visitors D (resort-value.md §3).</summary>
        public float PeakDemand { get; }
    }

    /// <summary>
    /// Scores one factor from its game system's inputs (resort-value.md §3). A factor is available when a provider
    /// for it is registered and at least one feature that feeds it is available; providers whose system does not
    /// exist yet are simply not registered (or report <see cref="IsAvailable"/> false), so the factor is left out
    /// instead of scoring 0.
    /// </summary>
    public interface IResortFactorProvider
    {
        ResortFactor Factor { get; }

        /// <summary>Whether the factor's inputs exist; false leaves the factor out of every weighting.</summary>
        bool IsAvailable { get; }

        /// <summary>Reads the inputs once per calculation, before <see cref="Score"/> is asked per segment.</summary>
        void Prepare(in FactorContext context);

        /// <summary>The factor's score for a segment, 0–100, after <see cref="Prepare"/>.</summary>
        float Score(in VisitorSegment segment);

        /// <summary>What drives the score right now, for the panel's explanation (allocates; call on demand only).</summary>
        string Describe();
    }

    /// <summary>
    /// The feeding-feature checks of the providers (game-visitor-park-evaluation design §3): a provider without an
    /// <see cref="IFeatureAvailability"/> (null) treats every feature as available.
    /// </summary>
    public static class FeatureGate
    {
        public static bool Any(IFeatureAvailability features, FeatureGroup group) => features == null || features.AnyAvailable(group);

        public static bool Any(IFeatureAvailability features, params string[] ids) => features == null || features.AnyAvailable(ids);

        public static bool Is(IFeatureAvailability features, string id) => features == null || features.IsAvailable(id);
    }

    /// <summary>The piecewise-linear curves every factor ends in (resort-value.md §3).</summary>
    public static class PiecewiseLinear
    {
        /// <summary>The curve's value at <paramref name="x"/>: linear between points, flat outside them.</summary>
        public static float Evaluate(ScoreCurve curve, float x)
        {
            var xs = curve.X;
            var ys = curve.Y;
            if (float.IsNaN(x) || x <= xs[0])
            {
                return ys[0];
            }

            for (var i = 1; i < xs.Length; i++)
            {
                if (x <= xs[i])
                {
                    var t = (x - xs[i - 1]) / (xs[i] - xs[i - 1]);
                    return ys[i - 1] + t * (ys[i] - ys[i - 1]);
                }
            }

            return ys[ys.Length - 1];
        }

        /// <summary>A score clamped to 0–100.</summary>
        public static float ClampScore(float score) => score < 0f || float.IsNaN(score) ? 0f : score > 100f ? 100f : score;

        /// <summary><see cref="Evaluate"/> clamped to 0–100.</summary>
        public static float Score(ScoreCurve curve, float x) => ClampScore(Evaluate(curve, x));
    }
}
