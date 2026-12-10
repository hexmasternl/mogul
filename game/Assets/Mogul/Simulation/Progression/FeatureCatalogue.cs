using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Progression
{
    /// <summary>The groups of buildable features (game-visitor-park-evaluation design §1).</summary>
    public enum FeatureGroup
    {
        Lifts,
        Accommodation,
        FoodAndDrink,
        Services,
        Terrain,
    }

    /// <summary>
    /// One buildable feature: a stable id, a player-readable name, its group and the build catalogue items it covers
    /// (patterns with at most one <c>*</c>, such as <c>apartment.*.regular</c>), which tie it to the research locks.
    /// </summary>
    public sealed class FeatureDefinition
    {
        public FeatureDefinition(string id, string name, FeatureGroup group, params string[] itemPatterns)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Group = group;
            ItemPatterns = itemPatterns ?? Array.Empty<string>();
        }

        /// <summary>Stable id, e.g. <c>lift.detachable</c>; never changes between game versions.</summary>
        public string Id { get; }

        public string Name { get; }

        public FeatureGroup Group { get; }

        /// <summary>The build catalogue item ids this feature covers; empty for a feature no research locks (slopes).</summary>
        public IReadOnlyList<string> ItemPatterns { get; }

        /// <summary>Whether <paramref name="itemId"/> is one of this feature's build items.</summary>
        public bool Covers(string itemId)
        {
            if (itemId == null)
            {
                return false;
            }

            foreach (var pattern in ItemPatterns)
            {
                if (Matches(pattern, itemId))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>An exact id, or a pattern with one <c>*</c> standing for one or more characters.</summary>
        public static bool Matches(string pattern, string itemId)
        {
            var star = pattern.IndexOf('*');
            if (star < 0)
            {
                return pattern == itemId;
            }

            var prefix = pattern.Substring(0, star);
            var suffix = pattern.Substring(star + 1);
            return itemId.Length > prefix.Length + suffix.Length
                   && itemId.StartsWith(prefix, StringComparison.Ordinal)
                   && itemId.EndsWith(suffix, StringComparison.Ordinal);
        }

        public override string ToString() => Id;
    }

    /// <summary>The feature ids, so call sites never spell them by hand (design §1).</summary>
    public static class Features
    {
        public const string ButtonLift = "lift.button";
        public const string TBarLift = "lift.tbar";
        public const string FixedChairLift = "lift.fixed-chair";
        public const string DetachableChairLift = "lift.detachable";
        public const string Gondola = "lift.gondola";
        public const string CableCar = "lift.cable-car";

        public const string RegularApartment = "accommodation.apartment.regular";
        public const string LuxuriousApartment = "accommodation.apartment.luxurious";
        public const string RegularHotel = "accommodation.hotel.regular";
        public const string LuxuriousHotel = "accommodation.hotel.luxurious";
        public const string Chalet = "accommodation.chalet";
        public const string Guesthouse = "accommodation.guesthouse";
        public const string Hostel = "accommodation.hostel";

        public const string Restaurant = "food.restaurant";
        public const string Bar = "food.bar";
        public const string Dancing = "food.dancing";

        public const string SkiSchool = "service.ski-school";
        public const string SkiGarden = "service.ski-garden";
        public const string MaintenanceGarage = "service.maintenance-garage";
        public const string RescueStation = "service.rescue-station";
        public const string MedicalCentre = "service.medical-centre";
        public const string ParkingLot = "service.parking-lot";
        public const string Rental = "service.rental";
        public const string Shop = "service.shop";

        /// <summary>Guest amenities (game-play-guest-amenities): available from the start, no research.</summary>
        public const string PassOffice = "service.pass-office";
        public const string Lockers = "service.lockers";
        public const string Toilets = "service.toilets";

        public const string Slopes = "terrain.slopes";

        /// <summary>The drag lifts (comfort drag).</summary>
        public static readonly string[] DragLifts = { ButtonLift, TBarLift };

        /// <summary>Accommodation whose beds suit premium and luxury guests (luxurious variants and chalets).</summary>
        public static readonly string[] LuxuriousAccommodation = { LuxuriousApartment, LuxuriousHotel, Chalet };

        /// <summary>First aid: a rescue station or a medical centre.</summary>
        public static readonly string[] FirstAid = { RescueStation, MedicalCentre };

        /// <summary>The features behind the Services checklist items (ski school, first aid, parking, rental).</summary>
        public static readonly string[] ServiceChecklist = { SkiSchool, RescueStation, MedicalCentre, ParkingLot, Rental, Toilets, Lockers };
    }

    /// <summary>Every buildable feature (feature-availability "Feature catalogue").</summary>
    public static class FeatureCatalogue
    {
        private static readonly FeatureDefinition[] Definitions =
        {
            new FeatureDefinition(Features.ButtonLift, "Button lift", FeatureGroup.Lifts, "lift.tow.button"),
            new FeatureDefinition(Features.TBarLift, "T-bar lift", FeatureGroup.Lifts, "lift.tow.tbar"),
            new FeatureDefinition(Features.FixedChairLift, "Fixed-grip chairlift", FeatureGroup.Lifts, "lift.chair.*"),
            new FeatureDefinition(Features.DetachableChairLift, "Detachable chairlift", FeatureGroup.Lifts, "lift.detachable.*"),
            new FeatureDefinition(Features.Gondola, "Gondola", FeatureGroup.Lifts, "lift.gondola.*"),
            new FeatureDefinition(Features.CableCar, "Cable car", FeatureGroup.Lifts, "lift.cablecar.*"),
            new FeatureDefinition(Features.RegularApartment, "Regular apartment", FeatureGroup.Accommodation, "apartment.*.regular"),
            new FeatureDefinition(Features.LuxuriousApartment, "Luxurious apartment", FeatureGroup.Accommodation, "apartment.*.luxurious"),
            new FeatureDefinition(Features.RegularHotel, "Regular hotel", FeatureGroup.Accommodation, "hotel.*.regular"),
            new FeatureDefinition(Features.LuxuriousHotel, "Luxurious hotel", FeatureGroup.Accommodation, "hotel.*.luxurious"),
            new FeatureDefinition(Features.Chalet, "Chalet", FeatureGroup.Accommodation, "chalet.*"),
            new FeatureDefinition(Features.Guesthouse, "Guesthouse", FeatureGroup.Accommodation, "guesthouse.*"),
            new FeatureDefinition(Features.Hostel, "Hostel", FeatureGroup.Accommodation, "hostel.*"),
            new FeatureDefinition(Features.Restaurant, "Restaurant", FeatureGroup.FoodAndDrink, "venue.restaurant.*"),
            new FeatureDefinition(Features.Bar, "Bar", FeatureGroup.FoodAndDrink, "venue.bar.*"),
            new FeatureDefinition(Features.Dancing, "Dancing", FeatureGroup.FoodAndDrink, "venue.dancing.*"),
            new FeatureDefinition(Features.SkiSchool, "Ski school", FeatureGroup.Services, "service.ski-school"),
            new FeatureDefinition(Features.SkiGarden, "Ski garden", FeatureGroup.Services, "service.ski-garden"),
            new FeatureDefinition(Features.MaintenanceGarage, "Maintenance garage", FeatureGroup.Services, "service.maintenance-garage"),
            new FeatureDefinition(Features.RescueStation, "Rescue station", FeatureGroup.Services, "service.rescue-station"),
            new FeatureDefinition(Features.MedicalCentre, "Medical centre", FeatureGroup.Services, "service.medical-centre"),
            new FeatureDefinition(Features.ParkingLot, "Parking lot", FeatureGroup.Services, "parking-lot"),
            new FeatureDefinition(Features.Rental, "Ski rental", FeatureGroup.Services, "retail.ski-rental", "retail.slope-side-rental"),
            new FeatureDefinition(Features.Shop, "Sports shop", FeatureGroup.Services, "retail.sports-shop", "retail.slope-side-shop"),
            new FeatureDefinition(Features.PassOffice, "Lift pass office", FeatureGroup.Services, "amenity.pass-office"),
            new FeatureDefinition(Features.Lockers, "Locker room", FeatureGroup.Services, "amenity.lockers"),
            new FeatureDefinition(Features.Toilets, "Toilet block", FeatureGroup.Services, "amenity.toilets"),
            new FeatureDefinition(Features.Slopes, "Slopes", FeatureGroup.Terrain),
        };

        private static readonly Dictionary<string, FeatureDefinition> ById = Index();

        /// <summary>Every feature, in catalogue order.</summary>
        public static IReadOnlyList<FeatureDefinition> All => Definitions;

        /// <summary>The feature with <paramref name="id"/>; null when the catalogue has none.</summary>
        public static FeatureDefinition Find(string id) => id != null && ById.TryGetValue(id, out var d) ? d : null;

        public static bool Contains(string id) => Find(id) != null;

        /// <summary>The ids of every feature in <paramref name="group"/>, in catalogue order.</summary>
        public static string[] IdsIn(FeatureGroup group)
        {
            var ids = new List<string>();
            foreach (var d in Definitions)
            {
                if (d.Group == group)
                {
                    ids.Add(d.Id);
                }
            }

            return ids.ToArray();
        }

        private static Dictionary<string, FeatureDefinition> Index()
        {
            var map = new Dictionary<string, FeatureDefinition>();
            foreach (var d in Definitions)
            {
                map.Add(d.Id, d);
            }

            return map;
        }
    }
}
