using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Research;
using Mogul.Simulation.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Research panel (game-play-research-parallel-projects design §6, research-panel spec), opened from the Resort
    /// menu: the budget presets, the daily instalment, the money paid this month and season, the status, a row per
    /// available project in catalogue order (name, description, what it unlocks, progress bar and percentage, the
    /// estimated finish and an on/off switch), and the collapsed invented list. Locked and planned projects are not
    /// shown. Anchored to the right screen edge between the top HUD row and the bottom bar, scrollable, and closed by
    /// its Close button, a tap outside it or Escape. While open it follows <see cref="ResearchSystem.Changed"/>.
    /// </summary>
    public sealed class ResearchPanel
    {
        public const string EntryId = "research";
        public const string EntryLabel = "Research";
        public const string IconClass = "hud-icon--research";
        public const string InstanceName = "research-instance";
        public const string HiddenClass = "hud--hidden";
        public const string SelectedClass = "research__budget--selected";
        public const string NoEstimateText = "No estimate";
        public const string SwitchedOffText = "Switched off";
        public const string OnText = "On";
        public const string OffText = "Off";
        public const string HintText = "No research selected: points are being saved";

        /// <summary>The note in a Sandbox game (sandbox-mode "Everything available and unlocked").</summary>
        public const string SandboxText = "Research is not needed in Sandbox: every project is invented.";

        /// <summary>Gap kept to the HUD elements around the panel (px).</summary>
        public const float Gap = 8f;

        public const float MaxWidth = 420f;

        private static readonly CultureInfo Figures = CultureInfo.GetCultureInfo("en-GB");

        private readonly Func<GameSession> _session;
        private readonly VisualElement _hud;
        private readonly Dictionary<ResearchBudget, Button> _budgets = new Dictionary<ResearchBudget, Button>();
        private ResearchSystem _research;

        /// <param name="root">The HUD document root.</param>
        /// <param name="session">The running game.</param>
        public ResearchPanel(VisualElement root, Func<GameSession> session)
        {
            _hud = root;
            _session = session;
            Container = root.Q(InstanceName);
            Frame = Container.Q("research-frame");
            Panel = Container.Q("research-panel");
            CloseButton = Container.Q<Button>("research-close");
            Body = Container.Q<ScrollView>("research-body");
            Status = Container.Q<Label>("research-status");
            Instalment = Container.Q<Label>("research-instalment");
            SpentMonth = Container.Q<Label>("research-spent-month");
            SpentSeason = Container.Q<Label>("research-spent-season");
            Rows = Container.Q("research-list");
            Hint = Container.Q<Label>("research-hint");
            Hint.text = HintText;
            InventedToggle = Container.Q<Button>("research-invented-toggle");
            InventedList = Container.Q("research-invented");
            var budgets = Container.Q("research-budgets");
            foreach (var budget in ResearchBudgetPresets.All)
            {
                var chosen = budget;
                var button = new Button(() => ChooseBudget(chosen)) { name = "research-budget-" + ResearchBudgetPresets.NameOf(budget).ToLowerInvariant() };
                button.AddToClassList("mogul-button");
                button.AddToClassList("research__budget");
                _budgets[budget] = button;
                budgets.Add(button);
            }

            InventedToggle.clicked += () => SetInventedExpanded(!InventedExpanded);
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

        public Label Status { get; }

        public Label Instalment { get; }

        public Label SpentMonth { get; }

        public Label SpentSeason { get; }

        /// <summary>The project rows, in catalogue order.</summary>
        public VisualElement Rows { get; }

        /// <summary>"No research selected: points are being saved", above the rows while nothing is switched on.</summary>
        public Label Hint { get; }

        public bool HintShown => Hint.style.display != DisplayStyle.None;

        public Button InventedToggle { get; }

        public VisualElement InventedList { get; }

        public bool InventedExpanded { get; private set; }

        public bool IsOpen { get; private set; }

        /// <summary>Times the content was refreshed (for tests: live updates).</summary>
        public int Refreshes { get; private set; }

        public event Action Opened;

        public event Action Closed;

        public Button BudgetButton(ResearchBudget budget) => _budgets[budget];

        public bool IsSelected(ResearchBudget budget) => _budgets[budget].ClassListContains(SelectedClass);

        /// <summary>The row of a project; null when it has none (locked, planned, invented or unknown).</summary>
        public VisualElement RowOf(string projectId) => Rows.Q(RowName(projectId));

        /// <summary>The on/off switch of a project's row; null when it has no row.</summary>
        public Toggle SwitchOf(string projectId) => RowOf(projectId)?.Q<Toggle>(RowName(projectId) + "-switch");

        /// <summary>A text of a project's row ("name", "description", "unlocks", "percent", "estimate"); null when it has no row.</summary>
        public Label TextOf(string projectId, string part) => RowOf(projectId)?.Q<Label>(RowName(projectId) + "-" + part);

        public static string RowName(string projectId) => "research-row-" + projectId.Replace('.', '-');

        public static string BudgetText(ResearchBudget budget) =>
            $"{ResearchBudgetPresets.NameOf(budget)} · {HudFormat.Taler(ResearchBudgetPresets.MonthlyTaler(budget))} / month";

        public static string StatusText(ResearchStatus status) => status switch
        {
            ResearchStatus.Researching => "Researching",
            ResearchStatus.PausedNoBudget => "Paused (no budget)",
            ResearchStatus.PausedNoMoney => "Paused (not enough money)",
            _ => "Idle (no project)",
        };

        /// <summary>The progress as a whole percentage, rounded down: "25 %".</summary>
        public static string PercentText(double have, double need) =>
            $"{(need <= 0 ? 100 : (int)Math.Floor(Math.Max(0, Math.Min(1, have / need)) * 100 + 1e-9)).ToString(CultureInfo.InvariantCulture)} %";

        public static string DateText(DateTime date) => date.ToString("d MMM yyyy", Figures);

        public static string UnlocksText(ResearchProject p) =>
            "Unlocks: " + (p.UnlocksText.Length > 0 ? p.UnlocksText : string.Join(", ", p.Unlocks));

        /// <summary>The estimate line of a row: "Switched off", "No estimate" (budget None, beyond the horizon) or "Done by 7 Dec 2026".</summary>
        public static string EstimateText(ResearchSystem research, string projectId, DateTime today)
        {
            if (!research.IsOn(projectId))
            {
                return SwitchedOffText;
            }

            var finish = research.EstimatedFinish(projectId, today);
            return finish.HasValue ? "Done by " + DateText(finish.Value) : NoEstimateText;
        }

        /// <summary>The listed projects (research-panel "Project cards"): every available project, in catalogue order.</summary>
        public static List<ResearchProject> ListOrder(ResearchSystem research)
        {
            var list = new List<ResearchProject>();
            foreach (var p in research.Catalogue)
            {
                if (research.IsAvailable(p.Id))
                {
                    list.Add(p);
                }
            }

            return list;
        }

        public void Open()
        {
            var session = _session();
            if (IsOpen || session == null)
            {
                return;
            }

            IsOpen = true;
            _research = session.Research;
            _research.Changed += Refresh;
            SetInventedExpanded(false);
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
            if (_research != null)
            {
                _research.Changed -= Refresh;
                _research = null;
            }

            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        public void SetInventedExpanded(bool expanded)
        {
            InventedExpanded = expanded;
            InventedList.style.display = expanded ? DisplayStyle.Flex : DisplayStyle.None;
            RefreshInvented();
        }

        /// <summary>Shows the latest budget, spending, status, rows and inventions; keeps keyboard focus on the same control.</summary>
        public void Refresh()
        {
            var session = _session();
            if (_research == null || session == null)
            {
                return;
            }

            Refreshes++;
            var focused = Panel.focusController?.focusedElement as VisualElement;
            var focusedName = focused != null && Container.Contains(focused) ? focused.name : null;

            var today = session.Today;
            foreach (var pair in _budgets)
            {
                var selected = pair.Key == _research.Budget;
                pair.Value.text = (selected ? "✓ " : string.Empty) + BudgetText(pair.Key);
                pair.Value.EnableInClassList(SelectedClass, selected);
            }

            Status.text = "Status: " + StatusText(_research.Status);
            Instalment.text = $"Daily instalment in {today.ToString("MMMM", Figures)}: {HudFormat.Taler(_research.InstalmentTaler(today))}";
            SpentMonth.text = "Spent this month: " + HudFormat.Taler(_research.SpentThisMonthTaler(today));
            SpentSeason.text = "Spent this season: " + HudFormat.Taler(_research.SpentThisSeasonTaler(today));

            // research-panel "Hint when nothing is switched on".
            // In Sandbox the hint says research is not needed (sandbox-mode "Everything available and unlocked").
            Hint.text = session.IsSandbox ? SandboxText : HintText;
            Hint.style.display = session.IsSandbox || _research.SwitchedOn.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            Rows.Clear();
            foreach (var project in ListOrder(_research))
            {
                Rows.Add(BuildRow(project, today));
            }

            RefreshInvented();
            if (!string.IsNullOrEmpty(focusedName))
            {
                var again = Container.Q(focusedName);
                (again != null && again.canGrabFocus ? again : Panel).Focus();
            }
        }

        private void RefreshInvented()
        {
            var count = _research?.Invented.Count ?? 0;
            InventedToggle.text = $"{(InventedExpanded ? "▾" : "▸")} Invented ({count})";
            InventedList.Clear();
            if (_research == null || !InventedExpanded)
            {
                return;
            }

            foreach (var id in _research.Invented)
            {
                var label = new Label(_research.Find(id)?.Name ?? id) { name = "research-invented-" + id.Replace('.', '-'), pickingMode = PickingMode.Ignore };
                label.AddToClassList("body");
                label.AddToClassList("research__invented-item");
                InventedList.Add(label);
            }
        }

        private VisualElement BuildRow(ResearchProject p, DateTime today)
        {
            var name = RowName(p.Id);
            var on = _research.IsOn(p.Id);
            var row = new VisualElement { name = name };
            row.AddToClassList("research__card");
            row.EnableInClassList("research__card--on", on);

            var head = new VisualElement();
            head.AddToClassList("research__card-head");
            var titles = new VisualElement { pickingMode = PickingMode.Ignore };
            titles.AddToClassList("research__card-titles");
            titles.Add(RowLabel(name + "-name", p.Name, "research__card-name"));
            titles.Add(RowLabel(name + "-unlocks", UnlocksText(p), "research__card-line"));
            head.Add(titles);
            head.Add(BuildSwitch(name + "-switch", p.Id, on));
            row.Add(head);

            if (p.Description.Length > 0)
            {
                row.Add(RowLabel(name + "-description", p.Description, "research__card-line"));
            }

            var progress = new VisualElement { pickingMode = PickingMode.Ignore };
            progress.AddToClassList("research__progress");
            var have = _research.PointsOf(p.Id);
            var bar = new VisualElement { name = name + "-bar", pickingMode = PickingMode.Ignore };
            bar.AddToClassList("research__bar");
            var fill = new VisualElement { name = name + "-bar-fill", pickingMode = PickingMode.Ignore };
            fill.AddToClassList("research__bar-fill");
            fill.style.width = Length.Percent((float)Math.Max(0, Math.Min(100, have / p.Points * 100)));
            bar.Add(fill);
            progress.Add(bar);
            progress.Add(RowLabel(name + "-percent", PercentText(have, p.Points), "research__percent"));
            row.Add(progress);
            row.Add(RowLabel(name + "-estimate", EstimateText(_research, p.Id, today), "research__card-line"));
            return row;
        }

        /// <summary>
        /// The row's on/off switch (design §6): a pill Toggle with its knob and an "On"/"Off" text, at least 44×44,
        /// focusable and flipped by tap, click or Submit. The state shows by the knob's side and the text, not colour alone.
        /// </summary>
        private Toggle BuildSwitch(string name, string projectId, bool on)
        {
            var toggle = new Toggle { name = name, text = on ? OnText : OffText };
            toggle.SetValueWithoutNotify(on);
            toggle.AddToClassList("research__switch");
            var track = toggle.Q(className: Toggle.checkmarkUssClassName);
            var knob = new VisualElement { pickingMode = PickingMode.Ignore };
            knob.AddToClassList("research__switch-knob");
            track?.Add(knob);
            toggle.RegisterValueChangedCallback(evt =>
            {
                toggle.text = evt.newValue ? OnText : OffText;
                _session()?.SetResearchOn(projectId, evt.newValue); // raises Changed: the rows are rebuilt
            });
            return toggle;
        }

        private static Label RowLabel(string name, string text, string style)
        {
            var label = new Label(text) { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList("body");
            label.AddToClassList(style);
            return label;
        }

        private void ChooseBudget(ResearchBudget budget) => _session()?.SetResearchBudget(budget);

        /// <summary>
        /// Keeps the panel right-anchored below the top HUD row, above the bottom bar, the Main menu button and the
        /// debug toggles, and left of the camera controls, at any window shape and UI scale.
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
            top = Mathf.Max(top, Bottom("hud-top-area"), Bottom("notification-line"));
            bottom = Mathf.Min(bottom, Top("build"));
            var strip = _hud.Q("camera-controls-strip");
            if (strip != null && strip.resolvedStyle.display != DisplayStyle.None && strip.worldBound.width > 0f)
            {
                right = Mathf.Min(right, strip.worldBound.xMin - Gap);
            }

            var debug = _hud.Q("debug-stack");
            if (debug != null && debug.worldBound.width > 0f && debug.worldBound.yMin < bottom)
            {
                bottom = Mathf.Min(bottom, debug.worldBound.yMin - Gap); // the debug toggles sit bottom right
            }

            var width = Mathf.Max(0f, Mathf.Min(MaxWidth, right - area.xMin - 24f));
            Frame.style.top = top - area.yMin;
            Frame.style.bottom = area.yMax - bottom;
            Frame.style.right = area.xMax - right;
            Frame.style.width = width;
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

        private float Bottom(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMax) ? e.worldBound.yMax + Gap : float.MinValue;
        }

        private float Top(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMin) ? e.worldBound.yMin - Gap : float.MaxValue;
        }
    }
}
