using Mogul.Simulation.Services.SkiSchool;

namespace Mogul.UI.Build.Services
{
    /// <summary>
    /// The player-facing texts of the ski garden and ski school placement (assets-ski-school spec ski-school-build-tool,
    /// "Validity feedback"), the card texts and the step titles. Kept in UI so they can be localised later.
    /// </summary>
    public static class SkiSchoolIssueText
    {
        public const string GardenKey = "ski-garden";
        public const string SchoolKey = "ski-school";

        public const string GardenStep = "Place the ski garden";
        public const string SchoolStep = "Place the ski school";

        public const string GardenFootprint = "40 × 20 m";
        public const string GardenConveyor = "30 m conveyor";
        public const string SchoolInstructors = "3–10 instructors";
        public const string NeedsGarden = "Place a ski garden first";

        public const string ValidGarden = "Good spot for the ski garden.";
        public const string ValidSchool = "Good spot for the ski school.";
        public const string OutsideMap = "Outside the map.";
        public const string TooSteep = "Ground too steep here.";
        public const string TooUneven = "Ground too uneven here.";
        public const string SpaceTaken = "Space taken by another building.";
        public const string OnSlope = "This spot is on a slope.";

        /// <summary>Part of it is outside the revealed play area (game-play-area-unlocks).</summary>
        public const string OutsidePlayArea = "Outside your land.";
        public const string NoSkiGarden = NeedsGarden + ".";

        public static string Format(SkiPlacementIssue issue, SkiSchoolItemKind kind)
        {
            switch (issue)
            {
                case SkiPlacementIssue.OutsideMap: return OutsideMap;
                case SkiPlacementIssue.TooSteep: return TooSteep;
                case SkiPlacementIssue.TooUneven: return TooUneven;
                case SkiPlacementIssue.SpaceTaken: return SpaceTaken;
                case SkiPlacementIssue.OnSlope: return OnSlope;
                case SkiPlacementIssue.OutsidePlayArea: return OutsidePlayArea;
                case SkiPlacementIssue.NoSkiGarden: return NoSkiGarden;
                default: return kind == SkiSchoolItemKind.SkiGarden ? ValidGarden : ValidSchool;
            }
        }

        /// <summary>The step bar's figures line: the item's name, and how many trees placing removes.</summary>
        public static string Figures(in SkiSchoolItem item, int treesRemoved) =>
            treesRemoved <= 0
                ? item.Name
                : $"{item.Name} · {treesRemoved} {(treesRemoved == 1 ? "tree" : "trees")} removed";

        /// <summary>The Ski garden card: name, footprint and conveyor.</summary>
        public static ServiceCard GardenCard() =>
            new ServiceCard(GardenKey, SkiSchoolCatalogue.GardenItem.Name,
                    new ServiceCardLine("footprint", GardenFootprint),
                    new ServiceCardLine("conveyor", GardenConveyor))
                .WithPicture(SkiSchoolCatalogue.SkiGardenId)
                .WithPrice(ServicePicker.DefaultCardPrices.TryBuilding(SkiSchoolCatalogue.SkiGardenId));

        /// <summary>The Ski school card: name and instructors, locked while the resort has no ski garden.</summary>
        public static ServiceCard SchoolCard(bool hasGarden) =>
            new ServiceCard(SchoolKey, SkiSchoolCatalogue.SchoolItem.Name,
                    new ServiceCardLine("instructors", SchoolInstructors))
                .WithPicture(SkiSchoolCatalogue.SkiSchoolId)
                .WithPrice(ServicePicker.DefaultCardPrices.TryBuilding(SkiSchoolCatalogue.SkiSchoolId))
                .WithLock(hasGarden ? null : NeedsGarden);
    }
}
