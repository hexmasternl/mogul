using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Research;
using Mogul.Simulation.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>How a project card is shown (research-panel "Active project and queue shown first").</summary>
    public enum ResearchCardKind
    {
        Active,
        Queued,
        Available,
        Locked,
    }

    /// <summary>One card in the order the panel shows it.</summary>
    public readonly struct ResearchCardEntry
    {
        public ResearchCardEntry(ResearchProject project, ResearchCardKind kind, int queuePosition)
        {
            Project = project;
            Kind = kind;
            QueuePosition = queuePosition;
        }

        public ResearchProject Project { get; }

        public ResearchCardKind Kind { get; }

        /// <summary>1-based place in the queue (queued cards only; 0 otherwise).</summary>
        public int QueuePosition { get; }
    }

    /// <summary>
    /// The Research panel (game-play-research-panel design §8, research-panel spec), opened from the Resort menu: the
    /// budget presets, the daily instalment, the money paid this month and season, the status, a card per project
    /// that isn't invented (active, queued and numbered, available, locked) with its actions, and the collapsed
    /// invented list. Anchored to the right screen edge between the top HUD row and the bottom bar, scrollable, and
    /// closed by its Close button, a tap outside it or Escape. While open it follows <see cref="ResearchSystem.Changed"/>.
    /// </summary>
    public sealed class ResearchPanel
    {
        public const string EntryId = "research";
        public const string EntryLabel = "Research";
        public const string IconClass = "hud-icon--research";
        public const string InstanceName = "research-instance";
        public const string HiddenClass = "hud--hidden";
        public const string SelectedClass = "research__budget--selected";
        public const string QueueFullText = "Queue full";
        public const string NoEstimateText = "No estimate";
        public const string ComingSoonText = "Coming soon";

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
            Cards = Container.Q("research-cards");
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

            Tree = new ResearchTreeView(session);
            Container.Q("research-tree-host").Add(Tree.Root);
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

        /// <summary>The project cards, in display order.</summary>
        public VisualElement Cards { get; }

        public Button InventedToggle { get; }

        public VisualElement InventedList { get; }

        /// <summary>The research tree graph (game-research-tree design §7).</summary>
        public ResearchTreeView Tree { get; }

        public bool InventedExpanded { get; private set; }

        public bool IsOpen { get; private set; }

        /// <summary>Times the content was refreshed (for tests: live updates).</summary>
        public int Refreshes { get; private set; }

        public event Action Opened;

        public event Action Closed;

        public Button BudgetButton(ResearchBudget budget) => _budgets[budget];

        public bool IsSelected(ResearchBudget budget) => _budgets[budget].ClassListContains(SelectedClass);

        /// <summary>The card of a project; null when it has none (invented or unknown).</summary>
        public VisualElement CardOf(string projectId) => Cards.Q(CardName(projectId));

        /// <summary>A card's action button ("start", "queue", "stop", "up", "down", "remove"); null when the card has none.</summary>
        public Button ActionOf(string projectId, string action) => CardOf(projectId)?.Q<Button>(CardName(projectId) + "-" + action);

        public static string CardName(string projectId) => "research-card-" + projectId.Replace('.', '-');

        public static string BudgetText(ResearchBudget budget) =>
            $"{ResearchBudgetPresets.NameOf(budget)} · {HudFormat.Taler(ResearchBudgetPresets.MonthlyTaler(budget))} / month";

        public static string StatusText(ResearchStatus status) => status switch
        {
            ResearchStatus.Researching => "Researching",
            ResearchStatus.PausedNoBudget => "Paused (no budget)",
            ResearchStatus.PausedNoMoney => "Paused (not enough money)",
            _ => "Idle (no project)",
        };

        public static string PointsText(double have, double need) =>
            $"{Math.Floor(have * 10 + 1e-9) / 10:0.#} / {need:0.#} RP".Replace(',', '.');

        public static string DateText(DateTime date) => date.ToString("d MMMM yyyy", Figures);

        /// <summary>"Requires: A, B" for the prerequisites of <paramref name="projectId"/> that are not invented.</summary>
        public static string RequiresText(ResearchSystem research, string projectId)
        {
            var names = new List<string>();
            foreach (var p in research.MissingPrerequisites(projectId))
            {
                names.Add(p.Name);
            }

            return "Requires: " + string.Join(", ", names);
        }

        /// <summary>The cards in display order: the active project, the queue (numbered), then available, then locked.</summary>
        public static List<ResearchCardEntry> CardOrder(ResearchSystem research)
        {
            var list = new List<ResearchCardEntry>();
            var active = research.Find(research.ActiveId);
            if (active != null)
            {
                list.Add(new ResearchCardEntry(active, ResearchCardKind.Active, 0));
            }

            for (var i = 0; i < research.Queue.Count; i++)
            {
                var queued = research.Find(research.Queue[i]);
                if (queued != null)
                {
                    list.Add(new ResearchCardEntry(queued, ResearchCardKind.Queued, i + 1));
                }
            }

            foreach (var kind in new[] { ResearchCardKind.Available, ResearchCardKind.Locked })
            {
                foreach (var p in research.Catalogue)
                {
                    if (research.IsInvented(p.Id) || p.Id == research.ActiveId || research.IsQueued(p.Id))
                    {
                        continue;
                    }

                    if (research.IsAvailable(p.Id) == (kind == ResearchCardKind.Available))
                    {
                        list.Add(new ResearchCardEntry(p, kind, 0));
                    }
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
            Tree.Bind(_research);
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

        /// <summary>Shows the latest budget, spending, status, cards and inventions; keeps keyboard focus on the same control.</summary>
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

            Cards.Clear();
            foreach (var entry in CardOrder(_research))
            {
                Cards.Add(BuildCard(entry, today));
            }

            RefreshInvented();
            Tree.Refresh();
            if (focusedName != null && !string.IsNullOrEmpty(focusedName))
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

        private VisualElement BuildCard(ResearchCardEntry entry, DateTime today)
        {
            var p = entry.Project;
            var name = CardName(p.Id);
            var card = new VisualElement { name = name };
            card.AddToClassList("research__card");
            card.EnableInClassList("research__card--active", entry.Kind == ResearchCardKind.Active);

            var head = new VisualElement { pickingMode = PickingMode.Ignore };
            head.AddToClassList("research__card-head");
            head.Add(CardLabel(name + "-name", p.Name, "research__card-name"));
            var tag = entry.Kind switch
            {
                ResearchCardKind.Active => "Active",
                ResearchCardKind.Queued => entry.QueuePosition.ToString(CultureInfo.InvariantCulture),
                ResearchCardKind.Locked => p.Planned ? ComingSoonText : "Locked",
                _ => string.Empty,
            };
            if (tag.Length > 0)
            {
                head.Add(CardLabel(name + "-tag", tag, "research__card-tag"));
            }

            card.Add(head);
            card.Add(CardLabel(name + "-branch", "Branch: " + p.Branch, "research__card-line"));
            card.Add(CardLabel(name + "-unlocks", "Unlocks: " + (p.UnlocksText.Length > 0 ? p.UnlocksText : string.Join(", ", p.Unlocks)), "research__card-line"));
            var have = _research.PointsOf(p.Id);
            var bar = new VisualElement { name = name + "-bar", pickingMode = PickingMode.Ignore };
            bar.AddToClassList("research__bar");
            var fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.AddToClassList("research__bar-fill");
            fill.style.width = Length.Percent((float)Math.Max(0, Math.Min(100, have / p.Points * 100)));
            bar.Add(fill);
            card.Add(bar);
            card.Add(CardLabel(name + "-points", PointsText(have, p.Points), "research__card-line"));

            if (entry.Kind == ResearchCardKind.Locked)
            {
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("research__lock-row");
                var icon = new VisualElement { name = name + "-lock", pickingMode = PickingMode.Ignore };
                icon.AddToClassList("research__lock");
                row.Add(icon);
                row.Add(CardLabel(name + "-requires", p.Planned ? ComingSoonText + ": not in the game yet" : RequiresText(_research, p.Id), "research__card-line"));
                card.Add(row);
            }
            else
            {
                var prerequisites = new List<string>();
                foreach (var pre in p.Prerequisites)
                {
                    prerequisites.Add(_research.Find(pre)?.Name ?? pre);
                }

                card.Add(CardLabel(name + "-prerequisites",
                    "Prerequisites: " + (prerequisites.Count == 0 ? "none" : string.Join(", ", prerequisites)), "research__card-line"));
            }

            if (entry.Kind == ResearchCardKind.Active || entry.Kind == ResearchCardKind.Queued)
            {
                var finish = _research.EstimatedFinish(p.Id, today);
                card.Add(CardLabel(name + "-estimate", finish.HasValue ? "Estimated finish: " + DateText(finish.Value) : NoEstimateText, "research__card-line"));
            }

            var actions = new VisualElement();
            actions.AddToClassList("research__actions");
            var session = _session();
            switch (entry.Kind)
            {
                case ResearchCardKind.Available:
                    actions.Add(MakeAction(name, "start", "Start", () => session?.StartResearch(p.Id)));
                    var full = _research.QueueFull;
                    var queue = MakeAction(name, "queue", full ? QueueFullText : "Queue", () => session?.QueueResearch(p.Id));
                    queue.SetEnabled(!full);
                    actions.Add(queue);
                    break;
                case ResearchCardKind.Active:
                    actions.Add(MakeAction(name, "stop", "Stop", () => session?.StopResearch()));
                    break;
                case ResearchCardKind.Queued:
                    var up = MakeAction(name, "up", "Move up", () => session?.MoveQueued(p.Id, -1));
                    up.SetEnabled(entry.QueuePosition > 1);
                    var down = MakeAction(name, "down", "Move down", () => session?.MoveQueued(p.Id, +1));
                    down.SetEnabled(entry.QueuePosition < _research.Queue.Count);
                    actions.Add(up);
                    actions.Add(down);
                    actions.Add(MakeAction(name, "remove", "Remove", () => session?.RemoveQueued(p.Id)));
                    break;
                case ResearchCardKind.Locked when _research.ActiveId != null && _research.CanQueue(p.Id):
                    var behind = _research.QueueFull;
                    var queueBehind = MakeAction(name, "queue", behind ? QueueFullText : "Queue", () => session?.QueueResearch(p.Id));
                    queueBehind.SetEnabled(!behind); // queued behind its active or queued prerequisite (research-tree)
                    actions.Add(queueBehind);
                    break;
            }

            if (actions.childCount > 0)
            {
                card.Add(actions);
            }

            return card;
        }

        private static Label CardLabel(string name, string text, string style)
        {
            var label = new Label(text) { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList("body");
            label.AddToClassList(style);
            return label;
        }

        private static Button MakeAction(string card, string action, string text, Action run)
        {
            var button = new Button(run) { name = card + "-" + action, text = text };
            button.AddToClassList("mogul-button");
            button.AddToClassList("research__action");
            return button;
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
            bottom = Mathf.Min(bottom, Top("build"), Top("main-menu"));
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
            if (Time.frameCount == _cardClosedFrame)
            {
                return; // the same Escape press already closed the tree's card
            }

            if (Tree.CardOpen)
            {
                Tree.CloseCard();
                return;
            }

            Close();
        }

        private int _cardClosedFrame = -1;

        private void OnKey(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape)
            {
                evt.StopPropagation();
                if (Tree.CardOpen)
                {
                    Tree.CloseCard(); // Escape closes the node card first (research-tree-view "Escape closes the card")
                    _cardClosedFrame = Time.frameCount;
                    return;
                }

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
