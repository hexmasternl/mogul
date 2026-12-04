namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>
    /// The expected peak visitors D (resort-value.md §3): the higher of the last days' observed daily peak (once the
    /// visitor simulation records one) and the estimate catchment × peak-phase demand × reputation factor + beds.
    /// </summary>
    public sealed class PeakDemand
    {
        private readonly int[] _peaks;
        private int _count;
        private int _next;

        public PeakDemand(int days = 7) => _peaks = new int[days < 1 ? 1 : days];

        /// <summary>The highest recorded daily peak in the window; 0 without history.</summary>
        public int ObservedPeak
        {
            get
            {
                var max = 0;
                for (var i = 0; i < _count; i++)
                {
                    if (_peaks[i] > max)
                    {
                        max = _peaks[i];
                    }
                }

                return max;
            }
        }

        /// <summary>Days recorded so far (at most the window).</summary>
        public int Days => _count;

        /// <summary>Records one day's peak visitor count; the oldest day drops out after the window.</summary>
        public void RecordDailyPeak(int visitors)
        {
            _peaks[_next] = visitors < 0 ? 0 : visitors;
            _next = (_next + 1) % _peaks.Length;
            if (_count < _peaks.Length)
            {
                _count++;
            }
        }

        /// <summary>The estimate: catchment × peak-phase demand × reputation factor + beds.</summary>
        public static float Estimate(ResortValueTuning tuning, float reputation, int beds) =>
            tuning.CatchmentPotential * tuning.PeakPhaseDemand * ReputationFactor.Of(reputation, tuning) + beds;

        /// <summary>D: the higher of the observed peak and the estimate.</summary>
        public float Compute(ResortValueTuning tuning, float reputation, int beds) => System.Math.Max(ObservedPeak, Estimate(tuning, reputation, beds));
    }

    /// <summary>The reputation factor for arrivals (resort-value.md §7; visitors.md §6): 0.3 at reputation 0 up to 1.5 at 100.</summary>
    public static class ReputationFactor
    {
        public static float Of(float reputation, ResortValueTuning tuning)
        {
            var r = reputation < 0f ? 0f : reputation > 100f ? 100f : reputation;
            return tuning.ReputationFactorMin + tuning.ReputationFactorSpan * r / 100f;
        }
    }
}
