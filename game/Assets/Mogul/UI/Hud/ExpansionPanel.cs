using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>The panel an expanded requirement row's action button opens.</summary>
    public enum RequirementAction
    {
        None,
        BuildMenu,
        Statistics,
    }

    /// <summary>
    /// The Expansion panel (expansion-panel spec, game-play-area-unlocks design §8): the next area's name, size and height
    /// range, a requirement checklist with live progress and expandable help, the price, the balance and Buy land with an
    /// inline Confirm / Cancel step. Opened from the Land entry of the Resort menu and from the map's lock marker.
    /// Anchored to the right edge and not modal, so the map stays visible. Escape cancels the confirm step, then closes.
    /// </summary>
    public sealed class ExpansionPanel
    {
        public const string OpenBuildMenuText = "Open Build menu";
        public const string OpenStatisticsText = "Open Statistics";
        public const string EntryId = "land";
        public const string EntryLabel = "Land";
        public const string IconClass = "hud-icon--resort";
        public const string ReadyText = "Ready";
        public const string AllOpenText = "The whole mountain is open.";

        /// <summary>The note in a Sandbox game (sandbox-mode "Everything available and unlocked"): every area is owned.</summary>
        public const string SandboxText = "Sandbox: every area is owned, the whole mountain is open.";
        public const string StillNeededPrefix = "Still needed: ";
        public const string RowClass = "expansion__row";
        public const string MetClass = "expansion__row--met";
        public const string UnmetClass = "expansion__row--unmet";
        public const string RowHeaderClass = "expansion__row-header";
        public const string ExpandedClass = "expansion__row--expanded";

        private const float HeightGridM = 32f;

        private readonly Func<GameSession> _session;
        private readonly List<Row> _rows = new List<Row>();
        private readonly Dictionary<string, (float Min, float Max)> _heights = new Dictionary<string, (float, float)>();
        private GameSession _watched;
        private int _expanded = -1;

        public ExpansionPanel(VisualElement root, Func<GameSession> session)
        {
            _session = session;
            Container = root.Q("expansion-instance");
            Panel = root.Q("expansion-panel");
            Frame = root.Q("expansion-frame");
            Body = root.Q<ScrollView>("expansion-body");
            AreaLabel = root.Q<Label>("expansion-area");
            FactsLabel = root.Q<Label>("expansion-facts");
            AllOpenLabel = root.Q<Label>("expansion-all-open");
            Rows = root.Q("expansion-rows");
            PriceLabel = root.Q<Label>("expansion-price");
            BalanceLabel = root.Q<Label>("expansion-balance");
            ReasonLabel = root.Q<Label>("expansion-reason");
            Actions = root.Q("expansion-actions");
            BuyButton = root.Q<Button>("expansion-buy");
            ShowButton = root.Q<Button>("expansion-show");
            CloseButton = root.Q<Button>("expansion-close");
            ConfirmRow = root.Q("expansion-confirm");
            ConfirmText = root.Q<Label>("expansion-confirm-text");
            ConfirmButton = root.Q<Button>("expansion-confirm-buy");
            CancelButton = root.Q<Button>("expansion-cancel");

            BuyButton.clicked += AskConfirm;
            ConfirmButton.clicked += () => Confirm();
            CancelButton.clicked += CancelConfirm;
            CloseButton.clicked += Close;
            ShowButton.clicked += () =>
            {
                if (ShownAreaId != null)
                {
                    ShowOnMapRequested?.Invoke(ShownAreaId);
                }
            };
            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            root.Q("expansion-frame")?.RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
            Container.style.display = DisplayStyle.None;
            // Today's skier count changes on every first ride, which raises no event: poll it once a second (design §5).
            Panel.schedule.Execute(PollContext).Every(1000);
        }

        public VisualElement Container { get; }

        public VisualElement Panel { get; }

        /// <summary>The panel's outer frame (its on-screen bounds).</summary>
        public VisualElement Frame { get; }

        /// <summary>The scrolling body: rows, price, reason and buttons.</summary>
        public ScrollView Body { get; }

        public Label AreaLabel { get; }

        public Label FactsLabel { get; }

        public Label AllOpenLabel { get; }

        public VisualElement Rows { get; }

        public Label PriceLabel { get; }

        public Label BalanceLabel { get; }

        /// <summary>Why Buy land is disabled ("Tl 50,000 missing"), empty when it is enabled.</summary>
        public Label ReasonLabel { get; }

        public VisualElement Actions { get; }

        public Button BuyButton { get; }

        public Button ShowButton { get; }

        public Button CloseButton { get; }

        public VisualElement ConfirmRow { get; }

        public Label ConfirmText { get; }

        public Button ConfirmButton { get; }

        public Button CancelButton { get; }

        public bool IsOpen { get; private set; }

        public bool IsConfirming { get; private set; }

        /// <summary>The area the panel shows (and passes to the purchase), or null when everything is open.</summary>
        public string ShownAreaId { get; private set; }

        /// <summary>Told when the panel opens and closes (the dashed outline follows it).</summary>
        public event Action<bool> OpenChanged;

        /// <summary>Show on map was pressed for the area.</summary>
        public event Action<string> ShowOnMapRequested;

        /// <summary>A purchase revealed the area (the fly-over starts).</summary>
        public event Action<string> Bought;

        /// <summary>The requirement row for index <paramref name="i"/>: its "current / target" label.</summary>
        public Label RowValue(int i) => _rows[i].Value;

        public VisualElement RowElement(int i) => _rows[i].Element;

        /// <summary>The row's goal sentence, e.g. "Build 2 lifts (tow, chair or detachable)".</summary>
        public Label RowGoal(int i) => _rows[i].Label;

        /// <summary>The row's pickable header (the tap target that expands it).</summary>
        public VisualElement RowHeader(int i) => _rows[i].Header;

        /// <summary>The row's hint block (hint text and action button), hidden while the row is collapsed.</summary>
        public VisualElement RowHintBlock(int i) => _rows[i].HintBlock;

        /// <summary>The row's hint text.</summary>
        public Label RowHint(int i) => _rows[i].Hint;

        /// <summary>The row's context line ("Today: 87", "Trend: rising"); empty for other kinds.</summary>
        public Label RowContext(int i) => _rows[i].Context;

        public int RowCount => _rows.Count;

        /// <summary>The index of the expanded row, or -1 when every row is collapsed.</summary>
        public int ExpandedRow => _expanded;

        /// <summary>Expands row <paramref name="i"/> (collapsing any other), or collapses it when it is the expanded one.</summary>
        public void ToggleRow(int i)
        {
            if (i < 0 || i >= _rows.Count)
            {
                return;
            }

            _expanded = _expanded == i ? -1 : i;
            ApplyExpansion();
        }

        /// <summary>The row's action button (Open Build menu / Open Statistics), hidden for research requirements.</summary>
        public Button RowAction(int i) => _rows[i].ActionButton;

        /// <summary>Open Build menu was pressed on a lift, slope or building row: the category that fits, if any.</summary>
        public event Action<Mogul.UI.Build.BuildCategory?> OpenBuildMenuRequested;

        /// <summary>Open Statistics was pressed on a daily skiers (Visitors tab) or reputation (Satisfaction tab) row.</summary>
        public event Action<StatisticsTab> OpenStatisticsRequested;

        /// <summary>Which panel a requirement's action button opens (design §3).</summary>
        public static RequirementAction ActionOf(AreaRequirement requirement)
        {
            switch (requirement?.Kind)
            {
                case RequirementKind.Lifts:
                case RequirementKind.Slopes:
                case RequirementKind.Buildings:
                    return RequirementAction.BuildMenu;
                case RequirementKind.DailySkiers:
                case RequirementKind.Reputation:
                    return RequirementAction.Statistics;
                default:
                    return RequirementAction.None;
            }
        }

        /// <summary>The Build menu category of a lift, slope or building requirement; null when none fits.</summary>
        public static Mogul.UI.Build.BuildCategory? BuildCategoryOf(AreaRequirement requirement)
        {
            switch (requirement?.Kind)
            {
                case RequirementKind.Lifts:
                    return Mogul.UI.Build.BuildCategory.Lifts;
                case RequirementKind.Slopes:
                    return Mogul.UI.Build.BuildCategory.Slopes;
                case RequirementKind.Buildings:
                    if (Mogul.Simulation.Services.ServiceBuildingCatalogue.TryGet(requirement.Filter, out _))
                    {
                        return Mogul.UI.Build.BuildCategory.Services;
                    }

                    if (requirement.Filter != null && Mogul.Simulation.Services.FoodAndDrink.VenueCatalogue.TryGet(requirement.Filter, out _))
                    {
                        return Mogul.UI.Build.BuildCategory.FoodAndDrink;
                    }

                    return null;
                default:
                    return null;
            }
        }

        /// <summary>The Statistics tab of a daily skiers (Visitors) or reputation (Satisfaction) requirement.</summary>
        public static StatisticsTab StatisticsTabOf(AreaRequirement requirement) =>
            requirement?.Kind == RequirementKind.Reputation ? StatisticsTab.Satisfaction : StatisticsTab.Visitors;

        private void RunAction(AreaRequirement requirement)
        {
            switch (ActionOf(requirement))
            {
                case RequirementAction.BuildMenu:
                    OpenBuildMenuRequested?.Invoke(BuildCategoryOf(requirement));
                    break;
                case RequirementAction.Statistics:
                    OpenStatisticsRequested?.Invoke(StatisticsTabOf(requirement));
                    break;
            }
        }

        /// <summary>"Today: 87".</summary>
        public static string TodayText(int today) => "Today: " + today.ToString("N0", CultureInfo.GetCultureInfo("en-GB"));

        /// <summary>"Trend: rising" / "Trend: steady" / "Trend: falling".</summary>
        public static string TrendText(Mogul.Simulation.Economy.ResortValue.ReputationTrend trend) =>
            "Trend: " + trend.ToString().ToLowerInvariant();

        /// <summary>
        /// The context lines (design §2, §5): today's different lift riders on the daily skiers row and the reputation
        /// trend on the reputation row. Called on every refresh and polled once a second while the panel is open,
        /// because a first ride of the day raises no progress event.
        /// </summary>
        private void UpdateContext(GameSession session)
        {
            foreach (var row in _rows)
            {
                var text = string.Empty;
                switch (row.Requirement?.Kind)
                {
                    case RequirementKind.DailySkiers:
                        text = session.DailySkiers != null ? TodayText(session.DailySkiers.TodayCount) : string.Empty;
                        break;
                    case RequirementKind.Reputation:
                        text = session.ResortValue?.Reputation != null ? TrendText(session.ResortValue.Reputation.Trend) : string.Empty;
                        break;
                }

                if (row.Context.text != text)
                {
                    row.Context.text = text;
                }
            }
        }

        private void PollContext()
        {
            var session = _session();
            if (IsOpen && session != null && ShownAreaId != null)
            {
                UpdateContext(session);
            }
        }

        private void ApplyExpansion()
        {
            for (var i = 0; i < _rows.Count; i++)
            {
                var open = i == _expanded;
                _rows[i].Element.EnableInClassList(ExpandedClass, open);
                _rows[i].HintBlock.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>"Tl 50,000 missing".</summary>
        public static string MissingText(long missing) => HudFormat.Taler(missing) + " missing";

        /// <summary>
        /// "Still needed: 1 more slope, 110 more daily skiers, reputation +9": the missing phrase of every unmet
        /// requirement, in requirement order (design §4).
        /// </summary>
        public static string StillNeededText(IEnumerable<RequirementProgress> progress)
        {
            var missing = new List<string>();
            foreach (var p in progress)
            {
                var phrase = p.Missing;
                if (phrase != null)
                {
                    missing.Add(phrase);
                }
            }

            return StillNeededPrefix + string.Join(", ", missing);
        }

        public static string ConfirmPrompt(string areaName, long price) => $"Buy {areaName} for {HudFormat.Taler(price)}?";

        /// <summary>"120 ha · 1,400–1,950 m".</summary>
        public static string FactsText(float areaM2, float? minHeight, float? maxHeight)
        {
            var culture = CultureInfo.GetCultureInfo("en-GB");
            var text = Mathf.RoundToInt(areaM2 / 10_000f).ToString("N0", culture) + " ha";
            if (minHeight.HasValue && maxHeight.HasValue)
            {
                text += " · " + Mathf.RoundToInt(minHeight.Value).ToString("N0", culture) + "–" + Mathf.RoundToInt(maxHeight.Value).ToString("N0", culture) + " m";
            }

            return text;
        }

        public void Open()
        {
            var session = _session();
            if (session == null)
            {
                return;
            }

            if (!IsOpen)
            {
                IsOpen = true;
                _expanded = -1;
                Watch(session);
                Container.RemoveFromClassList("hud--hidden");
                Container.style.display = DisplayStyle.Flex;
                OpenChanged?.Invoke(true);
            }

            IsConfirming = false;
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            IsConfirming = false;
            Watch(null);
            Container.style.display = DisplayStyle.None;
            OpenChanged?.Invoke(false);
        }

        /// <summary>Shows the session's current offer and progress.</summary>
        public void Refresh()
        {
            var session = _session();
            if (!IsOpen || session == null)
            {
                return;
            }

            var unlocks = session.Unlocks;
            var offer = unlocks.Offer;
            var area = offer != null ? session.PlayArea?.Definition.Get(offer.AreaId) : null;
            ShownAreaId = area?.Id;
            var any = area != null;
            Show(AllOpenLabel, !any);
            AllOpenLabel.text = session.IsSandbox ? SandboxText : AllOpenText;
            Show(FactsLabel, any);
            Show(Rows, any);
            Show(PriceLabel.parent, any);
            Show(Actions, any && !IsConfirming);
            Show(ConfirmRow, any && IsConfirming);
            Show(ReasonLabel, false);
            if (!any)
            {
                AreaLabel.text = "Land";
                IsConfirming = false;
                return;
            }

            AreaLabel.text = area.Name;
            var heights = HeightsOf(session, area);
            FactsLabel.text = FactsText(area.Area, heights?.Min, heights?.Max);
            PriceLabel.text = HudFormat.Taler(session.LandPriceTaler(offer)); // × the game's construction prices
            BalanceLabel.text = "Balance " + HudFormat.Taler(session.BalanceTaler);
            ConfirmText.text = ConfirmPrompt(area.Name, session.LandPriceTaler(offer));

            var progress = unlocks.Progress();
            if (_rows.Count != progress.Count)
            {
                _expanded = -1;
            }

            while (_rows.Count < progress.Count)
            {
                var row = new Row();
                var index = _rows.Count;
                // A tap or click toggles the row (ClickEvent fires only without a drag, so the body still scrolls), as
                // does Submit; nothing reacts to hover.
                row.Header.RegisterCallback<ClickEvent>(_ => ToggleRow(index));
                row.Header.RegisterCallback<NavigationSubmitEvent>(evt =>
                {
                    evt.StopPropagation();
                    ToggleRow(index);
                });
                row.ActionButton.clicked += () => RunAction(row.Requirement);
                _rows.Add(row);
                Rows.Add(row.Element);
            }

            while (_rows.Count > progress.Count)
            {
                Rows.Remove(_rows[_rows.Count - 1].Element);
                _rows.RemoveAt(_rows.Count - 1);
            }

            var allMet = true;
            for (var i = 0; i < progress.Count; i++)
            {
                _rows[i].Set(progress[i]);
                allMet &= progress[i].IsMet;
            }

            ApplyExpansion();
            UpdateContext(session);

            var reason = !allMet ? StillNeededText(progress)
                : session.SpendableTaler < session.LandPriceTaler(offer) ? MissingText(session.LandPriceTaler(offer) - Math.Max(0L, session.BalanceTaler))
                : null;
            BuyButton.SetEnabled(reason == null);
            ConfirmButton.SetEnabled(reason == null);
            ReasonLabel.text = reason ?? string.Empty;
            Show(ReasonLabel, reason != null);
        }

        /// <summary>Buy land: shows the inline Confirm / Cancel step.</summary>
        public void AskConfirm()
        {
            if (!IsOpen || ShownAreaId == null || !BuyButton.enabledSelf)
            {
                return;
            }

            IsConfirming = true;
            Refresh();
            ConfirmButton.Focus();
        }

        /// <summary>Confirm: buys the area the panel showed (nothing when it is no longer on offer).</summary>
        public AreaPurchaseResult Confirm()
        {
            var session = _session();
            if (!IsOpen || !IsConfirming || session == null)
            {
                return AreaPurchaseResult.NotOnOffer;
            }

            var area = ShownAreaId;
            var result = session.BuyNextArea(area);
            IsConfirming = false;
            Refresh();
            if (result == AreaPurchaseResult.Ok)
            {
                Bought?.Invoke(area);
            }

            return result;
        }

        public void CancelConfirm()
        {
            IsConfirming = false;
            Refresh();
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            evt.StopPropagation();
            if (IsConfirming)
            {
                CancelConfirm();
            }
            else
            {
                Close();
            }
        }

        private void Watch(GameSession session)
        {
            if (_watched != null)
            {
                _watched.Unlocks.ProgressChanged -= Refresh;
                _watched.Ledger.BalanceChanged -= OnBalance;
            }

            _watched = session;
            if (_watched != null)
            {
                _watched.Unlocks.ProgressChanged += Refresh;
                _watched.Ledger.BalanceChanged += OnBalance;
            }
        }

        private void OnBalance(long _) => Refresh();

        /// <summary>The area's lowest and highest ground on a 32 m grid inside its outline, cached per area.</summary>
        private (float Min, float Max)? HeightsOf(GameSession session, AreaDefinition area)
        {
            if (session.Field == null)
            {
                return null;
            }

            if (_heights.TryGetValue(area.Id, out var cached))
            {
                return cached;
            }

            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            foreach (var p in area.Outline)
            {
                minX = Mathf.Min(minX, p.x);
                maxX = Mathf.Max(maxX, p.x);
                minZ = Mathf.Min(minZ, p.y);
                maxZ = Mathf.Max(maxZ, p.y);
            }

            float lo = float.MaxValue, hi = float.MinValue;
            for (var z = minZ + HeightGridM * 0.5f; z < maxZ; z += HeightGridM)
            {
                for (var x = minX + HeightGridM * 0.5f; x < maxX; x += HeightGridM)
                {
                    if (!area.Contains(new Unity.Mathematics.float2(x, z)))
                    {
                        continue;
                    }

                    var h = session.Field.AltitudeAt(x, z);
                    lo = Mathf.Min(lo, h);
                    hi = Mathf.Max(hi, h);
                }
            }

            if (lo > hi)
            {
                return null;
            }

            _heights[area.Id] = (lo, hi);
            return (lo, hi);
        }

        private static void Show(VisualElement element, bool visible)
        {
            if (element != null)
            {
                element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>
        /// One requirement row (game-ui-expansion-requirement-help design §2): a pickable header (at least 44 px high) with
        /// the goal sentence, "current / target", the met icon, an optional context line and the bar, then a hint block
        /// that is hidden until the row is expanded.
        /// </summary>
        private sealed class Row
        {
            public Row()
            {
                Element = new VisualElement();
                Element.AddToClassList(RowClass);
                Header = new VisualElement { focusable = true };
                Header.AddToClassList(RowHeaderClass);
                Label = new Label { pickingMode = PickingMode.Ignore };
                Label.AddToClassList("expansion__row-label");
                var line = new VisualElement { pickingMode = PickingMode.Ignore };
                line.AddToClassList("expansion__row-head");
                Context = new Label { pickingMode = PickingMode.Ignore };
                Context.AddToClassList("caption");
                Context.AddToClassList("expansion__row-context");
                Value = new Label { pickingMode = PickingMode.Ignore };
                Value.AddToClassList("expansion__row-value");
                Icon = new Label { pickingMode = PickingMode.Ignore };
                Icon.AddToClassList("expansion__row-icon");
                line.Add(Context);
                line.Add(Value);
                line.Add(Icon);
                var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                bar.AddToClassList("expansion__bar");
                Fill = new VisualElement { pickingMode = PickingMode.Ignore };
                Fill.AddToClassList("expansion__bar-fill");
                bar.Add(Fill);
                Header.Add(Label);
                Header.Add(line);
                Header.Add(bar);

                HintBlock = new VisualElement();
                HintBlock.AddToClassList("expansion__row-hint");
                Hint = new Label { pickingMode = PickingMode.Ignore };
                Hint.AddToClassList("caption");
                Hint.AddToClassList("expansion__row-hint-text");
                HintBlock.Add(Hint);
                ActionButton = new Button();
                ActionButton.AddToClassList("mogul-button");
                ActionButton.AddToClassList("expansion__row-action");
                HintBlock.Add(ActionButton);
                HintBlock.style.display = DisplayStyle.None;

                Element.Add(Header);
                Element.Add(HintBlock);
            }

            public VisualElement Element { get; }

            /// <summary>The pickable part of the row: a tap or click on it expands or collapses the row.</summary>
            public VisualElement Header { get; }

            public Label Label { get; }

            public Label Value { get; }

            public Label Icon { get; }

            /// <summary>"Today: 87" or "Trend: rising"; empty (and hidden) for other kinds.</summary>
            public Label Context { get; }

            public VisualElement Fill { get; }

            public VisualElement HintBlock { get; }

            public Label Hint { get; }

            /// <summary>Open Build menu / Open Statistics; hidden for research requirements.</summary>
            public Button ActionButton { get; }

            public AreaRequirement Requirement { get; private set; }

            public void Set(RequirementProgress progress)
            {
                Requirement = progress.Requirement;
                Label.text = progress.Requirement.Goal;
                Hint.text = progress.Requirement.Hint;
                var action = ActionOf(progress.Requirement);
                ActionButton.text = action == RequirementAction.BuildMenu ? OpenBuildMenuText
                    : action == RequirementAction.Statistics ? OpenStatisticsText
                    : string.Empty;
                ActionButton.style.display = action == RequirementAction.None ? DisplayStyle.None : DisplayStyle.Flex;
                Value.text = progress.Text;
                Icon.text = progress.IsMet ? "✓" : "○";
                Element.EnableInClassList(MetClass, progress.IsMet);
                Element.EnableInClassList(UnmetClass, !progress.IsMet);
                var share = progress.Target <= 0 ? 1f : Mathf.Clamp01((float)progress.Current / progress.Target);
                Fill.style.width = Length.Percent(share * 100f);
            }
        }
    }
}
