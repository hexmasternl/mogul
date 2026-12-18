using System;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Time;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// A built slope's details (slope-details "Slope details panel"): colour and current colour, mogul level and days
    /// ungroomed, snow level, build date and age, last groomed date, last night's grooming result and the Grooming switch,
    /// all read live.
    /// </summary>
    public sealed class SlopeDetailsContent : IDetailsContent
    {
        public const string SwitchOnClass = "slope-details__switch--on";
        public const string Unknown = "Unknown";
        public const string Never = "Never";

        private readonly Func<GameSession> _session;

        /// <summary>The Demolish and Move buttons and the demolition confirmation (game-play-demolish-move-structures 7.2, 7.3).</summary>
        public StructureActionsBlock Actions { get; }

        public SlopeDetailsContent(Func<GameSession> session, int slopeId)
        {
            _session = session;
            SlopeId = slopeId;
            Root = new VisualElement { name = "slope-details" };
            Actions = new StructureActionsBlock(Root, session, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Slope, slopeId), false);
            var colourRow = new VisualElement { pickingMode = PickingMode.Ignore };
            colourRow.AddToClassList(DetailsRows.RowClass);
            ColourIcon = new Label { name = "slope-colour-icon", pickingMode = PickingMode.Ignore };
            ColourIcon.AddToClassList("body");
            ColourIcon.AddToClassList("details-panel__icon");
            ColourLabel = new Label { name = "slope-colour", pickingMode = PickingMode.Ignore };
            ColourLabel.AddToClassList("body");
            ColourLabel.AddToClassList("details-panel__value");
            colourRow.style.justifyContent = Justify.FlexStart;
            colourRow.Add(ColourIcon);
            colourRow.Add(ColourLabel);
            Root.Add(colourRow);
            JunctionRow = new VisualElement { pickingMode = PickingMode.Ignore };
            JunctionRow.AddToClassList(DetailsRows.RowClass);
            JunctionRow.style.justifyContent = Justify.FlexStart;
            JunctionLabel = new Label { name = "slope-junction", pickingMode = PickingMode.Ignore };
            JunctionLabel.AddToClassList("body");
            JunctionRow.Add(JunctionLabel);
            Root.Add(JunctionRow);
            MogulLabel = DetailsRows.Row(Root, "Surface", "slope-moguls");
            DaysLabel = DetailsRows.Row(Root, "Days ungroomed", "slope-days-ungroomed");
            SnowLabel = DetailsRows.Row(Root, "Snow level", "slope-snow");
            BuiltLabel = DetailsRows.Row(Root, "Built", "slope-built");
            AgeLabel = DetailsRows.Row(Root, "Age", "slope-age");
            LastGroomedLabel = DetailsRows.Row(Root, "Last groomed", "slope-last-groomed");
            NightResultRow = new VisualElement { pickingMode = PickingMode.Ignore };
            NightResultRow.AddToClassList(DetailsRows.RowClass);
            NightResultLabel = new Label { name = "slope-night-result", pickingMode = PickingMode.Ignore };
            NightResultLabel.AddToClassList("body");
            NightResultRow.Add(NightResultLabel);
            Root.Add(NightResultRow);
            GroomingSwitch = DetailsRows.WideButton(Root, "Grooming on", "slope-grooming-switch", ToggleGrooming);
        }

        public int SlopeId { get; }

        public VisualElement Root { get; }

        public Label ColourIcon { get; }

        /// <summary>"Blue" or "Blue, currently skis as red".</summary>
        public Label ColourLabel { get; }

        /// <summary>The row with what the slope joins or is joined by (game-play-slope-merging); hidden when neither.</summary>
        public VisualElement JunctionRow { get; }

        /// <summary>"Joins Slope 3", "Joined by Slope 5, Slope 6", or both on two lines.</summary>
        public Label JunctionLabel { get; }

        /// <summary>Whether the junction row is shown.</summary>
        public bool JunctionShown => JunctionRow.style.display != DisplayStyle.None;

        public Label MogulLabel { get; }

        public Label DaysLabel { get; }

        public Label SnowLabel { get; }

        public Label BuiltLabel { get; }

        public Label AgeLabel { get; }

        public Label LastGroomedLabel { get; }

        /// <summary>The row with last night's grooming result; hidden when the slope has none.</summary>
        public VisualElement NightResultRow { get; }

        /// <summary>"Last night: Groomed", "Last night: Skipped – …" or "Tonight: Planned".</summary>
        public Label NightResultLabel { get; }

        /// <summary>Whether the night result row is shown.</summary>
        public bool NightResultShown => NightResultRow.style.display != DisplayStyle.None;

        /// <summary>The Grooming switch: reads "Grooming on" or "Grooming off" and carries <see cref="SwitchOnClass"/> when on.</summary>
        public Button GroomingSwitch { get; }

        public string Title => "Slope " + SlopeId;

        public bool IsValid => Slope != null;

        private Slope Slope => _session()?.SlopeNetwork.FindSlope(SlopeId);

        public void Refresh()
        {
            var session = _session();
            var slope = Slope;
            var g = session?.Grooming.Of(SlopeId);
            if (slope == null || g == null)
            {
                return;
            }

            var level = session.Grooming.MogulLevel(SlopeId);
            var network = session.SlopeNetwork;
            var joins = network.WayOnAfter(slope, out var host, out _) ? host.Id : 0;
            ColourLabel.text = ColourText(slope.Colour, level, joins, slope.SteepnessColour);
            var junction = JunctionText(joins, network.SlopesMergedInto(SlopeId).ConvertAll(s => s.Id));
            JunctionLabel.text = junction ?? string.Empty;
            JunctionRow.style.display = junction == null ? DisplayStyle.None : DisplayStyle.Flex;
            ColourIcon.text = IconOf(slope.Colour);
            ColourIcon.style.color = ColourOf(slope.Colour);
            MogulLabel.text = GroomingRules.MogulLevelName(level);
            DaysLabel.text = Days(session.Grooming.DaysUngroomed(SlopeId));
            SnowLabel.text = Mogul.Simulation.Snow.SnowDepthAtHeight.WholeCm(Mogul.UI.Game.SnowDepthLabels.SnowBaseOf(session, slope)) + " cm";
            var today = GameCalendar.DayIndexAt(session.Calendar.GameSeconds);
            BuiltLabel.text = g.BuiltOnDay.HasValue ? DateText(g.BuiltOnDay.Value) : Unknown;
            AgeLabel.text = g.BuiltOnDay.HasValue ? Days((int)Math.Max(0, today - g.BuiltOnDay.Value)) : Unknown;
            LastGroomedLabel.text = g.EverGroomed ? DateText(g.LastGroomedDay) : Never;
            var run = session.Grooming.CurrentRun;
            var planned = run != null && run.Grooms(SlopeId) && run.GroomEndOf(SlopeId) > session.Calendar.GameSeconds;
            var night = NightResultText(g.LastNightResult, planned);
            NightResultLabel.text = night ?? string.Empty;
            NightResultRow.style.display = night == null ? DisplayStyle.None : DisplayStyle.Flex;
            GroomingSwitch.text = g.GroomingOn ? "Grooming on" : "Grooming off";
            GroomingSwitch.EnableInClassList(SwitchOnClass, g.GroomingOn);
        }

        /// <summary>"Blue" while smooth, "Blue, currently skis as red" with moguls, "Black, currently skis as black (moguls)".</summary>
        public static string ColourText(PisteColour colour, int mogulLevel) =>
            mogulLevel <= 0
                ? GroomingRules.ColourName(colour)
                : GroomingRules.ColourName(colour) + ", currently skis as " + GroomingRules.CurrentColourName(colour, mogulLevel).ToLowerInvariant();

        /// <summary>
        /// The colour of a slope that may be merged (slope-details "Merged slope"): raised by the slope it joins, "Red (joins
        /// Slope 3; blue on its own)", with ", currently skis as …" after it when it has moguls; otherwise as
        /// <see cref="ColourText(PisteColour, int)"/>.
        /// </summary>
        public static string ColourText(PisteColour colour, int mogulLevel, int joinsSlopeId, PisteColour steepness)
        {
            if (joinsSlopeId <= 0 || colour <= steepness)
            {
                return ColourText(colour, mogulLevel);
            }

            var text = $"{GroomingRules.ColourName(colour)} (joins Slope {joinsSlopeId}; {GroomingRules.ColourName(steepness).ToLowerInvariant()} on its own)";
            return mogulLevel <= 0 ? text : text + ", currently skis as " + GroomingRules.CurrentColourName(colour, mogulLevel).ToLowerInvariant();
        }

        /// <summary>"Joins Slope 3" and/or "Joined by Slope 5, Slope 6" (one per line); null when the slope neither joins nor is joined.</summary>
        public static string JunctionText(int joinsSlopeId, System.Collections.Generic.IReadOnlyList<int> joinedBy)
        {
            var joins = joinsSlopeId > 0 ? "Joins Slope " + joinsSlopeId : null;
            string by = null;
            if (joinedBy != null && joinedBy.Count > 0)
            {
                by = "Joined by ";
                for (var i = 0; i < joinedBy.Count; i++)
                {
                    by += (i > 0 ? ", " : string.Empty) + "Slope " + joinedBy[i];
                }
            }

            return joins != null && by != null ? joins + "\n" + by : joins ?? by;
        }

        /// <summary>
        /// The night result line (slope-details "Slope details panel"): "Tonight: Planned" while tonight's run has the
        /// slope planned and not yet finished, else "Last night: …"; null (no line) when there is no result.
        /// </summary>
        public static string NightResultText(GroomingNightResult result, bool plannedTonight)
        {
            if (plannedTonight)
            {
                return "Tonight: Planned";
            }

            return result switch
            {
                GroomingNightResult.Groomed => "Last night: Groomed",
                GroomingNightResult.GroomingOff => "Last night: Not groomed – grooming off",
                GroomingNightResult.NoGarage => "Last night: Skipped – no maintenance garage",
                GroomingNightResult.NeedsWinch => "Last night: Skipped – needs a winch groomer",
                GroomingNightResult.NoDriver => "Last night: Skipped – no mechanic to drive",
                GroomingNightResult.NoTimeLeft => "Last night: Skipped – no groomer had time left",
                _ => null,
            };
        }

        /// <summary>"1 day" or "6 days".</summary>
        public static string Days(int days) => days == 1 ? "1 day" : days + " days";

        /// <summary>"1 December 2026" for a day index.</summary>
        public static string DateText(long day) =>
            StructureFactsBlock.BuildDateText(day * GameCalendar.SecondsPerDay + 12 * 3600L);

        /// <summary>The piste sign shape of a colour: green circle, blue and red square, black diamond.</summary>
        public static string IconOf(PisteColour colour) => colour switch
        {
            PisteColour.Green => "●",
            PisteColour.Black => "◆",
            _ => "■",
        };

        private static Color ColourOf(PisteColour colour) => colour switch
        {
            PisteColour.Green => new Color(0.18f, 0.62f, 0.27f),
            PisteColour.Blue => new Color(0.16f, 0.4f, 0.85f),
            PisteColour.Red => new Color(0.85f, 0.16f, 0.16f),
            _ => new Color(0.1f, 0.1f, 0.1f),
        };

        /// <summary>What a tap or click on the Grooming switch does: switches the slope's grooming at once (also while paused).</summary>
        public void ToggleGrooming()
        {
            var session = _session();
            var g = session?.Grooming.Of(SlopeId);
            if (g != null)
            {
                session.SetSlopeGrooming(SlopeId, !g.GroomingOn);
                Refresh();
            }
        }
    }
}
