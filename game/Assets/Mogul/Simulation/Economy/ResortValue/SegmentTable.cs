using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>One visitor segment (resort-value.md §2): a skill profile and a budget, with its share of all visitors.</summary>
    public readonly struct VisitorSegment
    {
        public VisitorSegment(int index, SkillProfile skill, VisitorBudget budget, float share)
        {
            Index = index;
            Skill = skill;
            Budget = budget;
            Share = share;
        }

        /// <summary>Position in <see cref="SegmentTable.Segments"/>: skill-major, then budget, freeriders last.</summary>
        public int Index { get; }

        public SkillProfile Skill { get; }

        public VisitorBudget Budget { get; }

        public float Share { get; }

        public bool IsFreerider => Skill == SkillProfile.Freerider;

        public override string ToString() => IsFreerider ? "freeriders" : ResortFactors.Name(Budget) + " " + ResortFactors.Plural(Skill);
    }

    /// <summary>
    /// The 21 visitor segments (5 skill levels × 4 budgets, plus freeriders) with their shares, trait weight
    /// multipliers and expectations (resort-value.md §2, §4). Built from a <see cref="ResortValueTuning"/>.
    /// </summary>
    public sealed class SegmentTable
    {
        public const int SegmentCount = 21;

        private readonly VisitorSegment[] _segments = new VisitorSegment[SegmentCount];
        private readonly float[,] _weights = new float[SegmentCount, ResortFactors.Count];
        private readonly float[,] _expectations = new float[SegmentCount, ResortFactors.Count];

        public SegmentTable(ResortValueTuning tuning)
        {
            if (tuning == null)
            {
                throw new ArgumentNullException(nameof(tuning));
            }

            var skillShares = (float[])tuning.SkillShares.Clone();
            skillShares[(int)SkillProfile.Advanced] -= tuning.FreeriderFromAdvanced;
            skillShares[(int)SkillProfile.Expert] -= tuning.FreeriderFromExpert;
            var i = 0;
            for (var s = 0; s < 5; s++)
            {
                for (var b = 0; b < ResortFactors.BudgetCount; b++)
                {
                    _segments[i] = new VisitorSegment(i, (SkillProfile)s, (VisitorBudget)b, skillShares[s] * tuning.BudgetShares[b]);
                    i++;
                }
            }

            _segments[i] = new VisitorSegment(i, SkillProfile.Freerider, VisitorBudget.Standard, tuning.FreeriderShare);
            for (var s = 0; s < SegmentCount; s++)
            {
                var segment = _segments[s];
                for (var f = 0; f < ResortFactors.Count; f++)
                {
                    _weights[s, f] = tuning.Weights[f] * Multiplier(tuning, segment, (ResortFactor)f);
                    _expectations[s, f] = tuning.DefaultExpectation + Offset(tuning, segment, (ResortFactor)f);
                }
            }
        }

        /// <summary>The segments, skill-major then budget, freeriders last.</summary>
        public IReadOnlyList<VisitorSegment> Segments => _segments;

        public VisitorSegment this[int index] => _segments[index];

        /// <summary>A segment's weight for a factor after its trait multipliers, before renormalisation.</summary>
        public float Weight(int segment, ResortFactor factor) => _weights[segment, (int)factor];

        /// <summary>A segment's expectation for a factor (default plus budget offset).</summary>
        public float Expectation(int segment, ResortFactor factor) => _expectations[segment, (int)factor];

        /// <summary>The summed share of every segment with this skill profile.</summary>
        public float SkillShare(SkillProfile skill)
        {
            var sum = 0f;
            foreach (var s in _segments)
            {
                if (s.Skill == skill)
                {
                    sum += s.Share;
                }
            }

            return sum;
        }

        private static float Multiplier(ResortValueTuning t, in VisitorSegment s, ResortFactor f)
        {
            var m = 1f;
            if (f == ResortFactor.Services && (s.Skill == SkillProfile.Beginner || s.Skill == SkillProfile.Novice))
            {
                m *= t.BeginnerServicesMultiplier;
            }

            if (f == ResortFactor.ValueForMoney && s.Budget == VisitorBudget.Economy && !s.IsFreerider)
            {
                m *= t.EconomyValueMultiplier;
            }

            if (f == ResortFactor.Accommodation)
            {
                m *= t.StayShare / t.StayShareReference;
            }

            return m;
        }

        private static float Offset(ResortValueTuning t, in VisitorSegment s, ResortFactor f)
        {
            if (f != ResortFactor.Accommodation && f != ResortFactor.FoodAndDrink && f != ResortFactor.LiftService)
            {
                return 0f;
            }

            return s.Budget switch
            {
                VisitorBudget.Premium => t.PremiumExpectationOffset,
                VisitorBudget.Luxury => t.LuxuryExpectationOffset,
                _ => 0f,
            };
        }
    }
}
