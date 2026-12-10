using System.Collections.Generic;

namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>The resort value bands (resort-value.md §5).</summary>
    public enum ValueBand
    {
        Poor,
        Fair,
        Good,
        VeryGood,
        Excellent,
    }

    /// <summary>One reason that holds the resort value back (resort-value.md §5).</summary>
    public readonly struct ResortReason
    {
        public ResortReason(ResortFactor factor, VisitorSegment segment, float cost, string text)
        {
            Factor = factor;
            Segment = segment;
            Cost = cost;
            Text = text;
        }

        public ResortFactor Factor { get; }

        /// <summary>The segment the factor hurts most.</summary>
        public VisitorSegment Segment { get; }

        /// <summary>Resort value points the factor costs.</summary>
        public float Cost { get; }

        public string Text { get; }

        public override string ToString() => Text;
    }

    /// <summary>One calculation's outcome: factor scores, availability, segment appeals, value, band, stars and reasons.</summary>
    public sealed class ResortValueResult
    {
        internal readonly bool[] AvailableFlags = new bool[ResortFactors.Count];
        internal readonly float[] Display = new float[ResortFactors.Count];
        internal readonly float[,] PerSegment = new float[SegmentTable.SegmentCount, ResortFactors.Count];
        internal readonly float[] AppealValues = new float[SegmentTable.SegmentCount];
        internal readonly List<ResortReason> ReasonList = new List<ResortReason>(3);

        /// <summary>The resort value V, 0–100.</summary>
        public float Value { get; internal set; }

        public ValueBand Band { get; internal set; }

        /// <summary>1–5.</summary>
        public int Stars => (int)Band + 1;

        public string Label => ResortValueCalculator.LabelOf(Band);

        /// <summary>The expected peak visitors D this calculation used.</summary>
        public float PeakDemand { get; internal set; }

        public bool IsAvailable(ResortFactor factor) => AvailableFlags[(int)factor];

        /// <summary>A factor's score as one number: the share-weighted mean over the segments (0 when not available).</summary>
        public float Score(ResortFactor factor) => Display[(int)factor];

        /// <summary>A factor's score for one segment.</summary>
        public float Score(ResortFactor factor, int segment) => PerSegment[segment, (int)factor];

        /// <summary>A segment's appeal A_s, 0–100.</summary>
        public float Appeal(int segment) => AppealValues[segment];

        /// <summary>Up to three reasons, most costly first.</summary>
        public IReadOnlyList<ResortReason> Reasons => ReasonList;
    }

    /// <summary>
    /// From factor providers to the resort value (resort-value.md §3–§5): scores every available factor per segment,
    /// computes the segment appeals, V = Σ share × A_s, the band and stars, and the top three reasons with
    /// deterministic tie-breaking (factor order, then segment order).
    /// </summary>
    public sealed class ResortValueCalculator
    {
        private readonly IResortFactorProvider[] _providers = new IResortFactorProvider[ResortFactors.Count];
        private readonly float[] _scores = new float[ResortFactors.Count];
        private readonly float[] _costs = new float[ResortFactors.Count];
        private readonly float[] _factorCost = new float[ResortFactors.Count];
        private readonly float[] _topCost = new float[ResortFactors.Count];
        private readonly int[] _topSegment = new int[ResortFactors.Count];

        public ResortValueCalculator(ResortValueTuning tuning)
        {
            Tuning = tuning ?? throw new System.ArgumentNullException(nameof(tuning));
            Segments = new SegmentTable(tuning);
        }

        public ResortValueTuning Tuning { get; }

        public SegmentTable Segments { get; }

        /// <summary>Registers (or replaces) the provider of its factor; a factor without one is not available.</summary>
        public void Register(IResortFactorProvider provider) => _providers[(int)provider.Factor] = provider;

        public IResortFactorProvider Provider(ResortFactor factor) => _providers[(int)factor];

        /// <summary>Computes the value for the expected peak visitors <paramref name="peakDemand"/>.</summary>
        public ResortValueResult Compute(float peakDemand)
        {
            var result = new ResortValueResult { PeakDemand = peakDemand };
            var context = new FactorContext(Tuning, peakDemand);
            for (var f = 0; f < ResortFactors.Count; f++)
            {
                var p = _providers[f];
                result.AvailableFlags[f] = p != null && p.IsAvailable;
                if (result.AvailableFlags[f])
                {
                    p.Prepare(context);
                }
            }

            System.Array.Clear(_factorCost, 0, _factorCost.Length);
            System.Array.Clear(_topCost, 0, _topCost.Length);
            var value = 0f;
            for (var s = 0; s < SegmentTable.SegmentCount; s++)
            {
                var segment = Segments[s];
                for (var f = 0; f < ResortFactors.Count; f++)
                {
                    _scores[f] = result.AvailableFlags[f] ? PiecewiseLinear.ClampScore(_providers[f].Score(segment)) : 0f;
                    result.PerSegment[s, f] = _scores[f];
                    result.Display[f] += segment.Share * _scores[f];
                }

                var appeal = SegmentAppealCalculator.Appeal(Segments, s, _scores, result.AvailableFlags, Tuning, _costs);
                result.AppealValues[s] = appeal;
                value += segment.Share * appeal;
                for (var f = 0; f < ResortFactors.Count; f++)
                {
                    var cost = segment.Share * _costs[f];
                    _factorCost[f] += cost;
                    if (cost > _topCost[f])
                    {
                        _topCost[f] = cost;
                        _topSegment[f] = s;
                    }
                }
            }

            result.Value = PiecewiseLinear.ClampScore(value);
            result.Band = BandOf(result.Value, Tuning);
            AddReasons(result);
            return result;
        }

        /// <summary>The band for a value (lower bounds in <see cref="ResortValueTuning.ValueBands"/>).</summary>
        public static ValueBand BandOf(float value, ResortValueTuning tuning)
        {
            var band = 0;
            while (band < tuning.ValueBands.Length && value >= tuning.ValueBands[band])
            {
                band++;
            }

            return (ValueBand)band;
        }

        public static string LabelOf(ValueBand band) => band switch
        {
            ValueBand.Poor => "Poor",
            ValueBand.Fair => "Fair",
            ValueBand.Good => "Good",
            ValueBand.VeryGood => "Very good",
            _ => "Excellent",
        };

        private void AddReasons(ResortValueResult result)
        {
            const float minCost = 1e-4f;
            for (var pick = 0; pick < 3; pick++)
            {
                var best = -1;
                for (var f = 0; f < ResortFactors.Count; f++)
                {
                    if (_factorCost[f] > minCost && !Picked(result, f) && (best < 0 || _factorCost[f] > _factorCost[best]))
                    {
                        best = f;
                    }
                }

                if (best < 0)
                {
                    return;
                }

                var segment = Segments[_topSegment[best]];
                result.ReasonList.Add(new ResortReason((ResortFactor)best, segment, _factorCost[best], Text((ResortFactor)best, segment, result)));
            }
        }

        private static bool Picked(ResortValueResult result, int factor)
        {
            foreach (var r in result.ReasonList)
            {
                if ((int)r.Factor == factor)
                {
                    return true;
                }
            }

            return false;
        }

        private string Text(ResortFactor factor, in VisitorSegment segment, ResortValueResult result)
        {
            var skill = ResortFactors.Plural(segment.Skill);
            var budget = segment.IsFreerider ? "freeriders" : ResortFactors.Name(segment.Budget) + " guests";
            switch (factor)
            {
                case ResortFactor.Terrain:
                    var without = WithoutTerrain(result);
                    return without != null ? "No suitable pistes for " + without : "Too little terrain for " + skill;
                case ResortFactor.LiftService:
                    if (result.Score(ResortFactor.LiftService) <= 0f)
                    {
                        return "No lifts yet: nobody can get up the mountain";
                    }

                    return Provider(ResortFactor.LiftService) is LiftServiceProvider lifts && lifts.QueuesCostMost && lifts.AverageWait.HasValue
                        ? "Lift queues are too long (average wait " + System.Math.Round(lifts.AverageWait.Value).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " min)"
                        : Provider(ResortFactor.LiftService) is LiftServiceProvider { CanBeMoreComfortable: false }
                            ? "Not enough lift capacity for " + budget
                            : "Not enough lift capacity or comfort for " + budget;
                case ResortFactor.PisteQuality:
                    return "Poor piste surfaces for " + skill;
                case ResortFactor.SnowConditions:
                    return "Poor snow conditions for " + skill;
                case ResortFactor.FoodAndDrink:
                    return "Not enough places to eat and drink for " + budget;
                case ResortFactor.Accommodation:
                    return result.Score(ResortFactor.Accommodation) <= 0f
                        ? "No beds: " + budget + " cannot stay overnight"
                        : "Too few fitting beds for " + budget;
                case ResortFactor.Services:
                    var services = Provider(ResortFactor.Services) as ServicesProvider;
                    return services?.RentalReason(segment.Skill)
                           ?? services?.AmenityReason(segment.Skill)
                           ?? "Missing services for " + skill + " (" + (services?.MissingItemsText(segment.Skill) ?? "ski school, first aid") + ")";
                default:
                    return result.Score(ResortFactor.Terrain, segment.Index) <= 0f && result.IsAvailable(ResortFactor.Terrain)
                        ? "No pistes for " + skill + ", so lift passes are not worth their price"
                        : "Lift passes feel too expensive for " + skill;
            }
        }

        /// <summary>"beginners and novices": the skill profiles whose Terrain is 0, in order; null when every profile has terrain.</summary>
        private string WithoutTerrain(ResortValueResult result)
        {
            var names = new List<string>();
            for (var p = 0; p < ResortFactors.SkillProfileCount; p++)
            {
                for (var s = 0; s < SegmentTable.SegmentCount; s++)
                {
                    if ((int)Segments[s].Skill == p)
                    {
                        if (result.Score(ResortFactor.Terrain, s) <= 0f)
                        {
                            names.Add(ResortFactors.Plural((SkillProfile)p));
                        }

                        break;
                    }
                }
            }

            if (names.Count == 0)
            {
                return null;
            }

            if (names.Count == 1)
            {
                return names[0];
            }

            return string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1];
        }
    }
}
