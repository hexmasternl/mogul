using System;

namespace Mogul.Simulation.Accommodation.Hotels
{
    /// <summary>The three hotel sizes (hotel-catalogue spec); the size fixes the number of stories.</summary>
    public enum HotelSize
    {
        Small,
        Medium,
        Large,
    }

    /// <summary>Regular or Luxurious: same massing and capacity, a different facade and more add-ons.</summary>
    public enum HotelVariant
    {
        Regular,
        Luxurious,
    }

    /// <summary>Straight runs in one line; Angled has one 30° bend at the entrance block (hotel-layout spec).</summary>
    public enum HotelShape
    {
        Straight,
        Angled,
    }

    /// <summary>Optional hotel add-ons. They change no geometry and no room count.</summary>
    [Flags]
    public enum HotelAddOn
    {
        None = 0,
        SwimmingPool = 1 << 0,
        Sauna = 1 << 1,
        Bar = 1 << 2,
        Restaurant = 1 << 3,
        Spa = 1 << 4,
        MassageSalon = 1 << 5,
        Nightclub = 1 << 6,
        SushiRestaurant = 1 << 7,
    }

    /// <summary>One of the 6 hotel designs: game rules only, no link to models.</summary>
    public readonly struct HotelDesign : IEquatable<HotelDesign>
    {
        public HotelDesign(string id, HotelSize size, HotelVariant variant, int stories, int maxSectionsPerWing, HotelAddOn allowedAddOns)
        {
            Id = id;
            Size = size;
            Variant = variant;
            Stories = stories;
            MaxSectionsPerWing = maxSectionsPerWing;
            AllowedAddOns = allowedAddOns;
        }

        /// <summary>Stable id, e.g. <c>hotel.large.luxurious</c>; never changes between game versions.</summary>
        public string Id { get; }

        public HotelSize Size { get; }

        public HotelVariant Variant { get; }

        /// <summary>Stories including the ground floor; fixed by the size.</summary>
        public int Stories { get; }

        /// <summary>Floors with guest rooms: every story above the ground floor.</summary>
        public int GuestFloors => Stories - 1;

        public int MaxSectionsPerWing { get; }

        public HotelAddOn AllowedAddOns { get; }

        public bool Equals(HotelDesign other) => Id == other.Id;

        public override bool Equals(object obj) => obj is HotelDesign other && Equals(other);

        public override int GetHashCode() => Id != null ? Id.GetHashCode() : 0;

        public override string ToString() => Id;
    }
}
