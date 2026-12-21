using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Mogul.Simulation.Milestones;
using Mogul.Simulation.Session;
using Mogul.UI.Details;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Milestones panel (milestones-panel spec; game-play-milestones design §6), opened from the Goals pill: the
    /// Active (progress bar and "412 / 1,000"), Completed (Claim, or "Claimed" with the date) and Upcoming ("After:
    /// prerequisite") groups. Anchored to the left screen edge between the top HUD row and the bottom bar, scrollable,
    /// closed by its Close button, a tap outside it or Escape. While open it follows <see cref="MilestoneSystem.Changed"/>.
    /// It has the details panel's look (game-ui-details-panel-design §5): rows are compact read-only rows with no hit
    /// target, and only controls (Close, Claim) are at least 44 × 44.
    /// </summary>
    public sealed class MilestonesPanel
    {
        public const string InstanceName = "milestones-instance";
        public const string HiddenClass = "hud--hidden";
        public const string ActiveEmptyText = "Nothing to work on right now.";
        public const string CompletedEmptyText = "No milestones reached yet.";
        public const string UpcomingEmptyText = "No more milestones ahead.";
        public const string ClaimText = "Claim";

        /// <summary>Gap kept to the HUD elements around the panel (px).</summary>
        public const float Gap = 8f;

        public const float MaxWidth = 380f;

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private readonly Func<GameSession> _session;
        private readonly VisualElement _hud;
        private readonly Dictionary<string, Row> _rows = new Dictionary<string, Row>();
        private MilestoneSystem _milestones;
        private Mogul.Simulation.Setup.ScenarioSystem _scenario;

        /// <param name="root">The HUD document root.</param>
        /// <param name="session">The running game.</param>
        public MilestonesPanel(VisualElement root, Func<GameSession> session)
        {
            _hud = root;
            _session = session;
            Container = root.Q(InstanceName);
            Frame = Container.Q("milestones-frame");
            Panel = Container.Q("milestones-panel");
            CloseButton = Container.Q<Button>("milestones-close");
            Body = Container.Q<ScrollView>("milestones-body");
            ActiveGroup = Container.Q("milestones-active");
            CompletedGroup = Container.Q("milestones-completed");
            UpcomingGroup = Container.Q("milestones-upcoming");
            ActiveHeading = Container.Q<Label>("milestones-active-heading");
            CompletedHeading = Container.Q<Label>("milestones-completed-heading");
            UpcomingHeading = Container.Q<Label>("milestones-upcoming-heading");
            ScenarioSection = Container.Q("milestones-scenario");
            ScenarioHeading = Container.Q<Label>("milestones-scenario-heading");
            ScenarioDeadline = Container.Q<Label>("milestones-scenario-deadline");
            ScenarioGoals = Container.Q("milestones-scenario-goals");

            CloseButton.clicked += Close;
            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Panel.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Container.RegisterCallback<PointerDownEvent>(OnPointerDown); // a tap outside the frame closes
            Container.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            Container.style.display = DisplayStyle.None;
        }

        public VisualElement Container { get; }

        public VisualElement Frame { get; }

        public VisualElement Panel { get; }

        public Button CloseButton { get; }

        public ScrollView Body { get; }

        public VisualElement ActiveGroup { get; }

        public VisualElement CompletedGroup { get; }

        public VisualElement UpcomingGroup { get; }

        public Label ActiveHeading { get; }

        public Label CompletedHeading { get; }

        public Label UpcomingHeading { get; }

        /// <summary>The scenario section above the milestones (game-scenarios "Goals shown in the Goals panel"); hidden outside scenarios.</summary>
        public VisualElement ScenarioSection { get; }

        /// <summary>The scenario's name ("Scenario won: …" once won).</summary>
        public Label ScenarioHeading { get; }

        /// <summary>"Deadline 30 April 2028 · 412 days left".</summary>
        public Label ScenarioDeadline { get; }

        /// <summary>One row per goal: its description, "1,240 / 5,000" and a bar.</summary>
        public VisualElement ScenarioGoals { get; }

        public bool IsOpen { get; private set; }

        /// <summary>Times the content was rebuilt (for tests: live updates).</summary>
        public int Refreshes { get; private set; }

        public event Action Opened;

        public event Action Closed;

        /// <summary>The group a milestone's row is in now.</summary>
        public VisualElement GroupOf(string id) => _rows.TryGetValue(id, out var row) ? row.Root.parent : null;

        /// <summary>A milestone's row: title, detail text, progress bar and Claim button.</summary>
        public Row RowOf(string id) => _rows.TryGetValue(id, out var row) ? row : null;

        /// <summary>The empty text of a group, or null when it lists milestones.</summary>
        public static string EmptyTextOf(VisualElement group) =>
            group.childCount == 1 && group[0] is Label { name: "milestones-empty" } label ? label.text : null;

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void Open()
        {
            var session = _session();
            if (IsOpen || session == null)
            {
                return;
            }

            IsOpen = true;
            _milestones = session.Milestones;
            _milestones.Changed += Refresh;
            _scenario = session.Scenario;
            if (_scenario != null)
            {
                _scenario.Changed += Refresh;
            }

            Refresh();
            Container.RemoveFromClassList(HiddenClass);
            Container.style.display = DisplayStyle.Flex;
            Body.scrollOffset = Vector2.zero;
            Layout();
            Panel.Focus();
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            if (_milestones != null)
            {
                _milestones.Changed -= Refresh;
                _milestones = null;
            }

            if (_scenario != null)
            {
                _scenario.Changed -= Refresh;
                _scenario = null;
            }

            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        /// <summary>Rebuilds the three groups from the milestones' current states.</summary>
        public void Refresh()
        {
            var milestones = _milestones;
            if (milestones == null)
            {
                return;
            }

            Refreshes++;
            RefreshScenario();
            _rows.Clear();
            ActiveGroup.Clear();
            CompletedGroup.Clear();
            UpcomingGroup.Clear();
            var active = new List<MilestoneDefinition>();
            var unclaimed = new List<MilestoneDefinition>();
            var claimed = new List<MilestoneDefinition>();
            var upcoming = new List<MilestoneDefinition>();
            foreach (var m in milestones.Catalogue)
            {
                switch (milestones.StatusOf(m.Id))
                {
                    case MilestoneStatus.Active:
                        active.Add(m);
                        break;
                    case MilestoneStatus.Completed:
                        unclaimed.Add(m);
                        break;
                    case MilestoneStatus.Claimed:
                        claimed.Add(m);
                        break;
                    default:
                        upcoming.Add(m);
                        break;
                }
            }

            foreach (var m in active)
            {
                var measure = milestones.Measure(m.Id);
                AddRow(ActiveGroup, m, ProgressText(measure, m.Target) + " · " + m.Reward.Text, MilestoneMetrics.Progress(measure, m.Target), false, null);
            }

            foreach (var m in unclaimed)
            {
                AddRow(CompletedGroup, m, "Reward: " + m.Reward.Text, null, true, null);
            }

            foreach (var m in claimed.OrderBy(m => milestones.StateOf(m.Id).ClaimedAt))
            {
                AddRow(CompletedGroup, m, m.Reward.Text, null, false, "Claimed " + DateText(milestones.StateOf(m.Id).ClaimedAt ?? 0));
            }

            foreach (var m in upcoming)
            {
                var after = milestones.Definition(m.PrerequisiteId).Title;
                AddRow(UpcomingGroup, m, "After: " + after + " · " + m.Reward.Text, null, false, null);
            }

            ShowGroup(ActiveGroup, ActiveHeading, "Active", active.Count, ActiveEmptyText);
            ShowGroup(CompletedGroup, CompletedHeading, "Completed", unclaimed.Count + claimed.Count, CompletedEmptyText);
            ShowGroup(UpcomingGroup, UpcomingHeading, "Upcoming", upcoming.Count, UpcomingEmptyText);
        }

        /// <summary>
        /// The scenario section: the scenario's name (and its outcome once decided), the deadline with the days left, and
        /// each goal with its last evaluated value as a bar and as text ("1,240 / 5,000").
        /// </summary>
        private void RefreshScenario()
        {
            var scenario = _scenario;
            var shown = scenario != null;
            ScenarioSection.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            ActiveHeading.EnableInClassList("milestones__heading--first", !shown);
            ScenarioGoals.Clear();
            if (!shown)
            {
                return;
            }

            var state = scenario.State;
            ScenarioHeading.text = scenario.Outcome switch
            {
                Mogul.Simulation.Setup.ScenarioOutcome.Won => "Scenario won: " + state.Name,
                Mogul.Simulation.Setup.ScenarioOutcome.Lost => "Scenario lost: " + state.Name,
                _ => state.Name,
            };
            ScenarioDeadline.text = DeadlineText(state.Deadline, scenario.DaysLeft);
            for (var i = 0; i < scenario.Goals.Count; i++)
            {
                var goal = scenario.Goals[i];
                var value = scenario.ValueOf(i);
                var row = new Row("scenario-goal-" + i, goal.Description, goal.ProgressText(value) + (goal.IsMet(value) ? " · met" : ""),
                    goal.Progress(value), null, null, null);
                ScenarioGoals.Add(row.Root);
            }
        }

        /// <summary>"Deadline 30 Apr 2028 · 412 days left", "Deadline today", or "No deadline" (after Keep playing).</summary>
        public static string DeadlineText(DateTime? deadline, int? daysLeft)
        {
            if (!deadline.HasValue)
            {
                return "No deadline";
            }

            var date = "Deadline " + deadline.Value.ToString("d MMM yyyy", Invariant);
            var days = daysLeft ?? 0;
            return days <= 0 ? date + " · last day" : date + " · " + days.ToString("N0", Invariant) + (days == 1 ? " day left" : " days left");
        }

        /// <summary>The rows of the scenario's goals, in goal order.</summary>
        public IReadOnlyList<VisualElement> ScenarioGoalRows => ScenarioGoals.Children().ToList();

        /// <summary>"412 / 1,000".</summary>
        public static string ProgressText(long measure, long target) =>
            Math.Min(measure, target).ToString("N0", Invariant) + " / " + target.ToString("N0", Invariant);

        /// <summary>The game date of <paramref name="gameSeconds"/> as "3 Nov".</summary>
        public static string DateText(long gameSeconds) =>
            Mogul.Simulation.Time.GameCalendar.LocalDateTimeAt(gameSeconds).ToString("d MMM", Invariant);

        private void AddRow(VisualElement group, MilestoneDefinition m, string detail, float? progress, bool claim, string claimed)
        {
            var row = new Row(m.Id, m.Title, detail, progress, claim ? ClaimText : null, claimed, () => _milestones?.Claim(m.Id));
            _rows[m.Id] = row;
            group.Add(row.Root);
        }

        private static void ShowGroup(VisualElement group, Label heading, string name, int count, string emptyText)
        {
            heading.text = name + " (" + count.ToString(Invariant) + ")";
            if (count == 0)
            {
                var empty = new Label(emptyText) { name = "milestones-empty", pickingMode = PickingMode.Ignore };
                empty.AddToClassList("body");
                empty.AddToClassList("milestones__empty");
                group.Add(empty);
            }
        }

        /// <summary>
        /// Keeps the panel left-anchored below the top HUD row (and the speed controls under the money pill), above the
        /// bottom bar, the Main menu button and the debug toggles, and left of the camera controls.
        /// </summary>
        public void Layout()
        {
            var area = Container.worldBound;
            if (float.IsNaN(area.width) || area.width <= 0f)
            {
                return;
            }

            var top = area.yMin + 24f;
            var bottom = area.yMax - 24f;
            var right = area.xMax - 24f;
            top = Mathf.Max(top, Bottom("hud-top-area"), Bottom("notification-line"), Bottom("speed-controls"));
            bottom = Mathf.Min(bottom, Top("build"));
            var strip = _hud.Q("camera-controls-strip");
            if (strip != null && strip.resolvedStyle.display != DisplayStyle.None && strip.worldBound.width > 0f)
            {
                right = Mathf.Min(right, strip.worldBound.xMin - Gap);
            }

            var debug = _hud.Q("debug-stack");
            if (debug != null && debug.worldBound.width > 0f && debug.worldBound.yMin < bottom)
            {
                right = Mathf.Min(right, debug.worldBound.xMin - Gap);
            }

            Frame.style.top = top - area.yMin;
            Frame.style.bottom = area.yMax - bottom;
            Frame.style.left = 24f;
            Frame.style.width = Mathf.Max(0f, Mathf.Min(MaxWidth, right - area.xMin - 24f));
        }

        private float Bottom(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.resolvedStyle.display != DisplayStyle.None && e.worldBound.height > 0f ? e.worldBound.yMax + Gap : float.NegativeInfinity;
        }

        private float Top(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.resolvedStyle.display != DisplayStyle.None && e.worldBound.height > 0f ? e.worldBound.yMin - Gap : float.PositiveInfinity;
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (IsOpen && evt.target == Container)
            {
                evt.StopPropagation();
                Close();
            }
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            evt.StopPropagation();
            Close();
        }

        private void OnKey(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                evt.StopPropagation();
                Close();
            }
        }

        /// <summary>
        /// One milestone: a title row (with Claim or "Claimed 3 Nov" on the right), a detail row and, when active, a
        /// progress bar. The rows are the details panel's compact read-only rows; only the title row of an unclaimed
        /// milestone is a control row, because it holds the Claim button (a 48 px control).
        /// </summary>
        public sealed class Row
        {
            internal Row(string id, string title, string detail, float? progress, string claimText, string claimedText, Action claim)
            {
                Id = id;
                Root = new VisualElement { name = "milestone-" + id };
                Root.AddToClassList("milestones__row");
                Root.AddToClassList("details-panel__item");
                TitleRow = new VisualElement { pickingMode = PickingMode.Ignore };
                TitleRow.AddToClassList(DetailsRows.RowClass);
                Root.Add(TitleRow);
                Title = new Label(title) { pickingMode = PickingMode.Ignore };
                Title.AddToClassList("body");
                Title.AddToClassList("details-panel__strong");
                Title.AddToClassList("milestones__row-title");
                TitleRow.Add(Title);
                DetailRow = new VisualElement { pickingMode = PickingMode.Ignore };
                DetailRow.AddToClassList(DetailsRows.RowClass);
                Root.Add(DetailRow);
                Detail = new Label(detail) { pickingMode = PickingMode.Ignore };
                Detail.AddToClassList("label");
                Detail.AddToClassList("milestones__row-detail");
                DetailRow.Add(Detail);
                if (claimText != null)
                {
                    DetailsRows.ControlRow(TitleRow);
                    ClaimButton = new Button(claim) { name = "milestone-claim-" + id, text = claimText };
                    ClaimButton.AddToClassList("mogul-button");
                    ClaimButton.AddToClassList("details-panel__control");
                    ClaimButton.AddToClassList("milestones__claim");
                    TitleRow.Add(ClaimButton);
                }

                if (claimedText != null)
                {
                    Claimed = new Label(claimedText) { pickingMode = PickingMode.Ignore };
                    Claimed.AddToClassList("caption");
                    Claimed.AddToClassList("milestones__claimed");
                    TitleRow.Add(Claimed);
                }

                if (progress.HasValue)
                {
                    Progress = progress.Value;
                    var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                    bar.AddToClassList("milestones__bar");
                    BarFill = new VisualElement { pickingMode = PickingMode.Ignore };
                    BarFill.AddToClassList("milestones__bar-fill");
                    BarFill.style.width = Length.Percent(Mathf.Clamp01(progress.Value) * 100f);
                    bar.Add(BarFill);
                    Root.Add(bar);
                }
            }

            public string Id { get; }

            public VisualElement Root { get; }

            public Label Title { get; }

            /// <summary>The row with the title and, on the right, Claim or "Claimed 3 Nov".</summary>
            public VisualElement TitleRow { get; }

            /// <summary>The read-only compact row that holds <see cref="Detail"/>.</summary>
            public VisualElement DetailRow { get; }

            /// <summary>"412 / 1,000 · Tl 250,000", "Reward: Tl 25,000" or "After: … · Tl 50,000".</summary>
            public Label Detail { get; }

            /// <summary>Claim, on an unclaimed completed milestone; null otherwise.</summary>
            public Button ClaimButton { get; }

            /// <summary>"Claimed 3 Nov", on a claimed milestone; null otherwise.</summary>
            public Label Claimed { get; }

            /// <summary>The bar's fill share (active rows only; 0 otherwise).</summary>
            public float Progress { get; }

            public VisualElement BarFill { get; }
        }
    }
}
