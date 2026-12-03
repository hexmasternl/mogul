using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Accommodation.Apartments
{
    /// <summary>The four apartment sizes (apartment-catalogue spec).</summary>
    public enum ApartmentSize
    {
        Small,
        Medium,
        Double,
        Large,
    }

    /// <summary>Regular, or Luxurious with an extra garage level at the base.</summary>
    public enum ApartmentVariant
    {
        Regular,
        Luxurious,
    }

    /// <summary>Services an apartment includes; fixed by the variant, not switchable by the player.</summary>
    [Flags]
    public enum ApartmentService
    {
        None = 0,
        Sauna = 1 << 0,
        ExtraBathroom = 1 << 1,
        Breakfast = 1 << 2,
        Whirlpool = 1 << 3,
        IndoorPool = 1 << 4,
        Butler = 1 << 5,
    }

    /// <summary>One of the 8 apartment designs: game rules only, no link to models or prefabs.</summary>
    public readonly struct ApartmentDesign : IEquatable<ApartmentDesign>
    {
        public ApartmentDesign(string id, ApartmentSize size, ApartmentVariant variant, int livingLevels, bool hasGarage,
            float2 footprintM, int units, int guestsPerUnit, ApartmentService includedServices)
        {
            Id = id;
            Size = size;
            Variant = variant;
            LivingLevels = livingLevels;
            HasGarage = hasGarage;
            FootprintM = footprintM;
            Units = units;
            GuestsPerUnit = guestsPerUnit;
            IncludedServices = includedServices;
        }

        /// <summary>Stable id, e.g. <c>apartment.small.regular</c>; never changes between game versions.</summary>
        public string Id { get; }

        public ApartmentSize Size { get; }
        public ApartmentVariant Variant { get; }

        /// <summary>Levels guests live on (the garage level not counted).</summary>
        public int LivingLevels { get; }

        public bool HasGarage { get; }

        public int TotalLevels => LivingLevels + (HasGarage ? 1 : 0);

        /// <summary>Wall footprint in metres: width along X × depth along Z, roof overhang excluded.</summary>
        public float2 FootprintM { get; }

        /// <summary>Separate family homes in the building (2 for the Double).</summary>
        public int Units { get; }

        public int GuestsPerUnit { get; }

        public int MaxGuests => Units * GuestsPerUnit;

        public ApartmentService IncludedServices { get; }

        public bool Equals(ApartmentDesign other) => Id == other.Id;

        public override bool Equals(object obj) => obj is ApartmentDesign other && Equals(other);

        public override int GetHashCode() => Id != null ? Id.GetHashCode() : 0;

        public override string ToString() => Id;
    }
}
