using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Accommodation options and stars (game-play-structure-details design §4) for apartments, hotels and lodging
    /// (game-play-chalets-guesthouses-hostels design §4).
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>The enabled options of every apartment, hotel and lodging building.</summary>
        public AccommodationOptionsBook AccommodationOptions { get; } = new AccommodationOptionsBook();

        /// <summary>Raised after an accommodation building's options changed.</summary>
        public event Action<StructureRef> AccommodationChanged;

        /// <summary>Whether <paramref name="building"/> is a standing apartment, hotel or lodging building.</summary>
        public bool AccommodationExists(StructureRef building) => building.Kind switch
        {
            StructureKind.Hotel => Hotels.Find(building.Id) != null,
            StructureKind.Apartment => Apartments.Find(building.Id) != null,
            StructureKind.Lodging => Lodging.Find(building.Id) != null,
            _ => false,
        };

        /// <summary>The options <paramref name="building"/> can have; empty when it is not a standing accommodation building.</summary>
        public IReadOnlyList<AccommodationOption> OptionsOf(StructureRef building)
        {
            switch (building.Kind)
            {
                case StructureKind.Hotel:
                    var hotel = Hotels.Find(building.Id);
                    if (hotel != null)
                    {
                        return AccommodationOptionTable.OptionsFor(hotel.Design);
                    }

                    break;
                case StructureKind.Apartment:
                    if (Apartments.Find(building.Id) != null)
                    {
                        return AccommodationOptionTable.OptionsForApartment;
                    }

                    break;
                case StructureKind.Lodging:
                    var lodging = Lodging.Find(building.Id);
                    if (lodging != null)
                    {
                        return AccommodationOptionTable.OptionsFor(lodging.Design.Type);
                    }

                    break;
            }

            return Array.Empty<AccommodationOption>();
        }

        /// <summary><paramref name="building"/>'s stars from its variant and enabled options.</summary>
        public StarRating StarsOf(StructureRef building)
        {
            var enabled = AccommodationOptions.Of(building).EnabledCount;
            var count = OptionsOf(building).Count;
            switch (building.Kind)
            {
                case StructureKind.Hotel:
                    return StarRating.For(Hotels.Find(building.Id)?.Design.Variant == HotelVariant.Luxurious, enabled, count);
                case StructureKind.Apartment:
                    return StarRating.For(
                        Apartments.Find(building.Id)?.Design.Variant == Mogul.Simulation.Accommodation.Apartments.ApartmentVariant.Luxurious, enabled, count);
                case StructureKind.Lodging:
                    var lodging = Lodging.Find(building.Id);
                    return lodging != null ? StarRating.For(lodging.Design.Type, enabled, count) : StarRating.For(false, 0, 0);
                default:
                    return StarRating.For(false, enabled, count);
            }
        }

        /// <summary>
        /// What a guest pays per night at <paramref name="building"/>'s stars, from this game's balance (design D3): hotels
        /// and apartments by their own table for both variants, chalets by size, guesthouses and hostels by type.
        /// </summary>
        public double NightlyValueOf(StructureRef building)
        {
            var stars = StarsOf(building);
            switch (building.Kind)
            {
                case StructureKind.Hotel:
                    return NightlyValue.PerGuest(Balance, true, stars.Stars);
                case StructureKind.Lodging:
                    var lodging = Lodging.Find(building.Id);
                    if (lodging != null)
                    {
                        // Out-of-range stars clamp to the type's range (design §4).
                        var type = lodging.Design.Type;
                        var clamped = Math.Max(StarRating.LowestStar(type), Math.Min(StarRating.TopStar(type), stars.Stars));
                        return NightlyValue.PerGuest(Balance, type, lodging.Design.Size, clamped);
                    }

                    return NightlyValue.PerGuest(Balance, true, stars.Stars);
                default:
                    return NightlyValue.PerGuest(Balance, false, stars.Stars);
            }
        }

        /// <summary>
        /// The visitor budgets <paramref name="building"/> attracts (game-play-chalets-guesthouses-hostels design §5): a
        /// lodging type's mix, or Regular (economy, standard) / Luxurious (premium, luxury) for apartments and hotels by
        /// variant. Unset (<c>default</c>) when it does not stand.
        /// </summary>
        public Mogul.Simulation.Accommodation.Lodging.BudgetMix BudgetsOf(StructureRef building)
        {
            switch (building.Kind)
            {
                case StructureKind.Hotel:
                    var hotel = Hotels.Find(building.Id);
                    return hotel == null ? default
                        : hotel.Design.Variant == HotelVariant.Luxurious ? Mogul.Simulation.Accommodation.Lodging.BudgetMix.Luxurious
                        : Mogul.Simulation.Accommodation.Lodging.BudgetMix.Regular;
                case StructureKind.Apartment:
                    var apartment = Apartments.Find(building.Id);
                    return apartment == null ? default
                        : apartment.Design.Variant == Mogul.Simulation.Accommodation.Apartments.ApartmentVariant.Luxurious
                            ? Mogul.Simulation.Accommodation.Lodging.BudgetMix.Luxurious
                            : Mogul.Simulation.Accommodation.Lodging.BudgetMix.Regular;
                case StructureKind.Lodging:
                    return Lodging.Find(building.Id)?.Design.BudgetMix ?? default;
                default:
                    return default;
            }
        }

        /// <summary>The guests <paramref name="building"/> sleeps at most; 0 when it does not stand.</summary>
        public int GuestCapacityOf(StructureRef building) => building.Kind switch
        {
            StructureKind.Hotel => Hotels.Find(building.Id)?.MaxGuests ?? 0,
            StructureKind.Apartment => Apartments.Find(building.Id)?.Design.MaxGuests ?? 0,
            StructureKind.Lodging => Lodging.Find(building.Id)?.Design.Guests ?? 0,
            _ => 0,
        };

        /// <summary>
        /// <see cref="OptionChangeKind.Enabled"/> when <paramref name="option"/> may be switched on <paramref name="building"/>,
        /// otherwise why not (not found, not allowed).
        /// </summary>
        public OptionChangeKind CheckOption(StructureRef building, AccommodationOption option)
        {
            if (!AccommodationExists(building))
            {
                return OptionChangeKind.NotFound;
            }

            foreach (var allowed in OptionsOf(building))
            {
                if (allowed == option)
                {
                    return OptionChangeKind.Enabled;
                }
            }

            return OptionChangeKind.NotAllowed;
        }

        internal void RaiseAccommodationChanged(StructureRef building)
        {
            ResortValue.MarkResortChanged();
            AccommodationChanged?.Invoke(building);
        }
    }
}
