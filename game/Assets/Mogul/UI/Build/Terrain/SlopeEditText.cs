using System.Globalization;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Slopes;
using Unity.Mathematics;

namespace Mogul.UI.Build.Terrain
{
    /// <summary>
    /// The Draw slope texts (spec slope-creator): step names, zone size, width, difficulty with its shape and name,
    /// the steepest stretch, connections, warnings and the cost parts. Difficulty is never shown by colour alone:
    /// every colour has a shape and a name.
    /// </summary>
    public static class SlopeEditText
    {
        private static readonly CultureInfo Figures = CultureInfo.GetCultureInfo("en-GB");

        public const string DrawSlope = "Draw slope";
        public const string StartZoneTitle = "1. Start zone";
        public const string EndZoneTitle = "2. End zone";
        public const string ShapeTitle = "3. Shape";
        public const string PlaceStart = "Tap the ground to place the start zone.";
        public const string PlaceEnd = "Tap the ground to place the end zone.";
        public const string Ready = "Ready to build.";
        public const string Smaller = "Smaller";
        public const string Larger = "Larger";
        public const string Narrower = "Narrower";
        public const string Wider = "Wider";
        public const string Undo = "Undo";
        public const string RemovePoint = "Remove point";
        public const string JoinedZone = "Joins the existing zone";
        public const string SharedZone = "Shared zone: it cannot be moved or resized";
        public const string LiftCrossingAllowed = "Lift crossing allowed";
        public const string KeepClearOfLifts = "Keep clear of lifts";

        /// <summary>The step-3 legend of the sections: the striped end sections and the plain middle section.</summary>
        public static string SectionLegend => "▨ " + LiftCrossingAllowed + " · ■ " + KeepClearOfLifts;

        /// <summary>The title of a step (1 start zone, 2 end zone, 3 shape).</summary>
        public static string StepTitle(int step) => step switch
        {
            1 => StartZoneTitle,
            2 => EndZoneTitle,
            _ => ShapeTitle,
        };

        /// <summary>"Zone 60 m".</summary>
        public static string ZoneText(float diameter) => $"Zone {diameter.ToString("0", Figures)} m";

        /// <summary>"Width 30 m".</summary>
        public static string WidthText(float width) => $"Width {width.ToString("0", Figures)} m";

        /// <summary>"Length 600 m".</summary>
        public static string LengthText(float metres) => $"Length {math.round(metres).ToString("#,0", Figures)} m";

        /// <summary>"Connected to T-bar 1".</summary>
        public static string ConnectedText(string liftName) => "Connected to " + liftName;

        /// <summary>The colour's name: "Green", "Blue", "Red", "Black".</summary>
        public static string ColourName(PisteColour colour) => colour switch
        {
            PisteColour.Green => "Green",
            PisteColour.Blue => "Blue",
            PisteColour.Red => "Red",
            _ => "Black",
        };

        /// <summary>The colour's shape (the piste-sign shapes): ● green, ■ blue, ◆ red, ◆◆ black.</summary>
        public static string ColourShape(PisteColour colour) => colour switch
        {
            PisteColour.Green => "●",
            PisteColour.Blue => "■",
            PisteColour.Red => "◆",
            _ => "◆◆",
        };

        /// <summary>"■ Blue": shape and name, never the colour alone.</summary>
        public static string DifficultyText(PisteColour colour) => ColourShape(colour) + " " + ColourName(colour);

        /// <summary>"Steepest: 22° at 420 m: red".</summary>
        public static string SteepestText(SlopeSegment steepest) =>
            $"Steepest: {math.round(steepest.SteepnessDegrees).ToString("0", Figures)}° at {math.round(steepest.Middle).ToString("#,0", Figures)} m: "
            + ColourName(steepest.Colour).ToLowerInvariant();

        /// <summary>"120 trees, 3 rocks" (only the kinds there are), or "No trees or rocks".</summary>
        public static string ClearingText(int trees, int rocks)
        {
            if (trees == 0 && rocks == 0)
            {
                return "No trees or rocks";
            }

            var t = trees > 0 ? trees.ToString("#,0", Figures) + (trees == 1 ? " tree" : " trees") : null;
            var r = rocks > 0 ? rocks.ToString("#,0", Figures) + (rocks == 1 ? " rock" : " rocks") : null;
            return t != null && r != null ? t + ", " + r : t ?? r;
        }

        /// <summary>"2,000 m² smoothed", or "No smoothing" when the ground stays as it is.</summary>
        public static string SmoothedText(float squareMetres) =>
            squareMetres <= 0f ? "No smoothing" : $"{math.ceil(squareMetres).ToString("#,0", Figures)} m² smoothed";

        /// <summary>The step-3 figures: difficulty, steepest stretch, length, width, clearing and smoothing.</summary>
        public static string ShapeFigures(SlopeEstimate estimate) => ShapeFigures(estimate, estimate.Plan.Profile.Colour, 0);

        /// <summary>
        /// The step-3 figures of a slope that may join another (game-play-slope-merging): "Joins Slope 3" first, then the
        /// difficulty in <paramref name="colour"/> (raised: "◆ Red (joins Slope 3)") and the slope's own steepest stretch.
        /// </summary>
        public static string ShapeFigures(SlopeEstimate estimate, PisteColour colour, int joinsSlopeId)
        {
            var profile = estimate.Plan.Profile;
            var difficulty = joinsSlopeId > 0 && colour > profile.Colour ? RaisedDifficultyText(colour, joinsSlopeId) : DifficultyText(colour);
            var head = joinsSlopeId > 0 ? JoinsSlope(joinsSlopeId) + " · " : string.Empty;
            return head + $"{difficulty} · {SteepestText(profile.Steepest)} · {LengthText(profile.Length)} · {WidthText(estimate.Plan.Width)} · "
                   + $"{ClearingText(estimate.Trees.Length, estimate.Rocks.Length)} · {SmoothedText(estimate.Smoothing.ReshapedArea)}";
        }

        public const string MergeConfirm = "Merge";
        public const string MergeCancel = "Cancel";

        /// <summary>The step-bar button: "Merge into Slope 3".</summary>
        public static string MergeInto(int slopeId) => $"Merge into Slope {slopeId}";

        /// <summary>"Joins Slope 3".</summary>
        public static string JoinsSlope(int slopeId) => $"Joins Slope {slopeId}";

        /// <summary>A raised colour: "Red (joins Slope 3)".</summary>
        public static string RaisedColourText(PisteColour colour, int slopeId) => $"{ColourName(colour)} (joins Slope {slopeId})";

        /// <summary>A raised colour with its shape: "◆ Red (joins Slope 3)".</summary>
        public static string RaisedDifficultyText(PisteColour colour, int slopeId) => ColourShape(colour) + " " + RaisedColourText(colour, slopeId);

        /// <summary>
        /// The confirmation before a merge raises the colour (slope-creator "Confirm a raised colour"): "This slope will
        /// become red, because the slope it joins is red below the junction."
        /// </summary>
        public static string MergeQuestion(PisteColour colour)
        {
            var name = ColourName(colour).ToLowerInvariant();
            return $"This slope will become {name}, because the slope it joins is {name} below the junction.";
        }

        /// <summary>The state line of step 3: the first issue, else the warnings, else ready.</summary>
        public static string ShapeReason(SlopePlan plan)
        {
            if (plan.Issues.Count > 0)
            {
                return plan.Issues[0].Text;
            }

            if (plan.Warnings.Count > 0)
            {
                var text = SlopeTexts.Warning(plan.Warnings[0]);
                for (var i = 1; i < plan.Warnings.Count; i++)
                {
                    text += " · " + SlopeTexts.Warning(plan.Warnings[i]);
                }

                return text;
            }

            return Ready;
        }
    }
}
