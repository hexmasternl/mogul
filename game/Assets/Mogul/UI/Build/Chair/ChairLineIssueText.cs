using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.UI.Build.Gondola;

namespace Mogul.UI.Build.Chair
{
    /// <summary>The reason texts of chairlift line problems (chair-lift-build-tool), for both chairlift families.</summary>
    public static class ChairLineIssueText
    {
        public const string Clearance = "Chairs would touch the ground here. Add a tower or a taller one.";
        public const string InStation = "Too close to a station for a tower.";

        public static readonly string[] StationNames = { "base station", "base station", "end station" };

        public static string Format(in GondolaLineIssue issue, IChairLineSpec spec)
        {
            switch (issue.Kind)
            {
                case GondolaIssueKind.StationGround:
                    return $"Ground too steep for the {StationName(issue.Station)}.";
                case GondolaIssueKind.StationTooSteepToLevel:
                    return LevellingIssueText.TooSteepToLevel(StationName(issue.Station));
                case GondolaIssueKind.Levelling:
                    return LevellingIssueText.Format(issue.Actual, StationName(issue.Station));
                case GondolaIssueKind.TooShort:
                    return $"Too short: {Number(issue.Actual)} m, min {Number(issue.Limit)} m.";
                case GondolaIssueKind.TooLong:
                    return $"Too long: {Number(issue.Actual)} m, max {Number(issue.Limit)} m.";
                case GondolaIssueKind.SpanTooLong:
                    return $"Gap {Number(issue.Actual)} m, max {Number(issue.Limit)} m.";
                case GondolaIssueKind.TooSteep:
                    return $"Too steep: {Number(issue.Actual)}°, max {Number(issue.Limit)}°.";
                case GondolaIssueKind.Clearance: return Clearance;
                case GondolaIssueKind.InStation: return InStation;
                default:
                    // Map, play area, tower placement and obstacle texts are shared with the gondola.
                    return GondolaLineIssueText.Format(issue, default);
            }
        }

        private static string StationName(int station) => station >= 0 && station < StationNames.Length ? StationNames[station] : "station";

        private static string Number(float value) => GondolaLineIssueText.Number(value);
    }
}
