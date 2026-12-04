using System;

namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>
    /// The arrival weight per segment the visitor generator will use (resort-value.md §7):
    /// share_s × (0.25 + 1.5 × A_s ÷ 100), normalised to sum to 1.
    /// </summary>
    public static class SegmentArrivalWeights
    {
        /// <summary>Fills <paramref name="into"/> (length 21) with the normalised weights for <paramref name="result"/>.</summary>
        public static void Compute(ResortValueResult result, SegmentTable table, ResortValueTuning tuning, float[] into)
        {
            var sum = 0f;
            for (var s = 0; s < SegmentTable.SegmentCount; s++)
            {
                into[s] = table[s].Share * (tuning.ArrivalBase + tuning.ArrivalSpan * result.Appeal(s) / 100f);
                sum += into[s];
            }

            for (var s = 0; s < SegmentTable.SegmentCount; s++)
            {
                into[s] = sum > 0f ? into[s] / sum : table[s].Share;
            }
        }

        public static float[] Compute(ResortValueResult result, SegmentTable table, ResortValueTuning tuning)
        {
            var weights = new float[SegmentTable.SegmentCount];
            Compute(result, table, tuning, weights);
            return weights;
        }
    }

    /// <summary>
    /// When unhappy visitors leave (resort-value.md §7): a visitor whose mood is below 20 goes home for the day; a stay
    /// guest ends the stay early once their segment's appeal has been below 25 for three nights in a row. Keeps the
    /// per-segment counters, which are saved.
    /// </summary>
    public sealed class EarlyLeaveRule
    {
        [Mogul.Simulation.Saving.NotSaved("A rule of the game, the same in every game.")]
        private readonly ResortValueTuning _tuning;

        private readonly int[] _lowNights = new int[SegmentTable.SegmentCount];

        public EarlyLeaveRule(ResortValueTuning tuning) => _tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));

        /// <summary>Whether a visitor with this mood (0–100) leaves for the day.</summary>
        public bool LeavesForDay(float mood) => mood < _tuning.LeaveMood;

        /// <summary>Whether a stay guest of this segment ends the stay early.</summary>
        public bool EndsStay(int segment) => _lowNights[segment] >= _tuning.LowAppealNights;

        /// <summary>Consecutive nights the segment's appeal was below the stay threshold.</summary>
        public int LowAppealNights(int segment) => _lowNights[segment];

        /// <summary>The nightly count: +1 for every segment whose appeal is below the threshold, reset to 0 otherwise.</summary>
        public void RecordNight(ResortValueResult result)
        {
            for (var s = 0; s < _lowNights.Length; s++)
            {
                _lowNights[s] = result.Appeal(s) < _tuning.StayAppealThreshold ? _lowNights[s] + 1 : 0;
            }
        }

        /// <summary>The counters, by segment index.</summary>
        public int[] Counters() => (int[])_lowNights.Clone();

        /// <summary>Restores saved counters (missing ones are 0).</summary>
        public void Restore(int[] counters)
        {
            Array.Clear(_lowNights, 0, _lowNights.Length);
            if (counters == null)
            {
                return;
            }

            for (var s = 0; s < Math.Min(counters.Length, _lowNights.Length); s++)
            {
                _lowNights[s] = Math.Max(0, counters[s]);
            }
        }
    }

    /// <summary>
    /// The nightly hook (resort-value.md §6): the session calls it when the calendar's date changes, and the
    /// development-build Advance night command calls it directly.
    /// </summary>
    public interface INightTick
    {
        void Night();
    }
}
