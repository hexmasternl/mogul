using System.Globalization;
using Mogul.Simulation.Lifts.CableCar;
using Unity.Mathematics;

namespace Mogul.UI.Build.CableCar
{
    /// <summary>
    /// The player-facing reason for a cable car line issue, in the wording of the cable-car-line spec. Kept in UI so the
    /// texts can be localised; the solver only gives kind, actual and limit.
    /// </summary>
    public static class CableCarLineIssueText
    {
        private static readonly CultureInfo Numbers = CultureInfo.GetCultureInfo("en-GB");

        public const string OutsideMap = "Outside the map.";
        public const string OutsidePlayArea = "This area is not unlocked yet.";
        public const string NotUphill = "The top station must be higher than the base station.";
        public const string BaseGround = "Ground too steep for the base station.";
        public const string TopGround = "Ground too steep for the top station.";
        public const string BaseTooSteepToLevel = "Ground too steep to level for the base station.";
        public const string Clearance = "The cabin passes too close to the ground here. Add a tower or move one.";
        public const string Shack = "A shack is in the way.";
        public const string Building = "A building is in the way.";
        public const string Road = "The road is in the way.";
        /// <summary>A station or tower breaks a built slope's middle-section clearance (game-play-piste-lift-connections).</summary>
        public const string OnSlope = "A slope is in the way.";
        public const string OtherLift = "Another lift is in the way.";

        public static string Format(in CableCarLineIssue issue)
        {
            switch (issue.Kind)
            {
                case CableCarIssueKind.OutsideMap: return OutsideMap;
                case CableCarIssueKind.OutsidePlayArea: return OutsidePlayArea;
                case CableCarIssueKind.NotUphill: return NotUphill;
                case CableCarIssueKind.TooShort:
                    return $"Too short: {Number(issue.Actual)} m, min {Number(issue.Limit)} m for a cable car.";
                case CableCarIssueKind.TooLong:
                    return $"Too long: {Number(issue.Actual)} m, max {Number(issue.Limit)} m for a cable car.";
                case CableCarIssueKind.BaseGround: return BaseGround;
                case CableCarIssueKind.BaseTooSteepToLevel: return BaseTooSteepToLevel;
                case CableCarIssueKind.Levelling: return LevellingIssueText.Format(issue.Actual, "base station");
                case CableCarIssueKind.TopGround: return TopGround;
                case CableCarIssueKind.TowerGround: return $"Ground too steep for tower {issue.Tower}.";
                case CableCarIssueKind.SpanTooLong:
                    return $"Span {Number(issue.Actual)} m, max {Number(issue.Limit)} m. Add a tower.";
                case CableCarIssueKind.TooSteep:
                    return $"Too steep: {Number(issue.Actual)}°, max {Number(issue.Limit)}° for a cable car.";
                case CableCarIssueKind.Bend:
                    return $"The track rope bends too much at tower {issue.Tower}. Move it or add a tower.";
                case CableCarIssueKind.Clearance: return Clearance;
                case CableCarIssueKind.Shack: return Shack;
                case CableCarIssueKind.Building: return Building;
                case CableCarIssueKind.Road: return Road;
                case CableCarIssueKind.Slope: return OnSlope;
                case CableCarIssueKind.OtherLift: return OtherLift;
                default: return issue.Kind.ToString();
            }
        }

        /// <summary>Whole metres or degrees with thousands separators.</summary>
        public static string Number(float value) => math.round(value).ToString("N0", Numbers);
    }
}
