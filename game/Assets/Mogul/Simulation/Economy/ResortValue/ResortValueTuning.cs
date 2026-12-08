using System;

namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>
    /// A piecewise-linear curve through points (X ascending), flat outside them (resort-value.md §3). Serializable so
    /// the designer asset can hold it.
    /// </summary>
    [Serializable]
    public sealed class ScoreCurve
    {
        public float[] X;
        public float[] Y;

        /// <summary>For the serializer.</summary>
        public ScoreCurve()
        {
        }

        public ScoreCurve(float[] x, float[] y)
        {
            if (x == null || y == null || x.Length != y.Length || x.Length == 0)
            {
                throw new ArgumentException("A curve needs as many X as Y values, at least one.");
            }

            X = x;
            Y = y;
        }

        public ScoreCurve Clone() => new ScoreCurve((float[])X.Clone(), (float[])Y.Clone());
    }

    /// <summary>Piste surfaces the Piste quality factor scores (resort-value.md §3); moguls come from the mogul level.</summary>
    [Serializable]
    public sealed class SurfaceTable
    {
        public float Corduroy;
        public float Packed;
        public float Powder;

        /// <summary>Powder for beginners (standard table only; the freerider table ignores it).</summary>
        public float PowderBeginners;

        public float Moguls1;
        public float Moguls2To3;
        public float Ice;
        public float Slush;

        public SurfaceTable Clone() => (SurfaceTable)MemberwiseClone();
    }

    /// <summary>
    /// Every number of the resort value and reputation model (resort-value.md; game-resort-value design §2–§6). The
    /// code defaults (<see cref="CreateDefault"/>) are what the tests use; <c>ResortValueSettings.asset</c> holds a copy
    /// a designer can tune, mapped onto the session at start-up. Starting values, not final balance.
    /// </summary>
    [Serializable]
    public sealed class ResortValueTuning
    {
        // Segments (§2).
        public float[] SkillShares;     // beginner, novice, intermediate, advanced, expert (before freeriders)
        public float[] BudgetShares;    // economy, standard, premium, luxury
        public float FreeriderShare;
        public float FreeriderFromAdvanced;
        public float FreeriderFromExpert;
        public float BeginnerServicesMultiplier;
        public float EconomyValueMultiplier;
        public float PremiumExpectationOffset;
        public float LuxuryExpectationOffset;
        public float FreeriderTerrainMultiplier;

        // Weights and appeal (§4).
        public float[] Weights;         // by ResortFactor
        public float DefaultExpectation;
        public float SurplusFactor;
        public float ShortfallFactor;
        public float EssentialCapMargin;

        // Peak demand D (§3).
        public float CatchmentPotential;
        public float PeakPhaseDemand;
        public int PeakHistoryDays;

        // Factor formulas (§3).
        public ScoreCurve RatioCurve;
        public ScoreCurve KmCurve;
        public float TerrainCurveShare;
        public int VarietySaturation;
        public float OnSlopesShare;
        public float RidesPerHour;
        public float ComfortDrag;
        public float ComfortFixedChair;
        public float ComfortDetachable;
        public float ComfortGondola;
        public float LiftComfortBase;

        /// <summary>
        /// Lift service multiplier from the previous day's average wait in minutes (game-play-lift-queues): 1.0 up to 5 min,
        /// 0.9 at 10, 0.7 at 20, 0.5 at 30 or more. Null (an older settings asset) uses <see cref="DefaultQueueCurve"/>.
        /// </summary>
        public ScoreCurve QueueCurve;

        public static ScoreCurve DefaultQueueCurve() => new ScoreCurve(new[] { 5f, 10f, 20f, 30f }, new[] { 1f, 0.9f, 0.7f, 0.5f });
        public SurfaceTable StandardSurfaces;
        public SurfaceTable FreeriderSurfaces;
        public float SeatsPerVisitor;
        public float MountainSeatShare;
        public float MountainSeatBonus;
        public float StayShare;
        public float StayShareReference;
        public float BedRatioShare;
        public ScoreCurve ValueForMoneyCurve;
        public ScoreCurve PassValueCurve;

        // Value bands (§5): lower bounds of Fair, Good, Very good, Excellent.
        public float[] ValueBands;

        // Reputation (§6).
        public float StartReputation;
        public float RiseRate;
        public float FallRate;
        public float MaxRatingWeight;
        public int RatingSaturation;
        public int TrendNights;
        public float TrendThreshold;
        public float[] ReputationBands; // lower bounds of Known locally, Well known, Renowned, World famous

        // Contracts (§7).
        public float ReputationFactorMin;
        public float ReputationFactorSpan;
        public float ArrivalBase;
        public float ArrivalSpan;
        public float LeaveMood;
        public float StayAppealThreshold;
        public int LowAppealNights;

        /// <summary>The code defaults from resort-value.md.</summary>
        public static ResortValueTuning CreateDefault() => new ResortValueTuning
        {
            SkillShares = new[] { 0.10f, 0.20f, 0.40f, 0.22f, 0.08f },
            BudgetShares = new[] { 0.25f, 0.45f, 0.22f, 0.08f },
            FreeriderShare = 0.05f,
            FreeriderFromAdvanced = 0.03f,
            FreeriderFromExpert = 0.02f,
            BeginnerServicesMultiplier = 2f,
            EconomyValueMultiplier = 1.5f,
            PremiumExpectationOffset = 10f,
            LuxuryExpectationOffset = 20f,
            FreeriderTerrainMultiplier = 1.5f,

            Weights = new[] { 0.22f, 0.18f, 0.12f, 0.14f, 0.10f, 0.08f, 0.06f, 0.10f },
            DefaultExpectation = 50f,
            SurplusFactor = 0.5f,
            ShortfallFactor = 2f,
            EssentialCapMargin = 15f,

            CatchmentPotential = 500f,
            PeakPhaseDemand = 1f,
            PeakHistoryDays = 7,

            RatioCurve = new ScoreCurve(new[] { 0f, 0.4f, 0.7f, 1f, 1.2f }, new[] { 0f, 20f, 50f, 80f, 100f }),
            KmCurve = new ScoreCurve(new[] { 0f, 1f, 5f, 20f, 60f, 150f }, new[] { 0f, 25f, 50f, 70f, 85f, 100f }),
            TerrainCurveShare = 0.8f,
            VarietySaturation = 10,
            OnSlopesShare = 0.8f,
            RidesPerHour = 3f,
            ComfortDrag = 0.6f,
            ComfortFixedChair = 0.8f,
            ComfortDetachable = 1f,
            ComfortGondola = 1f,
            LiftComfortBase = 0.8f,
            QueueCurve = DefaultQueueCurve(),
            StandardSurfaces = new SurfaceTable
            {
                Corduroy = 100f, Packed = 85f, Powder = 70f, PowderBeginners = 40f, Moguls1 = 60f, Moguls2To3 = 30f, Ice = 25f, Slush = 35f,
            },
            FreeriderSurfaces = new SurfaceTable
            {
                Corduroy = 50f, Packed = 60f, Powder = 100f, PowderBeginners = 100f, Moguls1 = 75f, Moguls2To3 = 95f, Ice = 25f, Slush = 35f,
            },
            SeatsPerVisitor = 0.35f,
            MountainSeatShare = 0.3f,
            MountainSeatBonus = 10f,
            StayShare = 0.5f,
            StayShareReference = 0.5f,
            BedRatioShare = 0.6f,
            ValueForMoneyCurve = new ScoreCurve(new[] { 0.8f, 1f, 1.2f, 1.5f, 2f }, new[] { 100f, 75f, 50f, 25f, 0f }),
            PassValueCurve = new ScoreCurve(new[] { 0f, 0.5f, 1f, 5f, 20f, 60f, 150f, 300f }, new[] { 0f, 10f, 15f, 30f, 45f, 60f, 75f, 85f }),

            ValueBands = new[] { 20f, 40f, 60f, 80f },

            StartReputation = 20f,
            RiseRate = 0.03f,
            FallRate = 0.06f,
            MaxRatingWeight = 0.6f,
            RatingSaturation = 50,
            TrendNights = 7,
            TrendThreshold = 1f,
            ReputationBands = new[] { 25f, 45f, 65f, 85f },

            ReputationFactorMin = 0.3f,
            ReputationFactorSpan = 1.2f,
            ArrivalBase = 0.25f,
            ArrivalSpan = 1.5f,
            LeaveMood = 20f,
            StayAppealThreshold = 25f,
            LowAppealNights = 3,
        };

        /// <summary>A deep copy, so a tuned session never changes the asset or the defaults.</summary>
        public ResortValueTuning Clone()
        {
            var copy = (ResortValueTuning)MemberwiseClone();
            copy.SkillShares = (float[])SkillShares.Clone();
            copy.BudgetShares = (float[])BudgetShares.Clone();
            copy.Weights = (float[])Weights.Clone();
            copy.RatioCurve = RatioCurve.Clone();
            copy.KmCurve = KmCurve.Clone();
            copy.QueueCurve = QueueCurve?.Clone();
            copy.StandardSurfaces = StandardSurfaces.Clone();
            copy.FreeriderSurfaces = FreeriderSurfaces.Clone();
            copy.ValueForMoneyCurve = ValueForMoneyCurve.Clone();
            copy.PassValueCurve = PassValueCurve.Clone();
            copy.ValueBands = (float[])ValueBands.Clone();
            copy.ReputationBands = (float[])ReputationBands.Clone();
            return copy;
        }
    }
}
