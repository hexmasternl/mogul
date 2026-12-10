using System.Globalization;
using Mogul.Simulation.Lifts.Gondola;
using Unity.Mathematics;

namespace Mogul.UI.Build.Gondola
{
    /// <summary>
    /// The player-facing reason for a gondola line issue, in the wording of docs/lifts.md §4 and the gondola-build-tool
    /// spec. Kept in UI so the texts can be localised; the checker only gives kind, actual and limit.
    /// </summary>
    public static class GondolaLineIssueText
    {
        private static readonly CultureInfo Numbers = CultureInfo.GetCultureInfo("en-GB");

        public const string OutsideMap = "Outside the map.";
        public const string OutsidePlayArea = "This area is not unlocked yet.";
        public const string Building = "A building is in the way.";
        public const string Rocks = "Rocks are in the way.";
        public const string Road = "The road is in the way.";
        public const string OtherLift = "Another lift is in the way.";
        /// <summary>A station or tower breaks a built slope's middle-section clearance (game-play-piste-lift-connections).</summary>
        public const string OnSlope = "A slope is in the way.";
        public const string Clearance = "Cabins would touch the ground here. Add a tower or a taller one.";
        public const string NotAlongLine = "Place the tower further along the line.";
        public const string InStation = "Too close to a station for a tower.";

        public static readonly string[] StationNames = { "base station", "mid-station", "top station" };

        public static string Format(in GondolaLineIssue issue, in GondolaLiftType type)
        {
            switch (issue.Kind)
            {
                case GondolaIssueKind.OutsideMap: return OutsideMap;
                case GondolaIssueKind.OutsidePlayArea: return OutsidePlayArea;
                case GondolaIssueKind.StationGround:
                    return $"Ground too steep for the {StationName(issue.Station)}.";
                case GondolaIssueKind.StationTooSteepToLevel:
                    return LevellingIssueText.TooSteepToLevel(StationName(issue.Station));
                case GondolaIssueKind.Levelling:
                    return LevellingIssueText.Format(issue.Actual, StationName(issue.Station));
                case GondolaIssueKind.TooShort:
                    return $"Too short: {Number(issue.Actual)} m, min {Number(issue.Limit)} m for a {type.DisplayName}.";
                case GondolaIssueKind.TooLong:
                    return $"Too long: {Number(issue.Actual)} m, max {Number(issue.Limit)} m for a {type.DisplayName}.";
                case GondolaIssueKind.SectionTooShort:
                    return $"Too close to the {StationName(issue.Station)}: {Number(issue.Actual)} m, min {Number(issue.Limit)} m.";
                case GondolaIssueKind.SectionTooLong:
                    return $"Section too long: {Number(issue.Actual)} m, max {Number(issue.Limit)} m. Add a mid-station.";
                case GondolaIssueKind.NotAlongLine: return NotAlongLine;
                case GondolaIssueKind.InStation: return InStation;
                case GondolaIssueKind.SpanTooLong:
                    return $"Gap {Number(issue.Actual)} m, max {Number(issue.Limit)} m.";
                case GondolaIssueKind.TooSteep:
                    return $"Too steep: {Number(issue.Actual)}°, max {Number(issue.Limit)}° for a gondola.";
                case GondolaIssueKind.Clearance: return Clearance;
                case GondolaIssueKind.Building: return Building;
                case GondolaIssueKind.Rocks: return Rocks;
                case GondolaIssueKind.Road: return Road;
                case GondolaIssueKind.OtherLift: return OtherLift;
                case GondolaIssueKind.Slope: return OnSlope;
                default: return issue.Kind.ToString();
            }
        }

        private static string StationName(int station) => station >= 0 && station < StationNames.Length ? StationNames[station] : "station";

        /// <summary>Whole metres or degrees with thousands separators.</summary>
        public static string Number(float value) => math.round(value).ToString("N0", Numbers);
    }
}
