using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Viewing;
using Mogul.UI.Charts;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Finance panel (finance-panel spec), opened from the Resort menu: tabs for Today, This month and the Season,
    /// the summary and one row per category with money in the period, a balance line chart, a result-per-month bar
    /// chart and the structures sorted by profit. Anchored to the left screen edge between the top HUD row and the
    /// bottom bar, scrolling, and closed by its Close button, a tap outside it or Escape. While open it follows the
    /// ledger and the day change, refreshing at most once per real second. Everything works by tap alone: charts show
    /// values on tap (never on hover), the structure rows are buttons, nothing needs a right-click or a shortcut.
    /// </summary>
    public sealed class FinancePanel
    {
        public const string EntryId = "finances";
        public const string EntryLabel = "Finances";
        public const string IconClass = "hud-icon--finances";
        public const string InstanceName = "finance-instance";
        public const string HiddenClass = "hud--hidden";
        public const string TabSelectedClass = "finance__tab--selected";
        public const string BestFirstText = "Best first";
        public const string WorstFirstText = "Worst first";
        public const string BalanceHint = "Tap the line to see a day";
        public const string ResultHint = "Tap a bar to see a month";
        public const string NothingYetText = "Nothing booked yet in this period.";
        public const string BankText = "Bank";
        public const string BankIconClass = "hud-icon--finances";
        public const string BankWarningIconClass = "hud-icon--warning";
        public const string FinancingHeading = "Financing";
        public const string FinancingCaption = "Borrowing and repaying loan principal is not profit or loss.";

        /// <summary>The least real time between two refreshes while open (ms).</summary>
        public const int RefreshIntervalMs = 1000;

        /// <summary>Gap kept to the HUD elements around the panel (px).</summary>
        public const float Gap = 8f;

        public const float MaxWidth = 560f;

        private static readonly FinancePeriod[] Periods = { FinancePeriod.Today, FinancePeriod.ThisMonth, FinancePeriod.Season };
        private static readonly string[] TabNames = { "finance-tab-today", "finance-tab-month", "finance-tab-season" };

        private readonly Func<GameSession> _session;
        private readonly VisualElement _hud;
        private readonly Button[] _tabs = new Button[3];
        private readonly Dictionary<FinanceCategory, Label> _amounts = new Dictionary<FinanceCategory, Label>();
        private readonly List<(StructureRef Ref, Button Button)> _structureRows = new List<(StructureRef, Button)>();
        private GameSession _open;
        private bool _dirty;
        private bool _scheduled;
        private double _lastRefresh = double.MinValue;

        /// <param name="root">The HUD document root.</param>
        /// <param name="session">The running game.</param>
        public FinancePanel(VisualElement root, Func<GameSession> session)
        {
            _hud = root;
            _session = session;
            Container = root.Q(InstanceName);
            Frame = Container.Q("finance-frame");
            Panel = Container.Q("finance-panel");
            CloseButton = Container.Q<Button>("finance-close");
            Body = Container.Q<ScrollView>("finance-body");
            IncomeLabel = Container.Q<Label>("finance-income");
            ExpensesLabel = Container.Q<Label>("finance-expenses");
            ResultLabel = Container.Q<Label>("finance-result");
            Rows = Container.Q("finance-rows");
            BalanceCaption = Container.Q<Label>("finance-balance-caption");
            ResultCaption = Container.Q<Label>("finance-result-caption");
            SortButton = Container.Q<Button>("finance-sort");
            StructuresNote = Container.Q<Label>("finance-structures-note");
            Structures = Container.Q("finance-structures");
            Balance = new BalanceChart();
            Container.Q("finance-balance-host").Add(Balance);
            Result = new ResultChart();
            Container.Q("finance-result-host").Add(Result);
            Balance.SelectionChanged += text => BalanceCaption.text = text;
            Result.SelectionChanged += text => ResultCaption.text = text;

            var tabs = Container.Q("finance-tabs");
            for (var i = 0; i < Periods.Length; i++)
            {
                var period = Periods[i];
                _tabs[i] = new Button(() => SelectPeriod(period)) { name = TabNames[i], text = FinanceFormat.PeriodName(period) };
                _tabs[i].AddToClassList("mogul-button");
                _tabs[i].AddToClassList("finance__tab");
                tabs.Add(_tabs[i]);
            }

            // The Bank button next to the period tabs (finance-panel "Bank button"): an icon and its label, 44 x 44 at least.
            BankButton = new Button(ChooseBank) { name = "finance-bank" };
            BankButton.AddToClassList("mogul-button");
            BankButton.AddToClassList("finance__bank");
            BankIcon = new VisualElement { name = "finance-bank-icon", pickingMode = PickingMode.Ignore };
            BankIcon.AddToClassList("hud-icon");
            BankIcon.AddToClassList(BankIconClass);
            var bankLabel = new Label(BankText) { pickingMode = PickingMode.Ignore };
            bankLabel.AddToClassList("finance__bank-label");
            BankButton.Add(BankIcon);
            BankButton.Add(bankLabel);
            tabs.Add(BankButton);

            CloseButton.clicked += Close;
            SortButton.clicked += FlipSort;
            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Panel.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Container.RegisterCallback<PointerDownEvent>(OnPointerDown); // a tap outside the frame closes
            Container.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            Container.style.display = DisplayStyle.None;
            UpdateTabs();
            UpdateSortButton();
        }

        public VisualElement Container { get; }

        public VisualElement Frame { get; }

        public VisualElement Panel { get; }

        public Button CloseButton { get; }

        public ScrollView Body { get; }

        public Label IncomeLabel { get; }

        public Label ExpensesLabel { get; }

        public Label ResultLabel { get; }

        public VisualElement Rows { get; }

        public BalanceChart Balance { get; }

        public ResultChart Result { get; }

        public Label BalanceCaption { get; }

        public Label ResultCaption { get; }

        public Button SortButton { get; }

        public Label StructuresNote { get; }

        public VisualElement Structures { get; }

        public bool IsOpen { get; private set; }

        /// <summary>The Bank button next to the tabs: closes this panel and opens the Bank panel.</summary>
        public Button BankButton { get; }

        /// <summary>The Bank button's icon: the warning icon while overdrawn, under a bankruptcy warning or in administration.</summary>
        public VisualElement BankIcon { get; }

        /// <summary>Whether the Bank button carries the warning icon.</summary>
        public bool BankMarked => BankIcon.ClassListContains(BankWarningIconClass);

        /// <summary>Opens the Bank panel; the Game scene sets it.</summary>
        public Action OpenBank { get; set; }

        /// <summary>The Financing group of the selected period, or null when it is hidden (no loan money moved).</summary>
        public VisualElement FinancingGroup { get; private set; }

        /// <summary>The period shown.</summary>
        public FinancePeriod SelectedPeriod { get; private set; } = FinancePeriod.Today;

        /// <summary>Whether the structure list reads worst first (the default is best first).</summary>
        public bool WorstFirst { get; private set; }

        /// <summary>Times the content was refreshed (for tests: live updates).</summary>
        public int Refreshes { get; private set; }

        /// <summary>Called after a structure row was chosen, after the selection and the camera move (tests).</summary>
        public event Action<StructureRef> StructureChosen;

        public event Action Opened;

        public event Action Closed;

        public Button Tab(FinancePeriod period) => _tabs[Array.IndexOf(Periods, period)];

        /// <summary>The amount text of a category row, or null when the row is hidden (nothing booked in the period).</summary>
        public string AmountText(FinanceCategory category) => _amounts.TryGetValue(category, out var l) ? l.text : null;

        /// <summary>The categories with a row, income first.</summary>
        public IReadOnlyList<FinanceCategory> VisibleCategories
        {
            get
            {
                var list = new List<FinanceCategory>();
                foreach (var c in FinanceCategories.All)
                {
                    if (_amounts.ContainsKey(c))
                    {
                        list.Add(c);
                    }
                }

                return list;
            }
        }

        /// <summary>The structures listed, in the order shown.</summary>
        public IReadOnlyList<StructureRef> StructureOrder
        {
            get
            {
                var list = new List<StructureRef>();
                foreach (var (r, _) in _structureRows)
                {
                    list.Add(r);
                }

                return list;
            }
        }

        /// <summary>The row button of a listed structure, or null.</summary>
        public Button StructureRow(StructureRef structure)
        {
            foreach (var (r, b) in _structureRows)
            {
                if (r.Equals(structure))
                {
                    return b;
                }
            }

            return null;
        }

        public void Open()
        {
            var session = _session();
            if (IsOpen || session == null)
            {
                return;
            }

            IsOpen = true;
            _open = session;
            SelectedPeriod = FinancePeriod.Today;
            _open.Ledger.Booked += OnBooked;
            _open.Finance.DayChanged += OnDayChanged;
            Balance.Blur();
            BalanceCaption.text = BalanceHint;
            ResultCaption.text = ResultHint;
            UpdateTabs();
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
            if (_open != null)
            {
                _open.Ledger.Booked -= OnBooked;
                _open.Finance.DayChanged -= OnDayChanged;
                _open = null;
            }

            _dirty = false;
            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        /// <summary>Shows <paramref name="period"/>: the summary, the category rows and the structure list switch to it.</summary>
        public void SelectPeriod(FinancePeriod period)
        {
            SelectedPeriod = period;
            UpdateTabs();
            Refresh();
        }

        /// <summary>The Bank button: this panel closes, then the Bank panel opens (one top popup at a time).</summary>
        public void ChooseBank()
        {
            Close();
            OpenBank?.Invoke();
        }

        /// <summary>Flips the structure list between best first and worst first.</summary>
        public void FlipSort()
        {
            WorstFirst = !WorstFirst;
            UpdateSortButton();
            RefreshStructures();
        }

        /// <summary>Shows the latest figures (the periods, both charts and the structure list).</summary>
        public void Refresh()
        {
            var session = _open ?? _session();
            if (session == null)
            {
                return;
            }

            Refreshes++;
            _dirty = false;
            _lastRefresh = Time.realtimeSinceStartupAsDouble;
            var finance = session.Finance;
            var totals = finance.Totals(SelectedPeriod);
            IncomeLabel.text = "Income " + HudFormat.Taler(totals.Income);
            ExpensesLabel.text = "Expenses " + HudFormat.Taler(totals.Expenses);
            ResultLabel.text = FinanceFormat.Result(totals.Result);
            RefreshRows(totals);
            var inDebt = session.BalanceTaler < 0 || session.Bank.Status != Mogul.Simulation.Economy.Banking.DebtStatus.Normal;
            BankIcon.EnableInClassList(BankWarningIconClass, inDebt);
            BankIcon.EnableInClassList(BankIconClass, !inDebt);

            Balance.SetData(finance.ClosingBalances, finance.DayOfSeason, session.BalanceTaler, new DateTime(finance.SeasonStartYear, 11, 1));
            var results = new long[12];
            for (var i = 0; i < 12; i++)
            {
                results[i] = finance.MonthIncome[i] - finance.MonthExpenses[i];
            }

            Result.SetData(results, FinanceRecords.MonthIndexOf(finance.Date));
            if (string.IsNullOrEmpty(Balance.CaptionText))
            {
                BalanceCaption.text = BalanceHint;
            }

            if (string.IsNullOrEmpty(Result.CaptionText))
            {
                ResultCaption.text = ResultHint;
            }

            RefreshStructures();
        }

        /// <summary>Runs a refresh that was waiting for the next second (tests call it instead of waiting).</summary>
        public void FlushPending()
        {
            _scheduled = false;
            if (IsOpen && _dirty)
            {
                Refresh();
            }
        }

        /// <summary>
        /// Keeps the panel left-anchored below the top HUD row, above the bottom bar, the Main menu button and the debug
        /// toggles, and left of the camera controls, at any window shape and UI scale.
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
                right = Mathf.Min(right, debug.worldBound.xMin - Gap);
            }

            Frame.style.top = top - area.yMin;
            Frame.style.bottom = area.yMax - bottom;
            Frame.style.left = 24f;
            Frame.style.width = Mathf.Max(0f, Mathf.Min(MaxWidth, right - area.xMin - 24f));
        }

        /// <summary>Closes the panel, selects the structure so its details panel opens, and moves the camera to it like Show me.</summary>
        public void ChooseStructure(StructureRef structure)
        {
            var session = _open ?? _session();
            Close();
            if (TrySelectionKind(structure.Kind, out var kind))
            {
                WorldSelectionHub.Select(new SelectionTarget(kind, structure.Id));
            }

            var position = session == null ? null : PositionOf(session, structure);
            if (position.HasValue)
            {
                CameraControls.Current?.FocusOn(position.Value);
            }

            StructureChosen?.Invoke(structure);
        }

        /// <summary>The structure's place on the map: a lift's middle, a building's centre; null when unknown.</summary>
        public static float2? PositionOf(GameSession session, StructureRef s)
        {
            switch (s.Kind)
            {
                case StructureKind.Lift:
                    var lift = session.Maintenance.ConditionOf(s.Id)?.Lift;
                    return lift == null ? (float2?)null : (lift.Base + lift.Top) * 0.5f;
                case StructureKind.Apartment:
                    return session.Apartments.Find(s.Id)?.Centre;
                case StructureKind.Hotel:
                    return session.Hotels.Find(s.Id)?.Position;
                case StructureKind.Lodging:
                    return session.Lodging.Find(s.Id)?.Centre;
                case StructureKind.Retail:
                    return session.Retail.Find(s.Id)?.Centre;
                case StructureKind.Amenity:
                    return session.Amenities.Find(s.Id)?.Centre;
                case StructureKind.ParkingLot:
                    return session.ParkingLots.Find(s.Id)?.Centre;
                default:
                    return null;
            }
        }

        private static bool TrySelectionKind(StructureKind kind, out SelectionKind selection)
        {
            switch (kind)
            {
                case StructureKind.Lift: selection = SelectionKind.Lift; return true;
                case StructureKind.Apartment: selection = SelectionKind.Apartment; return true;
                case StructureKind.Hotel: selection = SelectionKind.Hotel; return true;
                case StructureKind.Venue: selection = SelectionKind.Venue; return true;
                case StructureKind.ServiceBuilding: selection = SelectionKind.ServiceBuilding; return true;
                case StructureKind.Retail: selection = SelectionKind.Retail; return true;
                case StructureKind.Amenity: selection = SelectionKind.Amenity; return true;
                case StructureKind.Lodging: selection = SelectionKind.Lodging; return true;
                case StructureKind.SkiSchool: selection = SelectionKind.SkiSchool; return true;
                case StructureKind.ParkingLot: selection = SelectionKind.ParkingLot; return true;
                case StructureKind.Slope: selection = SelectionKind.Slope; return true;
                default: selection = default; return false;
            }
        }

        private void RefreshRows(PeriodTotals totals)
        {
            Rows.Clear();
            _amounts.Clear();
            AddRows(totals, true);
            AddRows(totals, false);
            AddFinancing(totals);
            if (_amounts.Count == 0)
            {
                var none = new Label(NothingYetText) { pickingMode = PickingMode.Ignore };
                none.AddToClassList("body");
                Rows.Add(none);
            }
        }

        /// <summary>The Financing group below the expenses (finance-panel "Financing rows"), hidden when both rows are zero.</summary>
        private void AddFinancing(PeriodTotals totals)
        {
            FinancingGroup = null;
            if (totals.Of(FinanceCategory.LoanReceived) == 0 && totals.Of(FinanceCategory.LoanRepaid) == 0)
            {
                return;
            }

            FinancingGroup = new VisualElement { name = "finance-financing", pickingMode = PickingMode.Ignore };
            var h = new Label(FinancingHeading) { pickingMode = PickingMode.Ignore };
            h.AddToClassList("caption");
            h.AddToClassList("finance__row-heading");
            FinancingGroup.Add(h);
            foreach (var category in new[] { FinanceCategory.LoanReceived, FinanceCategory.LoanRepaid })
            {
                var row = new VisualElement { name = "finance-row-" + category.ToString().ToLowerInvariant(), pickingMode = PickingMode.Ignore };
                row.AddToClassList("finance__row");
                var name = new Label(FinanceCategories.DisplayName(category)) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("body");
                name.AddToClassList("finance__row-name");
                var value = new Label(HudFormat.Taler(totals.Of(category))) { pickingMode = PickingMode.Ignore };
                value.AddToClassList("body");
                value.AddToClassList("finance__row-amount");
                row.Add(name);
                row.Add(value);
                FinancingGroup.Add(row);
                _amounts[category] = value;
            }

            var note = new Label(FinancingCaption) { name = "finance-financing-caption", pickingMode = PickingMode.Ignore };
            note.AddToClassList("caption");
            note.AddToClassList("finance__note");
            FinancingGroup.Add(note);
            Rows.Add(FinancingGroup);
        }

        private void AddRows(PeriodTotals totals, bool income)
        {
            var heading = false;
            foreach (var category in FinanceCategories.All)
            {
                var amount = totals.Of(category);
                if (FinanceCategories.KindOf(category) != (income ? FinanceCategoryKind.Income : FinanceCategoryKind.Expense) || amount == 0)
                {
                    continue;
                }

                if (!heading)
                {
                    var h = new Label(income ? "Income" : "Expenses") { pickingMode = PickingMode.Ignore };
                    h.AddToClassList("caption");
                    h.AddToClassList("finance__row-heading");
                    Rows.Add(h);
                    heading = true;
                }

                var row = new VisualElement { name = "finance-row-" + category.ToString().ToLowerInvariant(), pickingMode = PickingMode.Ignore };
                row.AddToClassList("finance__row");
                var name = new Label(FinanceCategories.DisplayName(category)) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("body");
                name.AddToClassList("finance__row-name");
                var value = new Label(HudFormat.Taler(amount)) { pickingMode = PickingMode.Ignore };
                value.AddToClassList("body");
                value.AddToClassList("finance__row-amount");
                row.Add(name);
                row.Add(value);
                Rows.Add(row);
                _amounts[category] = value;
            }
        }

        private void RefreshStructures()
        {
            var session = _open ?? _session();
            Structures.Clear();
            _structureRows.Clear();
            if (session == null)
            {
                return;
            }

            var items = new List<KeyValuePair<StructureRef, StructureTotals>>();
            foreach (var pair in session.Finance.Totals(SelectedPeriod).Structures)
            {
                var t = pair.Value;
                if (t.Income != 0 || t.RunningCosts != 0 || t.BuildCost != 0)
                {
                    items.Add(pair);
                }
            }

            items.Sort((a, b) =>
            {
                var c = b.Value.Profit.CompareTo(a.Value.Profit); // best first, ties by kind and id
                return c != 0 ? c : a.Key.CompareTo(b.Key);
            });
            if (WorstFirst)
            {
                items.Reverse();
            }

            var query = new StructureFactsQuery(session);
            foreach (var pair in items)
            {
                var facts = query.For(pair.Key);
                var title = facts == null ? pair.Key.ToString() : facts.Name + (facts.TypeName != null && facts.TypeName != facts.Name ? " · " + facts.TypeName : string.Empty);
                var structure = pair.Key;
                var button = new Button(() => ChooseStructure(structure))
                {
                    name = "finance-structure-" + structure.Kind.ToString().ToLowerInvariant() + "-" + structure.Id,
                };
                button.AddToClassList("finance__structure");
                var name = new Label(title) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("body");
                name.AddToClassList("finance__structure-name");
                var t = pair.Value;
                var figures = new Label(
                    "Income " + HudFormat.Taler(t.Income) + " · Costs " + HudFormat.Taler(t.RunningCosts) + " · "
                    + FinanceFormat.Result(t.Profit) + " · Built for " + HudFormat.Taler(t.BuildCost))
                { pickingMode = PickingMode.Ignore };
                figures.AddToClassList("caption");
                figures.AddToClassList("finance__structure-figures");
                button.Add(name);
                button.Add(figures);
                Structures.Add(button);
                _structureRows.Add((structure, button));
            }
        }

        private void UpdateTabs()
        {
            for (var i = 0; i < _tabs.Length; i++)
            {
                _tabs[i].EnableInClassList(TabSelectedClass, Periods[i] == SelectedPeriod);
            }
        }

        private void UpdateSortButton() => SortButton.text = WorstFirst ? WorstFirstText : BestFirstText;

        private void OnBooked(FinanceBooking booking) => MarkDirty();

        private void OnDayChanged() => MarkDirty();

        /// <summary>Notes that the figures changed; they are shown at most once per real second.</summary>
        private void MarkDirty()
        {
            _dirty = true;
            if (_scheduled || !IsOpen)
            {
                return;
            }

            _scheduled = true;
            var wait = RefreshIntervalMs - (long)((Time.realtimeSinceStartupAsDouble - _lastRefresh) * 1000d);
            Container.schedule.Execute(FlushPending).StartingIn(Math.Max(0L, wait));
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
