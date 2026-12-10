using Mogul.Simulation.Terrain.Editing;

namespace Mogul.UI.Build
{
    /// <summary>
    /// The player-facing reasons a lift station's levelling is refused (lift-station-levelling "Ground too steep to
    /// level", "What a levelling may not touch"), shared by the tow lift, cable car, gondola and chairlift texts.
    /// </summary>
    public static class LevellingIssueText
    {
        public const string LiftInTheWay = "A lift is in the way.";
        public const string BuildingInTheWay = "A building is in the way.";
        public const string RoadInTheWay = "The road is in the way.";
        public const string SlopeInTheWay = "A slope is in the way.";
        public const string OutsideArea = "Outside the area you can build in.";

        /// <summary>"Ground too steep to level for the base station." for <paramref name="stationName"/> "base station".</summary>
        public static string TooSteepToLevel(string stationName) => $"Ground too steep to level for the {stationName}.";

        /// <summary>The reason for a refused levelling of the <paramref name="stationName"/>.</summary>
        public static string Format(LevellingIssue issue, string stationName)
        {
            switch (issue)
            {
                case LevellingIssue.TooSteepToLevel: return TooSteepToLevel(stationName);
                case LevellingIssue.OutsideArea: return OutsideArea;
                case LevellingIssue.LiftInTheWay: return LiftInTheWay;
                case LevellingIssue.BuildingInTheWay: return BuildingInTheWay;
                case LevellingIssue.RoadInTheWay: return RoadInTheWay;
                case LevellingIssue.SlopeInTheWay: return SlopeInTheWay;
                default: return issue.ToString();
            }
        }

        /// <summary>The reason stored in a line issue's actual value.</summary>
        public static string Format(float issue, string stationName) => Format((LevellingIssue)(int)issue, stationName);
    }
}
