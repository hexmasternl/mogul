using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;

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

        // Lodging-only options (game-play-chalets-guesthouses-hostels design §4); only ever appended.
        HotTub,
        PrivateChef,
        HalfBoard,
        PetFriendly,
        ApreSkiBar,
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
            new AccommodationOptionPrice(AccommodationOption.HotTub, "Hot tub", 40_000, 90),
            new AccommodationOptionPrice(AccommodationOption.PrivateChef, "Private chef", 30_000, 450),
            new AccommodationOptionPrice(AccommodationOption.HalfBoard, "Half board", 50_000, 200),
            new AccommodationOptionPrice(AccommodationOption.PetFriendly, "Pet-friendly", 5_000, 20),
            new AccommodationOptionPrice(AccommodationOption.ApreSkiBar, "Après-ski bar", 120_000, 350),
        };

        // accommodation-options spec "Lodging options": four per type, in the spec's table order.
        private static readonly AccommodationOption[] ChaletOptions =
        {
            AccommodationOption.Sauna, AccommodationOption.HotTub, AccommodationOption.PrivateChef, AccommodationOption.GroceryDelivery,
        };

        private static readonly AccommodationOption[] GuesthouseOptions =
        {
            AccommodationOption.HalfBoard, AccommodationOption.Sauna, AccommodationOption.SkiRoom, AccommodationOption.PetFriendly,
        };

        private static readonly AccommodationOption[] HostelOptions =
        {
            AccommodationOption.Bar, AccommodationOption.ApreSkiBar, AccommodationOption.SkiRoom, AccommodationOption.Laundry,
        };

        private static readonly AccommodationOption[] ApartmentOptions =
        {
            AccommodationOption.SkiRoom, AccommodationOption.Playroom, AccommodationOption.Laundry, AccommodationOption.GroceryDelivery,
            AccommodationOption.SkiPassDesk,
        };

        /// <summary>
        /// The option's stable balance file key, its name in kebab case (<c>swimming-pool</c>, <c>apre-ski-bar</c>).
        /// </summary>
        public static string KeyOf(AccommodationOption option)
        {
            var name = option.ToString();
            var key = new System.Text.StringBuilder(name.Length + 4);
            for (var i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]))
                {
                    key.Append('-');
                }

                key.Append(char.ToLowerInvariant(name[i]));
            }

            return key.ToString();
        }

        /// <summary>Every option in ordinal order.</summary>
        public static IReadOnlyList<AccommodationOptionPrice> All => Prices;

        public static AccommodationOptionPrice Get(AccommodationOption option) => Prices[(int)option];

        public static bool IsHotelOption(AccommodationOption option) => option <= AccommodationOption.SushiRestaurant;

        public static HotelAddOn ToHotelAddOn(AccommodationOption option) =>
            IsHotelOption(option) ? (HotelAddOn)(1 << (int)option) : HotelAddOn.None;

        /// <summary>Whether <paramref name="option"/> is one of the five apartment add-ons.</summary>
        public static bool IsApartmentOption(AccommodationOption option) =>
            option >= AccommodationOption.SkiRoom && option <= AccommodationOption.SkiPassDesk;

        public static ApartmentAddOn ToApartmentAddOn(AccommodationOption option) =>
            IsApartmentOption(option) ? (ApartmentAddOn)(1 << ((int)option - (int)AccommodationOption.SkiRoom)) : ApartmentAddOn.None;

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

        /// <summary>The four options of every lodging building of <paramref name="type"/> (accommodation-options spec "Lodging options").</summary>
        public static IReadOnlyList<AccommodationOption> OptionsFor(LodgingType type) => type switch
        {
            LodgingType.Chalet => ChaletOptions,
            LodgingType.Guesthouse => GuesthouseOptions,
            _ => HostelOptions,
        };
    }
}
