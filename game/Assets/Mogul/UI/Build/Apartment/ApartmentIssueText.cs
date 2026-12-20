using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Accommodation.Apartments;

namespace Mogul.UI.Build.Apartment
{
    /// <summary>
    /// The player-facing texts of the accommodation placement (spec apartment-build-tool, "Validity feedback"). Kept in
    /// UI so they can be localised later; the placement check only gives a <see cref="PlacementIssue"/>.
    /// </summary>
    public static class ApartmentIssueText
    {
        public const string Valid = "Good spot for the apartment.";
        public const string TooSteep = "Ground too steep here.";
        public const string TooUneven = "Ground too uneven here.";
        public const string OutsideMap = "Outside the map.";
        public const string OutsideValley = "Outside the valley.";
        public const string SpaceTaken = "Space taken by another building.";
        public const string OnSlope = "This spot is on a slope.";

        /// <summary>Part of it is outside the revealed play area (game-play-area-unlocks).</summary>
        public const string OutsidePlayArea = "Outside your land.";

        /// <summary>"Good spot for the chalet." and so on, by type noun.</summary>
        public static string ValidFor(in AccommodationDesign design) => $"Good spot for the {design.TypeNoun}.";

        /// <summary>"Place the hostel." and so on: the step bar title for the chosen type.</summary>
        public static string StepTitleFor(in AccommodationDesign design) => $"Place the {design.TypeNoun}";

        /// <summary>The reason for an apartment (the valid text names the apartment).</summary>
        public static string Format(PlacementIssue issue) => issue == PlacementIssue.None ? Valid : Reason(issue);

        /// <summary>The reason for any accommodation design; the valid text names its type.</summary>
        public static string Format(PlacementIssue issue, in AccommodationDesign design) =>
            issue == PlacementIssue.None ? ValidFor(design) : Reason(issue);

        private static string Reason(PlacementIssue issue)
        {
            switch (issue)
            {
                case PlacementIssue.TooSteep: return TooSteep;
                case PlacementIssue.TooUneven: return TooUneven;
                case PlacementIssue.OutsideMap: return OutsideMap;
                case PlacementIssue.OutsideValley: return OutsideValley;
                case PlacementIssue.SpaceTaken: return SpaceTaken;
                case PlacementIssue.OnSlope: return OnSlope;
                case PlacementIssue.OutsidePlayArea: return OutsidePlayArea;
                default: return Valid;
            }
        }

        /// <summary>The reason for a hotel placement (hotel-build-tool "Hotel validity feedback").</summary>
        public static string Format(Mogul.Simulation.Accommodation.Hotels.HotelPlacementIssue issue)
        {
            switch (issue)
            {
                case Mogul.Simulation.Accommodation.Hotels.HotelPlacementIssue.None: return "Good spot for the hotel.";
                case Mogul.Simulation.Accommodation.Hotels.HotelPlacementIssue.TooSteep: return TooSteep;
                case Mogul.Simulation.Accommodation.Hotels.HotelPlacementIssue.TooUneven: return TooUneven;
                case Mogul.Simulation.Accommodation.Hotels.HotelPlacementIssue.OutsideMap: return OutsideMap;
                case Mogul.Simulation.Accommodation.Hotels.HotelPlacementIssue.OutsideValley: return OutsideValley;
                case Mogul.Simulation.Accommodation.Hotels.HotelPlacementIssue.SpaceTaken: return SpaceTaken;
                case Mogul.Simulation.Accommodation.Hotels.HotelPlacementIssue.OnSlope: return OnSlope;
                default: return OutsidePlayArea;
            }
        }

        /// <summary>The step bar's figures line: the design's name, and how many trees placing removes.</summary>
        public static string Figures(in AccommodationDesign design, int treesRemoved) =>
            treesRemoved <= 0
                ? ApartmentDesignPicker.NameOf(design)
                : $"{ApartmentDesignPicker.NameOf(design)} · {treesRemoved} {(treesRemoved == 1 ? "tree" : "trees")} removed";

        /// <summary>
        /// The step bar's figures line for a hotel being placed: its name, the layout's rooms and guests, and the trees
        /// placing removes (hotel-build-tool "Editing the layout during placement").
        /// </summary>
        public static string HotelFigures(in AccommodationDesign design, in Mogul.Simulation.Accommodation.Hotels.HotelLayout layout, int treesRemoved)
        {
            var rooms = Mogul.Simulation.Accommodation.Hotels.HotelCapacity.Rooms(layout);
            var guests = Mogul.Simulation.Accommodation.Hotels.HotelCapacity.Guests(layout);
            var text = $"{ApartmentDesignPicker.NameOf(design)} · {rooms} rooms · {guests} guests";
            return treesRemoved <= 0 ? text : $"{text} · {treesRemoved} {(treesRemoved == 1 ? "tree" : "trees")} removed";
        }
    }
}
