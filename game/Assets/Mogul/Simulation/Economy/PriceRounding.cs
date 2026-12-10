using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Economy
{
    /// <summary>
    /// The price rounding rule (price-rounding spec, game-economy-balance-parameters design §5): a one-off price is
    /// rounded once, half away from zero, to the step for its unrounded size. The steps come from the balance file
    /// (shipped: Tl 1,000 from Tl 100,000, Tl 100 from Tl 1,000, Tl 10 below). A price above zero never rounds to Tl 0.
    /// </summary>
    public sealed class PriceRounding
    {
        private readonly RoundingStep[] _steps;

        /// <param name="steps">Descending <c>from</c>, the last from 0, every step above zero (the balance check makes sure).</param>
        public PriceRounding(IReadOnlyList<RoundingStep> steps)
        {
            if (steps == null || steps.Count == 0)
            {
                throw new ArgumentException("Price rounding needs at least one step.", nameof(steps));
            }

            _steps = new RoundingStep[steps.Count];
            for (var i = 0; i < steps.Count; i++)
            {
                _steps[i] = steps[i];
            }
        }

        /// <summary>The steps, largest amounts first.</summary>
        public IReadOnlyList<RoundingStep> Steps => _steps;

        /// <summary>The step for an unrounded amount: the first whose <c>from</c> is at most <paramref name="rawTaler"/>.</summary>
        public long StepFor(long rawTaler)
        {
            var amount = Math.Abs(rawTaler);
            foreach (var s in _steps)
            {
                if (amount >= s.FromTaler && s.StepTaler > 0)
                {
                    return s.StepTaler;
                }
            }

            var last = _steps[_steps.Length - 1].StepTaler;
            return last > 0 ? last : 1;
        }

        /// <summary>
        /// <paramref name="rawTaler"/> rounded half away from zero to the step for its size; a price above zero that
        /// would round to 0 becomes one step, and 0 stays 0.
        /// </summary>
        public long Round(long rawTaler)
        {
            if (rawTaler == 0)
            {
                return 0;
            }

            var step = StepFor(rawTaler);
            var rounded = ToStep(rawTaler, step);
            return rounded == 0 ? (rawTaler > 0 ? step : -step) : rounded;
        }

        /// <summary>
        /// Rounds a quote once, on its total (design §5): the total is <see cref="Round"/> of the raw sum; every part is
        /// rounded to the total's step, and the difference between the total and the rounded parts goes to the largest
        /// part, so the parts add up to the total. A part that rounds to 0 keeps its raw amount for display (shown as
        /// <c>included</c>).
        /// </summary>
        public Quote RoundQuote(IReadOnlyList<QuotePart> rawParts, int trees, int rocks)
        {
            if (rawParts == null)
            {
                throw new ArgumentNullException(nameof(rawParts));
            }

            long rawTotal = 0;
            foreach (var p in rawParts)
            {
                rawTotal += p.RawTaler;
            }

            var total = Round(rawTotal);
            var step = StepFor(rawTotal);
            var parts = new QuotePart[rawParts.Count];
            long sum = 0;
            var largest = -1;
            for (var i = 0; i < rawParts.Count; i++)
            {
                var rounded = ToStep(rawParts[i].RawTaler, step);
                parts[i] = new QuotePart(rawParts[i].Kind, rounded, rawParts[i].RawTaler);
                sum += rounded;
                if (largest < 0 || rounded > parts[largest].Taler)
                {
                    largest = i;
                }
            }

            if (largest >= 0 && sum != total)
            {
                var p = parts[largest];
                parts[largest] = new QuotePart(p.Kind, p.Taler + (total - sum), p.RawTaler);
            }

            return new Quote(parts, trees, rocks);
        }

        /// <summary><paramref name="raw"/> to the nearest multiple of <paramref name="step"/>, half away from zero.</summary>
        private static long ToStep(long raw, long step)
        {
            var units = Math.Round(raw / (decimal)step, MidpointRounding.AwayFromZero);
            return (long)units * step;
        }
    }
}
