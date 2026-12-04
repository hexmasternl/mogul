using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Terrain.Editing;
using Unity.Mathematics;

namespace Mogul.UI.Build.Terrain
{
    /// <summary>The terrain editor's texts (spec terrain-editor): size, flat height, earth moved and the reasons a flatten is refused.</summary>
    public static class TerrainEditText
    {
        private static readonly CultureInfo Figures = CultureInfo.GetCultureInfo("en-GB");

        public const string FlattenSurface = "Flatten surface";
        public const string FollowingTitle = "Tap the ground to place the square";
        public const string PinnedTitle = "Flatten this square?";
        public const string LiftInTheWay = "A lift is in the way.";
        public const string BuildingInTheWay = "A building is in the way.";
        public const string OutsideArea = "Outside the area you can build in.";
        public const string TooDeep = "Too steep to flatten this much. Try a smaller square.";
        public const string Ready = "Ready to flatten.";

        /// <summary>"16 × 16 m".</summary>
        public static string SizeText(float side)
        {
            var s = side.ToString("0.#", Figures);
            return $"{s} × {s} m";
        }

        /// <summary>"Flat at 1,342 m" (altitude, rounded to the metre).</summary>
        public static string FlatHeightText(float altitude) =>
            $"Flat at {math.round(altitude).ToString("#,0", Figures)} m";

        /// <summary>"Earth moved: 1,240 m³" (cut plus fill, rounded to the cubic metre).</summary>
        public static string EarthMovedText(float cubicMetres) =>
            $"Earth moved: {math.round(cubicMetres).ToString("#,0", Figures)} m³";

        /// <summary>The step bar's figures for a pinned plan: size, flat height and earth moved.</summary>
        public static string FiguresText(FlattenPlan plan) =>
            $"{SizeText(plan.Side)} · {FlatHeightText(plan.FlatHeight)} · {EarthMovedText(plan.Volume)}";

        public static string IssueText(FlattenIssue issue)
        {
            switch (issue)
            {
                case FlattenIssue.LiftInTheWay:
                    return LiftInTheWay;
                case FlattenIssue.BuildingInTheWay:
                    return BuildingInTheWay;
                case FlattenIssue.OutsideArea:
                    return OutsideArea;
                case FlattenIssue.TooDeep:
                    return TooDeep;
                default:
                    return issue.ToString();
            }
        }

        /// <summary>
        /// The reason to show for a set of issues: one line, the first by priority (outside the area, then a lift,
        /// then a building, then too deep), or <see cref="Ready"/> when there are none.
        /// </summary>
        public static string ReasonText(IReadOnlyCollection<FlattenIssue> issues)
        {
            if (issues == null || issues.Count == 0)
            {
                return Ready;
            }

            foreach (var issue in new[] { FlattenIssue.OutsideArea, FlattenIssue.LiftInTheWay, FlattenIssue.BuildingInTheWay, FlattenIssue.TooDeep })
            {
                foreach (var found in issues)
                {
                    if (found == issue)
                    {
                        return IssueText(issue);
                    }
                }
            }

            foreach (var found in issues)
            {
                return IssueText(found);
            }

            return Ready;
        }
    }
}
