using System.Collections.Generic;
using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Visitors;

namespace Mogul.UI.Build
{
    /// <summary>One element a build picker offers: its catalogue id (the thumbnail key), name and card category.</summary>
    public readonly struct BuildPickerElement
    {
        public BuildPickerElement(string picker, string id, string name, BuildCardCategory category)
        {
            Picker = picker;
            Id = id;
            Name = name;
            Category = category;
        }

        /// <summary>"Lifts", "Accommodation" or "Services".</summary>
        public string Picker { get; }

        public string Id { get; }

        public string Name { get; }

        public BuildCardCategory Category { get; }

        public override string ToString() => $"{Picker}: {Name} ({Id})";
    }

    /// <summary>
    /// Every element the build pickers offer, from the same catalogues the pickers are built from (game-ui-build-cards
    /// design §5–§6): the thumbnail baker renders each of them and the coverage check asks the thumbnail set for each.
    /// A catalogue added to a picker must be added here too (the coverage test compares this list with the cards the
    /// pickers build).
    /// </summary>
    public static class BuildPickerElements
    {
        public const string Lifts = "Lifts";
        public const string Accommodation = "Accommodation";
        public const string Services = "Services";
        public const string FoodAndDrink = "Food & drink";

        /// <summary>The lift type choice: tow lifts, gondolas, cable cars.</summary>
        public static IEnumerable<BuildPickerElement> LiftTypes()
        {
            foreach (var type in TowLiftCatalogue.All)
            {
                yield return new BuildPickerElement(Lifts, type.Id, type.DisplayName, BuildCardCategory.Lift);
            }

            foreach (var type in Mogul.Simulation.Lifts.Chair.ChairLiftCatalogue.All)
            {
                yield return new BuildPickerElement(Lifts, type.Id, type.DisplayName, BuildCardCategory.Lift);
            }

            foreach (var type in Mogul.Simulation.Lifts.Detachable.DetachableLiftCatalogue.All)
            {
                yield return new BuildPickerElement(Lifts, type.Id, type.DisplayName, BuildCardCategory.Lift);
            }

            foreach (var type in GondolaLiftCatalogue.All)
            {
                yield return new BuildPickerElement(Lifts, type.Id, type.DisplayName, BuildCardCategory.Lift);
            }

            foreach (var type in CableCarCatalogue.All)
            {
                yield return new BuildPickerElement(Lifts, type.Id, type.DisplayName, BuildCardCategory.Lift);
            }
        }

        /// <summary>The accommodation choice: apartments, chalets, guesthouses, hostels.</summary>
        public static IEnumerable<BuildPickerElement> AccommodationDesigns()
        {
            foreach (var design in AccommodationDesign.All)
            {
                yield return new BuildPickerElement(Accommodation, design.Id, Apartment.ApartmentDesignPicker.NameOf(design),
                    BuildCardCategory.Accommodation);
            }
        }

        /// <summary>The Services picker: service buildings, parking lot, ski garden and school, retail, amenities.</summary>
        public static IEnumerable<BuildPickerElement> ServiceItems()
        {
            foreach (var design in ServiceBuildingCatalogue.All)
            {
                yield return new BuildPickerElement(Services, design.Id, design.Name, BuildCardCategory.Service);
            }

            foreach (var type in ParkingLotTypes.All)
            {
                yield return new BuildPickerElement(Services, type.Id, type.Name, BuildCardCategory.Service);
            }
            yield return new BuildPickerElement(Services, SkiSchoolCatalogue.SkiGardenId, SkiSchoolCatalogue.GardenItem.Name, BuildCardCategory.Service);
            yield return new BuildPickerElement(Services, SkiSchoolCatalogue.SkiSchoolId, SkiSchoolCatalogue.SchoolItem.Name, BuildCardCategory.Service);
            foreach (var design in RetailCatalogue.All)
            {
                yield return new BuildPickerElement(Services, design.Id, design.Name, BuildCardCategory.Service);
            }

            foreach (var design in AmenityCatalogue.All)
            {
                yield return new BuildPickerElement(Services, design.Id, design.Name, BuildCardCategory.Service);
            }
        }

        /// <summary>The buildable food and drink designs (game-play-food-drink-catalogue-expansion 7.4), all three tabs.</summary>
        public static IEnumerable<BuildPickerElement> VenueDesigns()
        {
            foreach (var design in VenueCatalogue.Buildable)
            {
                yield return new BuildPickerElement(FoodAndDrink, design.Id, design.Name, BuildCardCategory.Service);
            }
        }

        /// <summary>Every element of every build picker, picker by picker.</summary>
        public static IEnumerable<BuildPickerElement> All()
        {
            foreach (var e in LiftTypes())
            {
                yield return e;
            }

            foreach (var e in AccommodationDesigns())
            {
                yield return e;
            }

            foreach (var e in ServiceItems())
            {
                yield return e;
            }

            foreach (var e in VenueDesigns())
            {
                yield return e;
            }
        }
    }
}
