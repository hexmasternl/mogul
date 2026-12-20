using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Unity.Mathematics;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// The Last grooming run section of a maintenance garage panel (grooming-run-report "Last grooming run section in the
    /// garage panel", game-ui-grooming-run-report design D6): the whole resort's last run report, a row per slope with its
    /// piste sign, a name button that moves the camera to the slope, and Completed or a Failed button that shows the
    /// reason and its fix under the row. Rows are rebuilt only when the report changes, so an open reason stays open.
    /// </summary>
    public sealed class GroomingReportBlock
    {
        public const string SectionText = "Last grooming run";
        public const string NoRunText = "No grooming run yet";
        public const string UnderWayText = "Tonight's run is under way";
        public const string CompletedText = "Completed";
        public const string FailedText = "Failed";

        /// <summary>The link-style button class (a slope name): `brand` text, no fill, 48 px hit target.</summary>
        public const string LinkClass = "details-panel__link";

        /// <summary>The piste colour class prefix of a sign: details-panel__piste--green, --blue, --red, --black.</summary>
        public const string PisteClassPrefix = "details-panel__piste--";

        private readonly Func<GameSession> _session;
        private readonly VisualElement _rows;
        private readonly List<Row> _rowList = new List<Row>();
        private GroomingRunReport _shown;

        public GroomingReportBlock(VisualElement parent, Func<GameSession> session)
        {
            _session = session;
            Section = DetailsRows.Section(parent, SectionText);
            Root = new VisualElement { name = "grooming-report", pickingMode = PickingMode.Ignore };
            parent.Add(Root);
            UnderWayLabel = Caption("grooming-report-under-way", UnderWayText);
            EmptyLabel = Caption("grooming-report-empty", NoRunText);
            _rows = new VisualElement { name = "grooming-report-rows", pickingMode = PickingMode.Ignore };
            Root.Add(_rows);
        }

        public Label Section { get; }

        public VisualElement Root { get; }

        /// <summary>"Tonight's run is under way", shown while a run is in progress.</summary>
        public Label UnderWayLabel { get; }

        /// <summary>"No grooming run yet", shown while there is no report.</summary>
        public Label EmptyLabel { get; }

        /// <summary>What a slope name does: moves the camera to the point; tests may replace it.</summary>
        public Action<float2> Focus { get; set; } = p => CameraControls.Current?.FocusOn(p);

        /// <summary>The listed slope ids, in report order.</summary>
        public IEnumerable<int> SlopeIds
        {
            get
            {
                foreach (var r in _rowList)
                {
                    yield return r.SlopeId;
                }
            }
        }

        /// <summary>The name button of slope <paramref name="slopeId"/>'s row; null when it is not listed.</summary>
        public Button NameOf(int slopeId) => Find(slopeId)?.Name;

        /// <summary>The result of slope <paramref name="slopeId"/>'s row: "Completed" or "Failed".</summary>
        public string ResultOf(int slopeId)
        {
            var r = Find(slopeId);
            return r == null ? null : r.Completed != null ? r.Completed.text : r.Failed.text;
        }

        /// <summary>The Failed button of slope <paramref name="slopeId"/>'s row; null when it completed or is not listed.</summary>
        public Button FailedButtonOf(int slopeId) => Find(slopeId)?.Failed;

        /// <summary>The reason label under slope <paramref name="slopeId"/>'s row (hidden until Failed is tapped).</summary>
        public Label ReasonOf(int slopeId) => Find(slopeId)?.Reason;

        /// <summary>The fix label under slope <paramref name="slopeId"/>'s row (hidden until Failed is tapped).</summary>
        public Label FixOf(int slopeId) => Find(slopeId)?.Fix;

        /// <summary>Whether the reason and fix of slope <paramref name="slopeId"/> are showing.</summary>
        public bool IsReasonShown(int slopeId)
        {
            var r = Find(slopeId);
            return r?.Details != null && r.Details.style.display != DisplayStyle.None;
        }

        /// <summary>What tapping Failed does: shows or hides the reason and fix under the row.</summary>
        public void ToggleReason(int slopeId)
        {
            var r = Find(slopeId);
            if (r?.Details == null)
            {
                return;
            }

            var open = r.Details.style.display == DisplayStyle.None;
            r.Details.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            r.Failed.EnableInClassList(FailedOpenClass, open);
        }

        /// <summary>What tapping a slope name does: moves the camera to the middle of the slope; the panel stays open.</summary>
        public void FocusSlope(int slopeId)
        {
            var slope = _session()?.SlopeNetwork.FindSlope(slopeId);
            if (slope != null)
            {
                Focus?.Invoke(slope.Profile.PointAt(slope.Length * 0.5f));
            }
        }

        public void Refresh(GameSession session)
        {
            var grooming = session.Grooming;
            var report = grooming.LastRunReport;
            UnderWayLabel.style.display = grooming.RunInProgress ? DisplayStyle.Flex : DisplayStyle.None;
            EmptyLabel.style.display = report == null ? DisplayStyle.Flex : DisplayStyle.None;
            if (!ReferenceEquals(report, _shown))
            {
                Rebuild(report, grooming.WinchInvented);
            }

            foreach (var r in _rowList)
            {
                var slope = session.SlopeNetwork.FindSlope(r.SlopeId);
                if (slope != null)
                {
                    SetSign(r.Sign, r.Difficulty, slope.Colour);
                }

                if (r.Fix != null)
                {
                    r.Fix.text = GroomingRunTexts.Fix(r.Result, grooming.WinchInvented) ?? string.Empty;
                }
            }
        }

        private const string FailedOpenClass = "details-panel__toggle--open";
        private const string SwatchClass = "details-panel__piste-swatch";
        private const string DifficultyClass = "details-panel__piste-name";
        private const string StatusClass = "details-panel__status";
        private const string StatusIconClass = "details-panel__status-icon";
        private const string StatusValidClass = "details-panel__status-icon--valid";
        private const string StatusInvalidClass = "details-panel__status-icon--invalid";
        private const string CheckIcon = "\u2713";
        private const string CrossIcon = "\u2715";

        private sealed class Row
        {
            public int SlopeId;
            public GroomingNightResult Result;
            public VisualElement Sign;
            public Label Difficulty;
            public Button Name;
            public Label Completed;
            public Button Failed;
            public VisualElement Details;
            public Label Reason;
            public Label Fix;
        }

        private Row Find(int slopeId) => _rowList.Find(r => r.SlopeId == slopeId);

        private Label Caption(string name, string text)
        {
            var label = new Label(text) { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList("caption");
            label.AddToClassList("details-panel__key");
            label.style.display = DisplayStyle.None;
            Root.Add(label);
            return label;
        }

        private void Rebuild(GroomingRunReport report, bool winchInvented)
        {
            var open = new HashSet<int>();
            foreach (var r in _rowList)
            {
                if (r.Details != null && r.Details.style.display != DisplayStyle.None)
                {
                    open.Add(r.SlopeId); // a demolished slope's new report keeps the other rows' reasons open
                }
            }

            _shown = report;
            _rows.Clear();
            _rowList.Clear();
            if (report == null)
            {
                return;
            }

            foreach (var e in report.Entries)
            {
                var row = BuildRow(e, winchInvented);
                _rowList.Add(row);
                if (open.Contains(e.SlopeId) && row.Details != null)
                {
                    ToggleReason(e.SlopeId);
                }
            }
        }

        private Row BuildRow(GroomingRunReportEntry e, bool winchInvented)
        {
            var id = e.SlopeId;
            var r = new Row { SlopeId = id, Result = e.Result };
            var item = new VisualElement { name = "grooming-report-slope-" + id, pickingMode = PickingMode.Ignore };
            item.AddToClassList("details-panel__item");
            var line = DetailsRows.ControlRow(new VisualElement { pickingMode = PickingMode.Ignore });
            var left = new VisualElement { pickingMode = PickingMode.Ignore };
            left.style.flexDirection = FlexDirection.Row;
            left.style.alignItems = Align.Center;
            left.style.flexShrink = 1;
            // The piste sign: an 18px swatch in the piste colour with a 2px snow outline, always with its name
            // (design system, details panel: piste difficulty), so colour is never the only signal.
            r.Sign = new VisualElement { name = "grooming-report-sign-" + id, pickingMode = PickingMode.Ignore };
            r.Sign.AddToClassList(SwatchClass);
            r.Difficulty = new Label { name = "grooming-report-difficulty-" + id, pickingMode = PickingMode.Ignore };
            r.Difficulty.AddToClassList("caption");
            r.Difficulty.AddToClassList("details-panel__note");
            r.Difficulty.AddToClassList(DifficultyClass);
            r.Name = new Button(() => FocusSlope(id)) { text = "Slope " + id, name = "grooming-report-name-" + id };
            r.Name.AddToClassList("body");
            r.Name.AddToClassList(LinkClass);
            left.Add(r.Sign);
            left.Add(r.Name);
            left.Add(r.Difficulty);
            line.Add(left);
            if (e.Completed)
            {
                var result = new VisualElement { pickingMode = PickingMode.Ignore };
                result.AddToClassList(StatusClass);
                result.Add(StatusIcon(CheckIcon, StatusValidClass));
                r.Completed = new Label(CompletedText) { name = "grooming-report-result-" + id, pickingMode = PickingMode.Ignore };
                r.Completed.AddToClassList("body");
                r.Completed.AddToClassList("details-panel__value");
                result.Add(r.Completed);
                line.Add(result);
            }
            else
            {
                r.Failed = new Button(() => ToggleReason(id)) { text = FailedText, name = "grooming-report-failed-" + id };
                r.Failed.AddToClassList("mogul-button");
                r.Failed.AddToClassList("details-panel__button");
                r.Failed.AddToClassList("details-panel__control");
                var result = new VisualElement { pickingMode = PickingMode.Ignore };
                result.AddToClassList(StatusClass);
                result.Add(StatusIcon(CrossIcon, StatusInvalidClass));
                result.Add(r.Failed);
                line.Add(result);
            }

            item.Add(line);
            if (!e.Completed)
            {
                r.Details = new VisualElement { name = "grooming-report-details-" + id, pickingMode = PickingMode.Ignore };
                r.Details.style.display = DisplayStyle.None;
                r.Reason = new Label(GroomingRunTexts.Reason(e.Result) ?? string.Empty) { name = "grooming-report-reason-" + id, pickingMode = PickingMode.Ignore };
                r.Reason.AddToClassList("body");
                r.Reason.AddToClassList("details-panel__strong");
                r.Fix = new Label(GroomingRunTexts.Fix(e.Result, winchInvented) ?? string.Empty) { name = "grooming-report-fix-" + id, pickingMode = PickingMode.Ignore };
                r.Fix.AddToClassList("caption");
                r.Fix.AddToClassList("details-panel__note");
                r.Details.Add(r.Reason);
                r.Details.Add(r.Fix);
                item.Add(r.Details);
            }

            _rows.Add(item);
            return r;
        }

        private static Label StatusIcon(string glyph, string colourClass)
        {
            var icon = new Label(glyph) { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("body");
            icon.AddToClassList(StatusIconClass);
            icon.AddToClassList(colourClass);
            return icon;
        }

        private static void SetSign(VisualElement sign, Label difficulty, PisteColour colour)
        {
            difficulty.text = colour.ToString();
            foreach (PisteColour c in Enum.GetValues(typeof(PisteColour)))
            {
                sign.EnableInClassList(PisteClassPrefix + c.ToString().ToLowerInvariant(), c == colour);
            }
        }
    }
}
