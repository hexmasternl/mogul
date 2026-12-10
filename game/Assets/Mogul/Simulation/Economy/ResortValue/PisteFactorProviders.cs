using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Progression;

namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>A piste's colour from steepness (simulator.md §4).</summary>
    public enum PisteColour
    {
        Green,
        Blue,
        Red,
        Black,
    }

    /// <summary>A piste's surface (weather.md, emergency-services.md §4); moguls come from <see cref="PisteInfo.MogulLevel"/>.</summary>
    public enum PisteSurface
    {
        Corduroy,
        Packed,
        Powder,
        Ice,
        Slush,
    }

    /// <summary>What the resort value reads of one piste. Supplied by the future piste system through <see cref="IPisteSource"/>.</summary>
    public readonly struct PisteInfo
    {
        public PisteInfo(float lengthM, PisteColour colour, PisteSurface surface = PisteSurface.Corduroy, int mogulLevel = 0,
            bool groomed = true, bool open = true, float conditions = 80f)
        {
            LengthM = lengthM;
            Colour = colour;
            Surface = surface;
            MogulLevel = mogulLevel;
            Groomed = groomed;
            Open = open;
            Conditions = conditions;
        }

        public float LengthM { get; }

        /// <summary>The groomed colour, from steepness.</summary>
        public PisteColour Colour { get; }

        public PisteSurface Surface { get; }

        /// <summary>0 (none) to 3.</summary>
        public int MogulLevel { get; }

        public bool Groomed { get; }

        public bool Open { get; }

        /// <summary>Conditions score 0–100 (weather.md §7).</summary>
        public float Conditions { get; }

        /// <summary>The colour visitors ski: one harder from mogul level 2, black stays black (simulator.md §4).</summary>
        public PisteColour EffectiveColour => MogulLevel >= 2 && Colour != PisteColour.Black ? Colour + 1 : Colour;
    }

    /// <summary>Where Terrain, Piste quality, Snow conditions and Value for money read the pistes.</summary>
    public interface IPisteSource
    {
        IReadOnlyList<PisteInfo> Pistes { get; }
    }

    /// <summary>Which pistes a skill profile can ski (simulator.md §4).</summary>
    public static class PisteSkill
    {
        /// <summary>The hardest effective colour a profile skis: beginner green, novice blue, intermediate red, the rest black.</summary>
        public static PisteColour Hardest(SkillProfile skill) => skill switch
        {
            SkillProfile.Beginner => PisteColour.Green,
            SkillProfile.Novice => PisteColour.Blue,
            SkillProfile.Intermediate => PisteColour.Red,
            _ => PisteColour.Black,
        };

        public static bool CanSki(SkillProfile skill, in PisteInfo piste) => piste.EffectiveColour <= Hardest(skill);

        /// <summary>Open kilometres a profile can ski (unweighted).</summary>
        public static float OpenKm(IReadOnlyList<PisteInfo> pistes, SkillProfile skill)
        {
            var m = 0f;
            foreach (var p in pistes)
            {
                if (p.Open && CanSki(skill, p))
                {
                    m += p.LengthM;
                }
            }

            return m / 1000f;
        }
    }

    /// <summary>Shared per-skill caching for the piste-based providers.</summary>
    public abstract class PerSkillProvider : IResortFactorProvider
    {
        protected readonly IPisteSource Source;
        protected readonly IFeatureAvailability Features;
        protected readonly float[] Scores = new float[ResortFactors.SkillProfileCount];

        /// <param name="features">The game's available features; null treats every feature as available.</param>
        protected PerSkillProvider(IPisteSource source, IFeatureAvailability features = null)
        {
            Source = source;
            Features = features;
        }

        public abstract ResortFactor Factor { get; }

        /// <summary>The pistes exist and slopes are available (design §3).</summary>
        public virtual bool IsAvailable => Source != null && FeatureGate.Is(Features, Mogul.Simulation.Progression.Features.Slopes);

        public void Prepare(in FactorContext context)
        {
            for (var s = 0; s < Scores.Length; s++)
            {
                Scores[s] = PiecewiseLinear.ClampScore(Compute(context, (SkillProfile)s));
            }
        }

        public float Score(in VisitorSegment segment) => Scores[(int)segment.Skill];

        public virtual string Describe() => string.Format(CultureInfo.InvariantCulture,
            "By skill level: beginners {0:0}, novices {1:0}, intermediates {2:0}, advanced {3:0}, experts {4:0}, freeriders {5:0}.",
            Scores[0], Scores[1], Scores[2], Scores[3], Scores[4], Scores[5]);

        protected abstract float Compute(in FactorContext context, SkillProfile skill);
    }

    /// <summary>
    /// Terrain (resort-value.md §3): 0.8 × km curve(open km the level can ski) + 0.2 × variety (distinct pistes,
    /// saturating at 10). Freeriders count red and black and ungroomed pistes ×1.5.
    /// </summary>
    public sealed class TerrainProvider : PerSkillProvider
    {
        public TerrainProvider(IPisteSource source, IFeatureAvailability features = null) : base(source, features)
        {
        }

        public override ResortFactor Factor => ResortFactor.Terrain;

        public override string Describe() => base.Describe() + " More open pistes, for every skill level, raise the score.";

        protected override float Compute(in FactorContext context, SkillProfile skill)
        {
            var t = context.Tuning;
            var metres = 0f;
            var count = 0;
            foreach (var p in Source.Pistes)
            {
                if (!p.Open || !PisteSkill.CanSki(skill, p))
                {
                    continue;
                }

                var weight = skill == SkillProfile.Freerider && (p.EffectiveColour >= PisteColour.Red || !p.Groomed) ? t.FreeriderTerrainMultiplier : 1f;
                metres += p.LengthM * weight;
                count++;
            }

            var variety = 100f * System.Math.Min(1f, count / (float)t.VarietySaturation);
            return t.TerrainCurveShare * PiecewiseLinear.Evaluate(t.KmCurve, metres / 1000f) + (1f - t.TerrainCurveShare) * variety;
        }
    }

    /// <summary>
    /// Piste quality (resort-value.md §3): the length-weighted surface score of the open pistes the level can ski,
    /// from the standard table, or the freerider table for freeriders. No pistes scores 0.
    /// </summary>
    public sealed class PisteQualityProvider : PerSkillProvider
    {
        public PisteQualityProvider(IPisteSource source, IFeatureAvailability features = null) : base(source, features)
        {
        }

        public override ResortFactor Factor => ResortFactor.PisteQuality;

        public override string Describe() => base.Describe() + " Grooming keeps surfaces smooth; freeriders prefer powder and moguls.";

        /// <summary>A piste's surface score in a table (moguls by level; beginners' powder from the standard table).</summary>
        public static float SurfaceScore(SurfaceTable table, in PisteInfo p, bool beginner)
        {
            if (p.MogulLevel >= 2)
            {
                return table.Moguls2To3;
            }

            if (p.MogulLevel == 1)
            {
                return table.Moguls1;
            }

            return p.Surface switch
            {
                PisteSurface.Corduroy => table.Corduroy,
                PisteSurface.Packed => table.Packed,
                PisteSurface.Powder => beginner ? table.PowderBeginners : table.Powder,
                PisteSurface.Ice => table.Ice,
                _ => table.Slush,
            };
        }

        protected override float Compute(in FactorContext context, SkillProfile skill)
        {
            var table = skill == SkillProfile.Freerider ? context.Tuning.FreeriderSurfaces : context.Tuning.StandardSurfaces;
            var length = 0f;
            var sum = 0f;
            foreach (var p in Source.Pistes)
            {
                if (p.Open && PisteSkill.CanSki(skill, p))
                {
                    length += p.LengthM;
                    sum += p.LengthM * SurfaceScore(table, p, skill == SkillProfile.Beginner);
                }
            }

            return length > 0f ? sum / length : 0f;
        }
    }

    /// <summary>
    /// Snow conditions (resort-value.md §3): the length-weighted mean conditions score of the pistes the level can
    /// ski, times the open share of their length. No pistes scores 0.
    /// </summary>
    public sealed class SnowConditionsProvider : PerSkillProvider
    {
        public SnowConditionsProvider(IPisteSource source, IFeatureAvailability features = null) : base(source, features)
        {
        }

        public override ResortFactor Factor => ResortFactor.SnowConditions;

        public override string Describe() => base.Describe() + " Good snow on open pistes raises the score.";

        protected override float Compute(in FactorContext context, SkillProfile skill)
        {
            var length = 0f;
            var open = 0f;
            var sum = 0f;
            foreach (var p in Source.Pistes)
            {
                if (!PisteSkill.CanSki(skill, p))
                {
                    continue;
                }

                length += p.LengthM;
                sum += p.LengthM * p.Conditions;
                if (p.Open)
                {
                    open += p.LengthM;
                }
            }

            return length > 0f ? sum / length * (open / length) : 0f;
        }
    }

    /// <summary>Where Value for money reads the day-pass price.</summary>
    public interface IPassPriceSource
    {
        int DayPassPrice { get; }
    }

    /// <summary>The session's one-day pass price (game-play-economy).</summary>
    public sealed class PassPriceSource : IPassPriceSource
    {
        private readonly PassPrices _prices;

        public PassPriceSource(PassPrices prices) => _prices = prices;

        public int DayPassPrice => _prices.Get(PassPrices.OneDayId);
    }

    /// <summary>
    /// Value for money (resort-value.md §3; financial.md §7): curve of day-pass price ÷ value, with value =
    /// reference pass value(open km the level can ski) × (0.8 + 0.2 × relative lift comfort, see <see cref="LiftComfort"/>). A value of 0 scores 0. Needs
    /// pistes, lifts and prices.
    /// </summary>
    public sealed class ValueForMoneyProvider : PerSkillProvider
    {
        private readonly ILiftSupplySource _lifts;
        private readonly IPassPriceSource _prices;

        public ValueForMoneyProvider(IPisteSource pistes, ILiftSupplySource lifts, IPassPriceSource prices, IFeatureAvailability features = null)
            : base(pistes, features)
        {
            _lifts = lifts;
            _prices = prices;
        }

        public override ResortFactor Factor => ResortFactor.ValueForMoney;

        /// <summary>Pistes, lifts and prices exist, and slopes and at least one lift type are available (design §3).</summary>
        public override bool IsAvailable => base.IsAvailable && _lifts != null && _prices != null && FeatureGate.Any(Features, FeatureGroup.Lifts);

        public override string Describe() => base.Describe() + " A lower day-pass price, or more terrain for the same price, raises the score.";

        protected override float Compute(in FactorContext context, SkillProfile skill)
        {
            var t = context.Tuning;
            var relative = LiftComfort.Relative(_lifts.Supply(t).Comfort, LiftComfort.Best(t, Features));
            var value = PiecewiseLinear.Evaluate(t.PassValueCurve, PisteSkill.OpenKm(Source.Pistes, skill)) * LiftComfort.Multiplier(t, relative);
            return value <= 0f ? 0f : PiecewiseLinear.Evaluate(t.ValueForMoneyCurve, _prices.DayPassPrice / value);
        }
    }
}
