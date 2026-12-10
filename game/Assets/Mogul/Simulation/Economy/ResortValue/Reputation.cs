using System;

namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>The 7-night reputation trend (resort-value.md §6).</summary>
    public enum ReputationTrend
    {
        Steady,
        Rising,
        Falling,
    }

    /// <summary>What the UI reads of the reputation.</summary>
    public interface IReputationView
    {
        /// <summary>0–100.</summary>
        double Value { get; }

        string Label { get; }

        ReputationTrend Trend { get; }
    }

    /// <summary>
    /// The resort's reputation (resort-value.md §6): starts at 20 and moves each night a fraction of the way towards a
    /// target from the resort value and the visitors' mean day rating, faster down (0.06) than up (0.03). A ring of the
    /// last 7 nightly values gives the trend. Saved with the game.
    /// </summary>
    public sealed class Reputation : IReputationView
    {
        [Mogul.Simulation.Saving.NotSaved("A rule of the game, the same in every game.")]
        private readonly ResortValueTuning _tuning;

        private readonly double[] _ring;
        private int _count;
        private int _next;

        public Reputation(ResortValueTuning tuning)
        {
            _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
            _ring = new double[Math.Max(1, tuning.TrendNights)];
            Value = tuning.StartReputation;
        }

        public double Value { get; private set; }

        public string Label => LabelOf(Value, _tuning);

        /// <summary>Rising or falling when the reputation differs by more than 1 point from the oldest ring value (7 nights ago once full).</summary>
        public ReputationTrend Trend
        {
            get
            {
                if (_count == 0)
                {
                    return ReputationTrend.Steady;
                }

                var diff = Value - Oldest;
                return diff > _tuning.TrendThreshold ? ReputationTrend.Rising : diff < -_tuning.TrendThreshold ? ReputationTrend.Falling : ReputationTrend.Steady;
            }
        }

        /// <summary>Nights in the ring (at most 7).</summary>
        public int Nights => _count;

        private double Oldest => _count < _ring.Length ? _ring[0] : _ring[_next];

        /// <summary>The ring, oldest first.</summary>
        public double[] History()
        {
            var values = new double[_count];
            var start = _count < _ring.Length ? 0 : _next;
            for (var i = 0; i < _count; i++)
            {
                values[i] = _ring[(start + i) % _ring.Length];
            }

            return values;
        }

        /// <summary>
        /// Adds <paramref name="points"/> at once, capped at 100 (a milestone reward; game-play-milestones design §4). Later
        /// nights move the value towards its target as usual, so the boost decays.
        /// </summary>
        public void Boost(int points) => Value = Math.Max(0.0, Math.Min(100.0, Value + points));

        /// <summary>
        /// The nightly update: pushes the current value into the ring, then moves towards
        /// target = (1 − w_r) × <paramref name="resortValue"/> + w_r × <paramref name="meanDayRating"/>, with
        /// w_r = 0.6 × min(1, <paramref name="ratedVisitors"/> ÷ 50) (0 without ratings).
        /// </summary>
        public void Night(double resortValue, double meanDayRating = 0, int ratedVisitors = 0)
        {
            _ring[_next] = Value;
            _next = (_next + 1) % _ring.Length;
            if (_count < _ring.Length)
            {
                _count++;
            }

            var target = Target(resortValue, meanDayRating, ratedVisitors);
            var rate = target >= Value ? _tuning.RiseRate : _tuning.FallRate;
            Value = Clamp(Value + rate * (target - Value));
        }

        /// <summary>
        /// Takes <paramref name="points"/> off the reputation at once, not below 0 (a major incident, resort-reputation spec
        /// "Major incident penalty"); the nightly update continues from the lowered value.
        /// </summary>
        public void ApplyPenalty(double points) => Value = Clamp(Value - Math.Max(0.0, points));

        /// <summary>The target a night moves towards.</summary>
        public double Target(double resortValue, double meanDayRating, int ratedVisitors)
        {
            var w = ratedVisitors <= 0 ? 0.0 : _tuning.MaxRatingWeight * Math.Min(1.0, ratedVisitors / (double)_tuning.RatingSaturation);
            return Clamp((1.0 - w) * resortValue + w * meanDayRating);
        }

        /// <summary>Restores a saved reputation and its ring (oldest first; extra values beyond the ring keep the newest).</summary>
        public void Restore(double value, double[] history)
        {
            Value = Clamp(value);
            _count = 0;
            _next = 0;
            if (history == null)
            {
                return;
            }

            var skip = Math.Max(0, history.Length - _ring.Length);
            for (var i = skip; i < history.Length; i++)
            {
                _ring[_next] = Clamp(history[i]);
                _next = (_next + 1) % _ring.Length;
                _count++;
            }
        }

        public static string LabelOf(double value, ResortValueTuning tuning)
        {
            var bands = tuning.ReputationBands;
            var band = 0;
            while (band < bands.Length && value >= bands[band])
            {
                band++;
            }

            return band switch
            {
                0 => "Unknown",
                1 => "Known locally",
                2 => "Well known",
                3 => "Renowned",
                _ => "World famous",
            };
        }

        private static double Clamp(double v) => v < 0 || double.IsNaN(v) ? 0 : v > 100 ? 100 : v;
    }
}
