using Mogul.Simulation.Services.FoodAndDrink;

namespace Mogul.UI.Build.FoodAndDrink
{
    /// <summary>
    /// The player-facing texts of the venue placement (game-play-food-drink-catalogue-expansion design §6, §8): each
    /// <see cref="VenuePlacementIssue"/> as a reason, and the valid text. Kept in UI so they can be localised later.
    /// </summary>
    public static class VenueIssueText
    {
        public const string Valid = "Good spot for the building.";
        public const string OutsideMap = Services.ServiceIssueText.OutsideMap;
        public const string OutsideValley = Services.ServiceIssueText.OutsideValley;
        public const string TooSteep = Services.ServiceIssueText.TooSteep;
        public const string TooUneven = Services.ServiceIssueText.TooUneven;
        public const string OnSlope = Services.ServiceIssueText.OnSlope;
        public const string NoValleySlopeNearby = "No slope to the valley nearby.";
        public const string SpaceTaken = Services.ServiceIssueText.SpaceTaken;
        public const string OutsidePlayArea = Services.ServiceIssueText.OutsidePlayArea;

        public const string StepTitle = "Place the building";

        public static string Format(VenuePlacementIssue issue)
        {
            switch (issue)
            {
                case VenuePlacementIssue.OutsideMap: return OutsideMap;
                case VenuePlacementIssue.OutsideValley: return OutsideValley;
                case VenuePlacementIssue.TooSteep: return TooSteep;
                case VenuePlacementIssue.TooUneven: return TooUneven;
                case VenuePlacementIssue.OnSlope: return OnSlope;
                case VenuePlacementIssue.NoValleySlopeNearby: return NoValleySlopeNearby;
                case VenuePlacementIssue.SpaceTaken: return SpaceTaken;
                case VenuePlacementIssue.OutsidePlayArea: return OutsidePlayArea;
                default: return Valid;
            }
        }

        /// <summary>The step bar's figures line: name, seats, and how many trees placing removes.</summary>
        public static string Figures(in VenueDesign design, int treesRemoved, int partySlopes = -1)
        {
            var text = $"{design.Name} · {design.Capacity} seats";
            if (partySlopes >= 0)
            {
                text += $" · {partySlopes} {(partySlopes == 1 ? "party slope" : "party slopes")}";
            }

            return treesRemoved <= 0 ? text : $"{text} · {treesRemoved} {(treesRemoved == 1 ? "tree" : "trees")} removed";
        }
    }
}
