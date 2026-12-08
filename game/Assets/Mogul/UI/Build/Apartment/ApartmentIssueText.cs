using Mogul.Simulation.Accommodation.Apartments;

namespace Mogul.UI.Build.Apartment
{
    /// <summary>
    /// The player-facing texts of the apartment placement (spec apartment-build-tool, "Validity feedback"). Kept in
    /// UI so they can be localised later; the placement check only gives a <see cref="PlacementIssue"/>.
    /// </summary>
    public static class ApartmentIssueText
    {
        public const string Valid = "Good spot for the apartment.";
        public const string TooSteep = "Ground too steep here.";
        public const string TooUneven = "Ground too uneven here.";
        public const string OutsideMap = "Outside the map.";
        public const string SpaceTaken = "Space taken by another apartment.";
        public const string OnSlope = "This spot is on a slope.";

        /// <summary>Part of it is outside the revealed play area (game-play-area-unlocks).</summary>
        public const string OutsidePlayArea = "Outside your land.";

        public static string Format(PlacementIssue issue)
        {
            switch (issue)
            {
                case PlacementIssue.TooSteep: return TooSteep;
                case PlacementIssue.TooUneven: return TooUneven;
                case PlacementIssue.OutsideMap: return OutsideMap;
                case PlacementIssue.SpaceTaken: return SpaceTaken;
                case PlacementIssue.OnSlope: return OnSlope;
                case PlacementIssue.OutsidePlayArea: return OutsidePlayArea;
                default: return Valid;
            }
        }

        /// <summary>The step bar's figures line: the design's name, and how many trees placing removes.</summary>
        public static string Figures(in ApartmentDesign design, int treesRemoved) =>
            treesRemoved <= 0
                ? ApartmentDesignPicker.NameOf(design)
                : $"{ApartmentDesignPicker.NameOf(design)} · {treesRemoved} {(treesRemoved == 1 ? "tree" : "trees")} removed";
    }
}
