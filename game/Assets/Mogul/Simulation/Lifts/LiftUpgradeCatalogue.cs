using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Lifts
{
    /// <summary>
    /// The five lift families, in tier order (lift-replacement "Eligible target types"): tow lifts &lt; fixed-grip
    /// chairlifts &lt; detachable chairlifts &lt; gondolas &lt; cable cars.
    /// </summary>
    public enum LiftFamily
    {
        Tow = 0,
        FixedGrip = 1,
        Detachable = 2,
        Gondola = 3,
        CableCar = 4,
    }

    /// <summary>Which families an upgrade fits, as flags.</summary>
    [Flags]
    public enum LiftFamilies
    {
        None = 0,
        Tow = 1,
        FixedGrip = 2,
        Detachable = 4,
        Gondola = 8,
        CableCar = 16,
        All = Tow | FixedGrip | Detachable | Gondola | CableCar,
    }

    /// <summary>The family of a lift type id, from the lift catalogues.</summary>
    public static class LiftFamilyOf
    {
        /// <summary>The family of <paramref name="typeId"/>; false for an unknown id.</summary>
        public static bool TryGet(string typeId, out LiftFamily family)
        {
            if (Tow.TowLiftCatalogue.TryGet(typeId, out _))
            {
                family = LiftFamily.Tow;
                return true;
            }

            if (Chair.ChairLiftCatalogue.TryGet(typeId, out _))
            {
                family = LiftFamily.FixedGrip;
                return true;
            }

            if (Detachable.DetachableLiftCatalogue.TryGet(typeId, out _))
            {
                family = LiftFamily.Detachable;
                return true;
            }

            if (Gondola.GondolaLiftCatalogue.TryGet(typeId, out _))
            {
                family = LiftFamily.Gondola;
                return true;
            }

            if (CableCar.CableCarCatalogue.TryGet(typeId, out _))
            {
                family = LiftFamily.CableCar;
                return true;
            }

            family = default;
            return false;
        }

        public static LiftFamily Get(string typeId) =>
            TryGet(typeId, out var family) ? family : throw new ArgumentException($"Unknown lift type '{typeId}'.", nameof(typeId));

        /// <summary>The flag of one family.</summary>
        public static LiftFamilies Flag(LiftFamily family) => (LiftFamilies)(1 << (int)family);
    }

    /// <summary>
    /// One lift upgrade as data (lift-upgrades "Upgrade catalogue", design §1): a stable id, its name and effect text, the
    /// families it fits, its price as a share of the lift's line price, its work time in game days, the research node
    /// that unlocks it, the upgrade it needs first (or null) and the factors it applies to the lift once fitted.
    /// </summary>
    public sealed class LiftUpgrade
    {
        public LiftUpgrade(string id, string name, string effect, LiftFamilies fits, double priceShare, int workDays, string researchNodeId,
            string needsId = null, float spacingFactor = 1f, float maxSpeedFactor = 1f, double wearFactor = 1.0, float comfortBonus = 0f,
            double runningCostFactor = 1.0, bool fitsCovers = false)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Effect = effect ?? string.Empty;
            Fits = fits;
            PriceShare = priceShare;
            WorkDays = workDays;
            ResearchNodeId = researchNodeId;
            NeedsId = needsId;
            SpacingFactor = spacingFactor;
            MaxSpeedFactor = maxSpeedFactor;
            WearFactor = wearFactor;
            ComfortBonus = comfortBonus;
            RunningCostFactor = runningCostFactor;
            FitsCovers = fitsCovers;
        }

        /// <summary>Stable id, never changed between versions (saves and research nodes refer to it).</summary>
        public string Id { get; }

        public string Name { get; }

        /// <summary>The short effect text the lift panel shows.</summary>
        public string Effect { get; }

        public LiftFamilies Fits { get; }

        /// <summary>The price as a share of the lift's line price (0.15 = 15 %).</summary>
        public double PriceShare { get; }

        /// <summary>How long the lift is closed for the work, in game days.</summary>
        public int WorkDays { get; }

        /// <summary>The research node whose invention unlocks it.</summary>
        public string ResearchNodeId { get; }

        /// <summary>The upgrade that must be fitted first; null when none.</summary>
        public string NeedsId { get; }

        /// <summary>Multiplies the carrier spacing (Extra carriers: 0.8).</summary>
        public float SpacingFactor { get; }

        /// <summary>Multiplies the maximum line speed (Stronger drive: 1.15).</summary>
        public float MaxSpeedFactor { get; }

        /// <summary>Multiplies the wear rate (Heavy-duty sheaves: 0.75).</summary>
        public double WearFactor { get; }

        /// <summary>Added to the rider comfort (Heated seats: +10).</summary>
        public float ComfortBonus { get; }

        /// <summary>Multiplies the running cost; fitted upgrades' factors multiply.</summary>
        public double RunningCostFactor { get; }

        /// <summary>Fits the weather covers (detachable-lift-operation "Fitting and removing covers").</summary>
        public bool FitsCovers { get; }

        public bool FitsFamily(LiftFamily family) => (Fits & LiftFamilyOf.Flag(family)) != 0;

        public override string ToString() => Id;
    }

    /// <summary>
    /// The lift upgrades (lift-upgrades "Upgrade catalogue"). Values are tunable assumptions from triage; Heavy-duty
    /// sheaves is new so that tow lifts, gondolas and cable cars each have three upgrades.
    /// </summary>
    public static class LiftUpgradeCatalogue
    {
        public const string ExtraCarriersId = "upgrade.lift.extra-carriers";
        public const string StrongerDriveId = "upgrade.lift.stronger-drive";
        public const string HeavyDutySheavesId = "upgrade.lift.heavy-duty-sheaves";
        public const string WeatherCoversId = "upgrade.lift.weather-covers";
        public const string HeatedSeatsId = "upgrade.lift.heated-seats";

        public const string ExtraCarriersNode = "research.lifts.extra-carriers";
        public const string WeatherCoversNode = "research.lifts.weather-covers";
        public const string HeatedSeatsNode = "research.lifts.heated-seats";
        public const string StrongerDriveNode = "research.operations.stronger-drive";
        public const string HeavyDutySheavesNode = "research.operations.heavy-duty-sheaves";

        public static readonly LiftUpgrade ExtraCarriers = new LiftUpgrade(ExtraCarriersId, "Extra carriers",
            "25 % more carriers on the line: more riders per hour. Running cost +10 %.",
            LiftFamilies.Tow | LiftFamilies.FixedGrip | LiftFamilies.Detachable | LiftFamilies.Gondola, 0.15, 2, ExtraCarriersNode,
            spacingFactor: 0.8f, runningCostFactor: 1.1);

        public static readonly LiftUpgrade StrongerDrive = new LiftUpgrade(StrongerDriveId, "Stronger drive",
            "Top line speed +15 %. Running cost +10 %.",
            LiftFamilies.All, 0.20, 3, StrongerDriveNode, maxSpeedFactor: 1.15f, runningCostFactor: 1.1);

        public static readonly LiftUpgrade HeavyDutySheaves = new LiftUpgrade(HeavyDutySheavesId, "Heavy-duty sheaves",
            "The lift wears 25 % slower.",
            LiftFamilies.All, 0.10, 1, HeavyDutySheavesNode, wearFactor: 0.75);

        public static readonly LiftUpgrade WeatherCovers = new LiftUpgrade(WeatherCoversId, "Weather covers",
            "Bubble covers on every chair: comfort 80.",
            LiftFamilies.Detachable, 0.12, 2, WeatherCoversNode, fitsCovers: true);

        public static readonly LiftUpgrade HeatedSeats = new LiftUpgrade(HeatedSeatsId, "Heated seats",
            "Warm seats: comfort +10.",
            LiftFamilies.Detachable, 0.08, 2, HeatedSeatsNode, needsId: WeatherCoversId, comfortBonus: 10f);

        private static readonly LiftUpgrade[] Upgrades = { ExtraCarriers, StrongerDrive, HeavyDutySheaves, WeatherCovers, HeatedSeats };

        /// <summary>Every upgrade in panel order.</summary>
        public static IReadOnlyList<LiftUpgrade> All => Upgrades;

        public static bool TryGet(string id, out LiftUpgrade upgrade)
        {
            foreach (var u in Upgrades)
            {
                if (u.Id == id)
                {
                    upgrade = u;
                    return true;
                }
            }

            upgrade = null;
            return false;
        }

        public static LiftUpgrade Get(string id) =>
            TryGet(id, out var upgrade) ? upgrade : throw new ArgumentException($"Unknown lift upgrade '{id}'.", nameof(id));

        /// <summary>The upgrades that fit a lift family, in panel order.</summary>
        public static List<LiftUpgrade> For(LiftFamily family)
        {
            var result = new List<LiftUpgrade>();
            foreach (var u in Upgrades)
            {
                if (u.FitsFamily(family))
                {
                    result.Add(u);
                }
            }

            return result;
        }

        /// <summary>The upgrades that fit a lift type (by its catalogue id); none for an unknown id.</summary>
        public static List<LiftUpgrade> ForType(string typeId) =>
            LiftFamilyOf.TryGet(typeId, out var family) ? For(family) : new List<LiftUpgrade>();
    }
}
