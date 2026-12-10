using System.Globalization;
using Mogul.Simulation.Lifts.Tow;
using Unity.Mathematics;

namespace Mogul.UI.Build.TowLift
{
    /// <summary>
    /// The player-facing reason for a tow line issue, with the exact texts from the tow-lift-line spec. Kept in UI
    /// (design §3) so the texts can be localised later; the solver only gives kind, actual and limit.
    /// </summary>
    public static class TowLineIssueText
    {
        public const string OutsideMap = "Outside the map.";
        public const string NotUphill = "The top station must be higher than the base station.";
        public const string Downhill = "The track goes downhill here.";
        public const string BaseGround = "Ground too steep for the base station.";
        public const string TopGround = "Ground too steep for the top station.";
        public const string CableClearance = "The ground is too uneven for the cable.";
        public const string Shack = "A shack is in the way.";
        public const string Rocks = "Rocks are in the way.";
        public const string Road = "The road is in the way.";
        public const string OtherLift = "Another lift is in the way.";
        /// <summary>The line breaks a built slope's middle-section clearance (game-play-piste-lift-connections).</summary>
        public const string OnSlope = "A slope is in the way.";

        /// <summary>Part of it is outside the revealed play area (game-play-area-unlocks).</summary>
        public const string OutsidePlayArea = "Outside your land.";

        /// <summary>A station would stand on a building (a replacement's larger station; lift-replacement spec).</summary>
        public const string Building = "A building is in the way.";

        /// <summary>The reason for <paramref name="issue"/> on a line of <paramref name="type"/>.</summary>
        public static string Format(in TowLineIssue issue, in TowLiftType type)
        {
            switch (issue.Kind)
            {
                case TowLineIssueKind.OutsideMap: return OutsideMap;
                case TowLineIssueKind.NotUphill: return NotUphill;
                case TowLineIssueKind.TooShort:
                    return $"Too short: {Number(issue.Actual, issue.Limit)} m, min {Number(issue.Limit)} m for a {type.DisplayName}.";
                case TowLineIssueKind.TooLong:
                    return $"Too long: {Number(issue.Actual, issue.Limit)} m, max {Number(issue.Limit)} m for a {type.DisplayName}.";
                case TowLineIssueKind.TooSteep:
                    return $"Too steep: {Number(issue.Actual, issue.Limit)}°, max {Number(issue.Limit)}° for a tow lift.";
                case TowLineIssueKind.Downhill: return Downhill;
                case TowLineIssueKind.BaseGround: return BaseGround;
                case TowLineIssueKind.TopGround: return TopGround;
                case TowLineIssueKind.BaseTooSteepToLevel: return LevellingIssueText.TooSteepToLevel("base station");
                case TowLineIssueKind.TopTooSteepToLevel: return LevellingIssueText.TooSteepToLevel("top station");
                case TowLineIssueKind.Levelling: return LevellingIssueText.Format(issue.Actual, issue.Limit >= 1f ? "top station" : "base station");
                case TowLineIssueKind.CableClearance: return CableClearance;
                case TowLineIssueKind.Shack: return Shack;
                case TowLineIssueKind.Rocks: return Rocks;
                case TowLineIssueKind.Road: return Road;
                case TowLineIssueKind.OtherLift: return OtherLift;
                case TowLineIssueKind.Slope: return OnSlope;
                case TowLineIssueKind.OutsidePlayArea: return OutsidePlayArea;
                case TowLineIssueKind.Building: return Building;
                default: return issue.Kind.ToString();
            }
        }

        /// <summary>Whole numbers; one decimal when rounding would show the actual value equal to the limit.</summary>
        private static string Number(float value, float limit = float.NaN)
        {
            var rounded = math.round(value);
            if (!float.IsNaN(limit) && rounded == math.round(limit) && math.abs(value - limit) > 1e-3f)
            {
                return value.ToString("0.0", CultureInfo.InvariantCulture);
            }

            return rounded.ToString("0", CultureInfo.InvariantCulture);
        }
    }
}
