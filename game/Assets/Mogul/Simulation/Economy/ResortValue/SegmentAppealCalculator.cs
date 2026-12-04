namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>
    /// A segment's appeal (resort-value.md §4): weights renormalised over the available factors, the asymmetric
    /// adjustment (a surplus counts half, a shortfall double), the rescaling to A_max so a perfect resort gives 100,
    /// and the essential cap at the lowest available essential + 15.
    /// </summary>
    public static class SegmentAppealCalculator
    {
        /// <summary>
        /// The appeal 0–100 of <paramref name="segment"/> for the factor scores <paramref name="scores"/> (by
        /// <see cref="ResortFactor"/>), counting only factors with <paramref name="available"/> set. When
        /// <paramref name="costs"/> is given it receives, per factor, the appeal points the factor costs the segment
        /// (shortfall below expectation, plus what the essential cap removes, booked on the lowest essential).
        /// No available factor gives 0.
        /// </summary>
        public static float Appeal(SegmentTable table, int segment, float[] scores, bool[] available, ResortValueTuning tuning, float[] costs = null)
        {
            if (costs != null)
            {
                System.Array.Clear(costs, 0, costs.Length);
            }

            var weightSum = 0f;
            for (var f = 0; f < ResortFactors.Count; f++)
            {
                if (available[f])
                {
                    weightSum += table.Weight(segment, (ResortFactor)f);
                }
            }

            if (weightSum <= 0f)
            {
                return 0f;
            }

            var raw = 0f;
            var max = 0f;
            var lowestEssential = float.MaxValue;
            var lowestFactor = -1;
            for (var f = 0; f < ResortFactors.Count; f++)
            {
                if (!available[f])
                {
                    continue;
                }

                var factor = (ResortFactor)f;
                var w = table.Weight(segment, factor) / weightSum;
                var e = table.Expectation(segment, factor);
                var x = scores[f];
                var a = Adjusted(x, e, tuning);
                raw += w * a;
                max += w * (e + tuning.SurplusFactor * (100f - e));
                if (costs != null && a < e)
                {
                    costs[f] = w * (e - a);
                }

                if (ResortFactors.IsEssential(factor) && x < lowestEssential)
                {
                    lowestEssential = x;
                    lowestFactor = f;
                }
            }

            var appeal = max > 0f ? 100f * raw / max : 0f;
            if (costs != null && max > 0f)
            {
                for (var f = 0; f < ResortFactors.Count; f++)
                {
                    costs[f] = costs[f] * 100f / max;
                }
            }

            if (lowestFactor >= 0)
            {
                var cap = lowestEssential + tuning.EssentialCapMargin;
                if (appeal > cap)
                {
                    if (costs != null)
                    {
                        costs[lowestFactor] += appeal - cap;
                    }

                    appeal = cap;
                }
            }

            return PiecewiseLinear.ClampScore(appeal);
        }

        /// <summary>The adjusted score a: e + 0.5 (x − e) above the expectation, e − 2 (e − x) below it, clamped to 0–100.</summary>
        public static float Adjusted(float x, float e, ResortValueTuning tuning) =>
            PiecewiseLinear.ClampScore(x >= e ? e + tuning.SurplusFactor * (x - e) : e - tuning.ShortfallFactor * (e - x));
    }
}
