using Mogul.Simulation.Economy.ResortValue;

namespace Mogul.Simulation.Visitors
{
    /// <summary>How badly a visitor is hurt (visitor-injuries "Severity"); None for an unhurt visitor.</summary>
    public enum InjurySeverity : byte
    {
        None,
        Minor,
        Moderate,
    }

    /// <summary>
    /// The conditions that raise the injury chance of a run (game-play-ski-patrol-rescue design §3). Later inputs (snow
    /// surface, avalanche danger, visibility) arrive here without touching the visitor agents.
    /// </summary>
    public interface IInjuryConditions
    {
        /// <summary>The snowfall rate as the run starts (cm per game hour).</summary>
        double SnowfallCmPerHour { get; }

        /// <summary>The effective avalanche danger (1–5) of an exposed slope; null for a sheltered slope or while avalanche danger does not exist.</summary>
        int? EffectiveAvalancheDanger(int slopeId);

        /// <summary>The slope's snow-surface factor: 1.0 until a snow-surface model sets it.</summary>
        double SurfaceFactor(int slopeId);
    }

    /// <summary>No snowfall, no avalanche danger, surface factor 1.0: the conditions without a game (tests and tools).</summary>
    public sealed class CalmInjuryConditions : IInjuryConditions
    {
        public static readonly CalmInjuryConditions Instance = new CalmInjuryConditions();

        public double SnowfallCmPerHour => 0.0;

        public int? EffectiveAvalancheDanger(int slopeId) => null;

        public double SurfaceFactor(int slopeId) => 1.0;
    }

    /// <summary>The injury numbers (visitor-injuries "Injury chance", "Severity"). A rule, the same in every game.</summary>
    public sealed class InjuryTuning
    {
        /// <summary>The base chance of one slope run (0.013%), calibrated to 1–3 injuries per 1,000 skier days (task 1.2).</summary>
        public double BaseChance = 0.00013;

        /// <summary>Skill factor on the hardest colour the visitor's skill allows (or harder).</summary>
        public double HardestColourFactor = 2.5;

        /// <summary>Skill factor one colour easier than the hardest.</summary>
        public double OneEasierFactor = 1.0;

        /// <summary>Skill factor two or more colours easier than the hardest.</summary>
        public double MuchEasierFactor = 0.6;

        /// <summary>The further factor for beginners.</summary>
        public double BeginnerFactor = 1.5;

        /// <summary>The factor in heavy snowfall, from <see cref="HeavySnowfallCmPerHour"/>.</summary>
        public double SnowfallFactor = 1.3;

        public double HeavySnowfallCmPerHour = 2.0;

        /// <summary>The factor on an exposed slope with effective avalanche danger of <see cref="AvalancheDangerFrom"/> or more.</summary>
        public double AvalancheFactor = 1.5;

        public int AvalancheDangerFrom = 3;

        /// <summary>The share of injuries that are minor (the rest are moderate).</summary>
        public double MinorShare = 0.6;

        /// <summary>A minor injury's pace for the rest of the slope.</summary>
        public float MinorPace = 0.5f;

        /// <summary>Multiplies every chance (1 by default; 0 turns injuries off, a large value forces them in tests).</summary>
        public double Scale = 1.0;
    }

    /// <summary>
    /// The injury chance of a slope run and the roll (game-play-ski-patrol-rescue design §3): one function with named
    /// factors, pure and deterministic on the random stream it is given.
    /// </summary>
    public static class InjuryModel
    {
        /// <summary>The skill factor of <paramref name="skill"/> on <paramref name="colour"/>, beginners' extra factor included.</summary>
        public static double SkillFactor(VisitorSkill skill, PisteColour colour, InjuryTuning tuning)
        {
            var easier = (int)VisitorSkills.Hardest(skill) - (int)colour;
            var f = easier <= 0 ? tuning.HardestColourFactor : easier == 1 ? tuning.OneEasierFactor : tuning.MuchEasierFactor;
            return skill == VisitorSkill.Beginner ? f * tuning.BeginnerFactor : f;
        }

        /// <summary>The chance that one run of <paramref name="skill"/> down slope <paramref name="slopeId"/> (<paramref name="colour"/>) ends in an injury.</summary>
        public static double Chance(VisitorSkill skill, PisteColour colour, int slopeId, IInjuryConditions conditions, InjuryTuning tuning)
        {
            conditions ??= CalmInjuryConditions.Instance;
            var chance = tuning.BaseChance * SkillFactor(skill, colour, tuning);
            if (conditions.SnowfallCmPerHour >= tuning.HeavySnowfallCmPerHour)
            {
                chance *= tuning.SnowfallFactor;
            }

            var danger = conditions.EffectiveAvalancheDanger(slopeId);
            if (danger.HasValue && danger.Value >= tuning.AvalancheDangerFrom)
            {
                chance *= tuning.AvalancheFactor;
            }

            return chance * conditions.SurfaceFactor(slopeId) * tuning.Scale;
        }

        /// <summary>Minor with <see cref="InjuryTuning.MinorShare"/>, else moderate: one draw.</summary>
        public static InjurySeverity RollSeverity(ref Unity.Mathematics.Random random, InjuryTuning tuning) =>
            random.NextDouble() < tuning.MinorShare ? InjurySeverity.Minor : InjurySeverity.Moderate;

        /// <summary>
        /// The roll of one run: always three draws (injured?, severity, where along the run as a fraction 0–1), so the
        /// stream advances the same whatever the outcome. None when unhurt.
        /// </summary>
        public static InjurySeverity Roll(double chance, ref Unity.Mathematics.Random random, InjuryTuning tuning, out float alongFraction)
        {
            var hit = random.NextDouble() < chance;
            var severity = RollSeverity(ref random, tuning);
            alongFraction = random.NextFloat();
            return hit ? severity : InjurySeverity.None;
        }
    }
}
