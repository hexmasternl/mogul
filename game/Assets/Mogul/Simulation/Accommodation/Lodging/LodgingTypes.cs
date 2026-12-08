using System;
using Mogul.Simulation.Economy.ResortValue;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Lodging
{
    /// <summary>The three lodging types (lodging-catalogue spec).</summary>
    public enum LodgingType
    {
        Chalet,
        Guesthouse,
        Hostel,
    }

    /// <summary>The three lodging sizes.</summary>
    public enum LodgingSize
    {
        Small,
        Medium,
        Large,
    }

    /// <summary>Services a lodging building includes; fixed by its type, not switchable by the player.</summary>
    [Flags]
    public enum LodgingService
    {
        None = 0,
        PrivateKitchen = 1 << 0,
        Fireplace = 1 << 1,
        Breakfast = 1 << 2,
        SharedKitchen = 1 << 3,
        CommonRoom = 1 << 4,
    }

    /// <summary>Where a lodging design may stand (lodging-catalogue "Where each type may stand").</summary>
    [Flags]
    public enum LodgingRegions
    {
        None = 0,
        Valley = 1 << 0,
        Mountain = 1 << 1,
    }

    /// <summary>
    /// The visitor budgets a building attracts, in whole percent summing to 100 (lodging-catalogue "Budget mix by type").
    /// </summary>
    public readonly struct BudgetMix : IEquatable<BudgetMix>
    {
        public BudgetMix(int economy, int standard, int premium, int luxury)
        {
            if (economy < 0 || standard < 0 || premium < 0 || luxury < 0 || economy + standard + premium + luxury != 100)
            {
                throw new ArgumentException("A budget mix needs four non-negative shares summing to 100 %.");
            }

            Economy = economy;
            Standard = standard;
            Premium = premium;
            Luxury = luxury;
        }

        /// <summary>A Regular apartment or hotel: 50 % economy, 50 % standard (visitor-arrivals "Stay groups have a budget").</summary>
        public static readonly BudgetMix Regular = new BudgetMix(50, 50, 0, 0);

        /// <summary>A Luxurious apartment or hotel: 50 % premium, 50 % luxury.</summary>
        public static readonly BudgetMix Luxurious = new BudgetMix(0, 0, 50, 50);

        public int Economy { get; }
        public int Standard { get; }
        public int Premium { get; }
        public int Luxury { get; }

        /// <summary>False for <c>default</c> (no shares); such a mix is treated as <see cref="Regular"/>.</summary>
        public bool IsSet => Economy + Standard + Premium + Luxury == 100;

        /// <summary>
        /// The budget at <paramref name="roll"/> in [0, 1): economy for the first share, then standard, premium and luxury.
        /// An unset mix uses <see cref="Regular"/>.
        /// </summary>
        public VisitorBudget Pick(float roll)
        {
            var mix = IsSet ? this : Regular;
            var at = roll * 100f;
            if (at < mix.Economy) return VisitorBudget.Economy;
            if (at < mix.Economy + mix.Standard) return VisitorBudget.Standard;
            if (at < mix.Economy + mix.Standard + mix.Premium) return VisitorBudget.Premium;
            if (mix.Luxury > 0) return VisitorBudget.Luxury;
            // roll rounding past the last non-zero share
            return mix.Premium > 0 ? VisitorBudget.Premium : mix.Standard > 0 ? VisitorBudget.Standard : VisitorBudget.Economy;
        }

        /// <summary>The share of <paramref name="budget"/> in percent.</summary>
        public int PercentOf(VisitorBudget budget) => budget switch
        {
            VisitorBudget.Economy => Economy,
            VisitorBudget.Standard => Standard,
            VisitorBudget.Premium => Premium,
            _ => Luxury,
        };

        public bool Equals(BudgetMix other) =>
            Economy == other.Economy && Standard == other.Standard && Premium == other.Premium && Luxury == other.Luxury;

        public override bool Equals(object obj) => obj is BudgetMix other && Equals(other);

        public override int GetHashCode() => ((Economy * 101 + Standard) * 101 + Premium) * 101 + Luxury;

        public override string ToString() => $"E{Economy}/S{Standard}/P{Premium}/L{Luxury}";
    }

    /// <summary>One of the 9 lodging designs: game rules only, no link to models or prefabs.</summary>
    public readonly struct LodgingDesign : IEquatable<LodgingDesign>
    {
        public LodgingDesign(string id, LodgingType type, LodgingSize size, int units, int guests, float2 footprintM, int levels,
            LodgingService includedServices, LodgingRegions allowedRegions, BudgetMix budgetMix)
        {
            Id = id;
            Type = type;
            Size = size;
            Units = units;
            Guests = guests;
            FootprintM = footprintM;
            Levels = levels;
            IncludedServices = includedServices;
            AllowedRegions = allowedRegions;
            BudgetMix = budgetMix;
        }

        /// <summary>Stable id, e.g. <c>chalet.small</c>; never changes between game versions.</summary>
        public string Id { get; }

        public LodgingType Type { get; }

        public LodgingSize Size { get; }

        /// <summary>Houses (chalet: 1), rooms (guesthouse) or beds (hostel).</summary>
        public int Units { get; }

        /// <summary>Maximum guests.</summary>
        public int Guests { get; }

        /// <summary>Wall footprint in metres: width along X × depth along Z, roof overhang excluded.</summary>
        public float2 FootprintM { get; }

        public int Levels { get; }

        public LodgingService IncludedServices { get; }

        public LodgingRegions AllowedRegions { get; }

        /// <summary>True for guesthouses and hostels: the whole footprint must lie in the valley.</summary>
        public bool ValleyOnly => (AllowedRegions & LodgingRegions.Mountain) == 0;

        public BudgetMix BudgetMix { get; }

        public bool Equals(LodgingDesign other) => Id == other.Id;

        public override bool Equals(object obj) => obj is LodgingDesign other && Equals(other);

        public override int GetHashCode() => Id != null ? Id.GetHashCode() : 0;

        public override string ToString() => Id;
    }
}
