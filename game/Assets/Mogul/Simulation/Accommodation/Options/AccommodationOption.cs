using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Hotels;

namespace Mogul.Simulation.Accommodation.Options
{
    /// <summary>Optional apartment add-ons; every apartment can have all five (accommodation-options spec "Apartment options").</summary>
    [Flags]
    public enum ApartmentAddOn
    {
        None = 0,
        SkiRoom = 1 << 0,
        Playroom = 1 << 1,
        Laundry = 1 << 2,
        GroceryDelivery = 1 << 3,
        SkiPassDesk = 1 << 4,
    }

    /// <summary>
    /// Every switchable accommodation option: the eight <see cref="HotelAddOn"/> values followed by the five
    /// <see cref="ApartmentAddOn"/> values. The ordinal is the bit in <see cref="AccommodationOptions.Flags"/>.
    /// </summary>
    public enum AccommodationOption
    {
        SwimmingPool,
        Sauna,
        Bar,
        Restaurant,
        Spa,
        MassageSalon,
        Nightclub,
        SushiRestaurant,
        SkiRoom,
        Playroom,
        Laundry,
        GroceryDelivery,
        SkiPassDesk,
    }

    /// <summary>One option's price and running cost (game-play-structure-details design §4).</summary>
    public readonly struct AccommodationOptionPrice
    {
        public AccommodationOptionPrice(AccommodationOption option, string name, long priceTaler, long runningPerDayTaler)
        {
            Option = option;
            Name = name;
            PriceTaler = priceTaler;
            RunningPerDayTaler = runningPerDayTaler;
        }

        public AccommodationOption Option { get; }

        public string Name { get; }

        public long PriceTaler { get; }

        public long RunningPerDayTaler { get; }

        /// <summary>The daily running cost ÷ 24.</summary>
        public double RunningPerHourTaler => RunningPerDayTaler / 24.0;
    }

    /// <summary>
    /// The option table (tunable data like the price list; design §4, values from docs/accomodations.md §4 where the
    /// doc has them, the rest provisional), and which options a hotel or apartment can have.
    /// </summary>
    public static class AccommodationOptionTable
    {
        public const int HotelOptionCount = 8;
        public const int ApartmentOptionCount = 5;

        private static readonly AccommodationOptionPrice[] Prices =
        {
            new AccommodationOptionPrice(AccommodationOption.SwimmingPool, "Swimming pool", 900_000, 700),
            new AccommodationOptionPrice(AccommodationOption.Sauna, "Sauna", 60_000, 120),
            new AccommodationOptionPrice(AccommodationOption.Bar, "Bar", 80_000, 250),
            new AccommodationOptionPrice(AccommodationOption.Restaurant, "Restaurant", 250_000, 600),
            new AccommodationOptionPrice(AccommodationOption.Spa, "Spa", 350_000, 500),
            new AccommodationOptionPrice(AccommodationOption.MassageSalon, "Massage salon", 150_000, 300),
            new AccommodationOptionPrice(AccommodationOption.Nightclub, "Nightclub", 300_000, 450),
            new AccommodationOptionPrice(AccommodationOption.SushiRestaurant, "Sushi restaurant", 280_000, 650),
            new AccommodationOptionPrice(AccommodationOption.SkiRoom, "Ski room", 40_000, 30),
            new AccommodationOptionPrice(AccommodationOption.Playroom, "Playroom", 25_000, 20),
            new AccommodationOptionPrice(AccommodationOption.Laundry, "Laundry", 20_000, 30),
            new AccommodationOptionPrice(AccommodationOption.GroceryDelivery, "Grocery delivery", 10_000, 60),
            new AccommodationOptionPrice(AccommodationOption.SkiPassDesk, "Ski pass desk", 10_000, 140),
        };

        private static readonly AccommodationOption[] ApartmentOptions =
        {
            AccommodationOption.SkiRoom, AccommodationOption.Playroom, AccommodationOption.Laundry, AccommodationOption.GroceryDelivery,
            AccommodationOption.SkiPassDesk,
        };

        /// <summary>Every option in ordinal order.</summary>
        public static IReadOnlyList<AccommodationOptionPrice> All => Prices;

        public static AccommodationOptionPrice Get(AccommodationOption option) => Prices[(int)option];

        public static bool IsHotelOption(AccommodationOption option) => option <= AccommodationOption.SushiRestaurant;

        public static HotelAddOn ToHotelAddOn(AccommodationOption option) =>
            IsHotelOption(option) ? (HotelAddOn)(1 << (int)option) : HotelAddOn.None;

        public static ApartmentAddOn ToApartmentAddOn(AccommodationOption option) =>
            IsHotelOption(option) ? ApartmentAddOn.None : (ApartmentAddOn)(1 << ((int)option - (int)AccommodationOption.SkiRoom));

        /// <summary>The options of a hotel of <paramref name="design"/>: the add-ons its variant allows, in table order.</summary>
        public static IReadOnlyList<AccommodationOption> OptionsFor(in HotelDesign design)
        {
            var list = new List<AccommodationOption>(HotelOptionCount);
            for (var i = 0; i < HotelOptionCount; i++)
            {
                if ((design.AllowedAddOns & (HotelAddOn)(1 << i)) != 0)
                {
                    list.Add((AccommodationOption)i);
                }
            }

            return list;
        }

        /// <summary>The five options of every apartment.</summary>
        public static IReadOnlyList<AccommodationOption> OptionsForApartment => ApartmentOptions;
    }
}
