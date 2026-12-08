using Mogul.Simulation.Services;

namespace Mogul.UI.Build.Services
{
    /// <summary>
    /// The player-facing texts of the service building placement (spec service-build-tool, "Validity feedback"):
    /// the five reasons and the valid text. Kept in UI so they can be localised later; the placement check only
    /// gives a <see cref="ServicePlacementIssue"/>.
    /// </summary>
    public static class ServiceIssueText
    {
        public const string Valid = "Good spot for the building.";
        public const string OutsideMap = "Outside the map.";
        public const string OutsideValley = "Outside the valley.";
        public const string TooSteep = "Ground too steep here.";
        public const string TooUneven = "Ground too uneven here.";
        public const string SpaceTaken = "Space taken by another building.";
        public const string OnSlope = "This spot is on a slope.";

        /// <summary>Part of it is outside the revealed play area (game-play-area-unlocks).</summary>
        public const string OutsidePlayArea = "Outside your land.";

        public static string Format(ServicePlacementIssue issue)
        {
            switch (issue)
            {
                case ServicePlacementIssue.OutsideMap: return OutsideMap;
                case ServicePlacementIssue.OutsideValley: return OutsideValley;
                case ServicePlacementIssue.TooSteep: return TooSteep;
                case ServicePlacementIssue.TooUneven: return TooUneven;
                case ServicePlacementIssue.SpaceTaken: return SpaceTaken;
                case ServicePlacementIssue.OnSlope: return OnSlope;
                case ServicePlacementIssue.OutsidePlayArea: return OutsidePlayArea;
                default: return Valid;
            }
        }

        /// <summary>The step bar's figures line: the building's name, and how many trees placing removes.</summary>
        public static string Figures(in ServiceBuildingDesign design, int treesRemoved) =>
            treesRemoved <= 0
                ? design.Name
                : $"{design.Name} · {treesRemoved} {(treesRemoved == 1 ? "tree" : "trees")} removed";
    }
}
