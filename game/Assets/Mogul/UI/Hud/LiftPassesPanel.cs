using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Lift passes panel (lift-pass-pricing spec, game-play-economy design §6, game-play-lift-pass-types-periods design
    /// §6), opened from the Resort menu: a modal over a scrim with a header, a scrollable body and a fixed Apply / Cancel
    /// footer. The body has the five passes (name, − button, price field, + button, then the price per day or the season
    /// pass's worth in day passes, today's price when the period changes it, and the passes sold today and this season)
    /// and the price periods (name, date ranges, demand preview, − button, percentage field, + button) with today's
    /// period. Edits of prices and percentages stay in the panel until Apply; Cancel and closing discard them. Every
    /// control works by tap alone; typing is optional. The fields are text fields, so the UI service's text-input guard
    /// suspends game shortcuts while one has focus. Enter applies, Escape cancels.
    /// </summary>
    public sealed class LiftPassesPanel
    {
        public const string EntryId = "lift-passes";
        public const string EntryLabel = "Lift passes";
        public const string IconClass = "hud-icon--ticket";

        private readonly Func<GameSession> _session;
        private readonly Dictionary<string, Row> _rows = new Dictionary<string, Row>();
        private readonly Dictionary<PricePeriod, PeriodRow> _periods = new Dictionary<PricePeriod, PeriodRow>();
        private readonly ParkingRow _parking;

        /// <param name="root">The HUD document root.</param>
        /// <param name="session">The running game.</param>
        public LiftPassesPanel(VisualElement root, Func<GameSession> session)
        {
            _session = session;
            Container = root.Q("lift-passes-instance");
            Scrim = root.Q("lift-passes-scrim");
            Panel = root.Q("lift-passes-panel");
            Scroll = root.Q<ScrollView>("lift-passes-scroll");
            Footer = root.Q("lift-passes-footer");
            TodayLabel = root.Q<Label>("lift-passes-today");
            ApplyButton = root.Q<Button>("lift-passes-apply");
            CancelButton = root.Q<Button>("lift-passes-cancel");
            Scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            var rows = root.Q("lift-passes-rows");
            foreach (var type in PassPrices.Types)
            {
                var row = new Row(type, this);
                _rows[type.Id] = row;
                rows.Add(row.Element);
            }

            var periods = root.Q("lift-passes-periods");
            foreach (var period in PricePeriods.PanelOrder)
            {
                var row = new PeriodRow(period, this);
                _periods[period] = row;
                periods.Add(row.Element);
            }

            ParkingHeading = root.Q("lift-passes-parking-heading");
            _parking = new ParkingRow(this);
            root.Q("lift-passes-parking")?.Add(_parking.Element);

            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Panel.RegisterCallback<NavigationSubmitEvent>(OnSubmit);
            ApplyButton.clicked += Apply;
            CancelButton.clicked += Cancel;
            Scrim.RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
            _hud = root;
            Scrim.RegisterCallback<GeometryChangedEvent>(_ => FitBelowTheTopArea());
            root.Q("hud-top-area")?.RegisterCallback<GeometryChangedEvent>(_ => FitBelowTheTopArea());
        }

        /// <summary>The gap between the HUD and the panel: the space-2 token (8 px).</summary>
        private const float Space2 = 8f;

        private readonly VisualElement _hud;

        /// <summary>The scrim's top padding from LiftPassesPanel.uss, read while no inline value overrides it.</summary>
        private float _ussTopPadding = float.NaN;

        /// <summary>
        /// The scrim's USS padding keeps the panel clear of a one-row top bar; when the top area or the notification line
        /// reaches lower (the top bar wraps onto a second row in narrow windows at large UI scales), the top padding grows
        /// to clear it by space-2, so the panel never lies over the HUD.
        /// </summary>
        private void FitBelowTheTopArea()
        {
            var scrim = Scrim.worldBound;
            if (float.IsNaN(scrim.height) || scrim.height <= 0f)
            {
                return;
            }

            if (Scrim.style.paddingTop.keyword == StyleKeyword.Null)
            {
                _ussTopPadding = Scrim.resolvedStyle.paddingTop;
            }

            var below = Mathf.Max(Bottom("hud-top-area"), Bottom("notification-line")) + Space2 - scrim.yMin;
            var top = !float.IsNaN(_ussTopPadding) && below > _ussTopPadding + 0.5f
                ? new StyleLength(Mathf.Ceil(below))
                : new StyleLength(StyleKeyword.Null);
            if (Scrim.style.paddingTop != top)
            {
                Scrim.style.paddingTop = top;
            }
        }

        private float Bottom(string name)
        {
            var e = _hud.Q(name);
            return e != null && e.worldBound.height > 0f && !float.IsNaN(e.worldBound.yMax) ? e.worldBound.yMax : float.MinValue;
        }

        public VisualElement Container { get; }

        public VisualElement Scrim { get; }

        public VisualElement Panel { get; }

        /// <summary>The scrollable body between the header and the Apply / Cancel footer.</summary>
        public ScrollView Scroll { get; }

        public VisualElement Footer { get; }

        /// <summary>"Today: Low period, until 31 January".</summary>
        public Label TodayLabel { get; }

        public Button ApplyButton { get; }

        public Button CancelButton { get; }


        /// <summary>The Parking heading (game-play-parking-lot-upgrade D5).</summary>
        public VisualElement ParkingHeading { get; }

        /// <summary>The parking fee row: label, −, field, + and the willingness hint.</summary>
        public VisualElement ParkingSection => _parking.Element;

        /// <summary>The parking fee shown (not applied until Apply).</summary>
        public int ParkingFeeDraft => _parking.Fee;

        public TextField ParkingFeeField => _parking.Field;

        public Button ParkingMinusButton => _parking.Minus;

        public Button ParkingPlusButton => _parking.Plus;

        /// <summary>"Visitors pay up to about Tl 6".</summary>
        public Label ParkingHintLabel => _parking.Hint;

        /// <summary>"Visitors pay up to about Tl <paramref name="taler"/>".</summary>
        public static string ParkingHintText(int taler) => "Visitors pay up to about " + HudFormat.Taler(taler);

        public const string ParkingFeeLabel = "Parking fee per car per day";

        /// <summary>Whether the parking fee row lies inside the visible part of the scroll view.</summary>
        public bool ParkingInView
        {
            get
            {
                var view = Scroll.contentViewport.worldBound;
                var row = _parking.Element.worldBound;
                return row.height > 0f && row.yMin >= view.yMin - 0.5f && row.yMax <= view.yMax + 0.5f;
            }
        }

        /// <summary>Opens the panel with its Parking section in view (a lot's Parking fee button, the Set parking fee action).</summary>
        public void OpenAtParking()
        {
            Open();
            if (!IsOpen)
            {
                return;
            }

            ScrollToParking();
            // The layout of a panel just shown is ready a frame later: scroll again then.
            Scroll.schedule.Execute(ScrollToParking);
            Scroll.schedule.Execute(ScrollToParking).ExecuteLater(50);
        }

        private void ScrollToParking()
        {
            if (IsOpen)
            {
                Scroll.ScrollTo(_parking.Element);
            }
        }
        public bool IsOpen { get; private set; }

        public event Action Closed;

        /// <summary>The price shown for pass <paramref name="id"/> (not applied until Apply).</summary>
        public int Draft(string id) => _rows[id].Price;

        public TextField PriceField(string id) => _rows[id].Field;

        public Button MinusButton(string id) => _rows[id].Minus;

        public Button PlusButton(string id) => _rows[id].Plus;

        /// <summary>The price per day, or for the season pass its worth in 1-day passes.</summary>
        public Label PerDayLabel(string id) => _rows[id].PerDay;

        /// <summary>"Today Tl 54" when today's period changes the price; empty and hidden otherwise.</summary>
        public Label TodayPriceLabel(string id) => _rows[id].TodayPrice;

        /// <summary>"Sold: 120 today · 30 this season".</summary>
        public Label SoldLabel(string id) => _rows[id].Sold;

        /// <summary>The percentage shown for <paramref name="period"/> (not applied until Apply).</summary>
        public int DraftPercent(PricePeriod period) => _periods[period].Percent;

        public TextField PercentField(PricePeriod period) => _periods[period].Field;

        public Button PercentMinusButton(PricePeriod period) => _periods[period].Minus;

        public Button PercentPlusButton(PricePeriod period) => _periods[period].Plus;

        public Label PeriodRangesLabel(PricePeriod period) => _periods[period].Ranges;

        public Label PeriodDemandLabel(PricePeriod period) => _periods[period].Demand;

        /// <summary>Every button of the panel: the − and + of each row, Apply and Cancel.</summary>
        public IEnumerable<Button> Buttons
        {
            get
            {
                foreach (var row in _rows.Values)
                {
                    yield return row.Minus;
                    yield return row.Plus;
                }

                foreach (var row in _periods.Values)
                {
                    yield return row.Minus;
                    yield return row.Plus;
                }

                yield return _parking.Minus;
                yield return _parking.Plus;
                yield return CancelButton;
                yield return ApplyButton;
            }
        }

        /// <summary><c>Tl 38 / day</c>.</summary>
        public static string PerDayText(int price, int days) => HudFormat.Taler(PassPrices.PerDay(price, days)) + " / day";

        /// <summary><c>= 10.0 day passes</c>: the season price in 1-day passes at the base price, to one decimal.</summary>
        public static string DayPassesText(int seasonPrice, int oneDayPrice) =>
            oneDayPrice <= 0
                ? "1-day pass is free"
                : "= " + Math.Round(seasonPrice / (double)oneDayPrice, 1, MidpointRounding.AwayFromZero).ToString("0.0", CultureInfo.InvariantCulture)
                  + " day passes";

        /// <summary><c>Today: Low period, until 31 January</c>.</summary>
        public static string TodayText(DateTime date) =>
            "Today: " + PricePeriods.NameOf(PricePeriods.Of(date)) + " period, until "
            + PricePeriods.Until(date).ToString("d MMMM", CultureInfo.InvariantCulture);

        /// <summary>"Sold: 120 today · 30 this season".</summary>
        public static string SoldText(int today, int season) =>
            "Sold: " + today.ToString(CultureInfo.InvariantCulture) + " today · " + season.ToString(CultureInfo.InvariantCulture) + " this season";

        public void Open()
        {
            var session = _session();
            if (IsOpen || session == null)
            {
                return;
            }

            IsOpen = true;
            foreach (var row in _periods.Values)
            {
                row.Set(session.PassPrices.GetPercent(row.Period), refresh: false);
            }

            foreach (var row in _rows.Values)
            {
                row.Set(session.PassPrices.Get(row.Type.Id), refresh: false);
            }

            _parking.Set(session.ParkingFees.FeeTaler, refresh: false);
            _parking.ShowHint(session);
            TodayLabel.text = TodayText(session.Calendar.LocalDateTime);
            RefreshAll();
            Scroll.scrollOffset = Vector2.zero;
            Container.RemoveFromClassList("hud--hidden");
            Container.style.display = DisplayStyle.Flex;
        }

        /// <summary>Sets every pass to the price shown and every period to the percentage shown, then closes.</summary>
        public void Apply()
        {
            var session = _session();
            if (!IsOpen || session == null)
            {
                return;
            }

            foreach (var row in _rows.Values)
            {
                session.PassPrices.Set(row.Type.Id, row.Price);
            }

            foreach (var row in _periods.Values)
            {
                session.PassPrices.SetPercent(row.Period, row.Percent);
            }

            session.SetParkingFee(_parking.Fee);
            Close();
        }

        /// <summary>Closes and drops the edits.</summary>
        public void Cancel() => Close();

        private void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            foreach (var row in _rows.Values)
            {
                row.Field.Blur();
            }

            foreach (var row in _periods.Values)
            {
                row.Field.Blur();
            }

            _parking.Field.Blur();

            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        /// <summary>Refreshes every row's derived text (per day, day passes, today's price, sales) from the drafts.</summary>
        private void RefreshAll()
        {
            if (!IsOpen)
            {
                return;
            }

            var session = _session();
            var date = session?.Calendar.LocalDateTime ?? DateTime.MinValue;
            var period = PricePeriods.Of(date);
            var percent = _periods.TryGetValue(period, out var p) ? p.Percent : 100;
            var day = session != null ? VisitorSystem.DayOf(session.Calendar.GameSeconds) : -1;
            var season = SeasonDemand.SeasonYearOf(date);
            var counts = session?.Visitors.PassCounts;
            var oneDay = _rows.TryGetValue(PassPrices.OneDayId, out var one) ? one.Price : 0;
            foreach (var row in _rows.Values)
            {
                var today = counts != null && counts.Day == day ? counts.Today(row.Type.Id) : 0;
                var thisSeason = counts != null && counts.SeasonYear == season ? counts.Season(row.Type.Id) : 0;
                if (row.Type.Kind == PassKind.Season && session != null && session.Visitors.SeasonPassState.SoldIn(season))
                {
                    thisSeason = Math.Max(thisSeason, session.Visitors.SeasonPassState.Sold); // the holders
                }

                row.Show(oneDay, percent, today, thisSeason);
            }
        }

        private void OnSubmit(NavigationSubmitEvent evt)
        {
            if (evt.target is Button)
            {
                return; // the button's own click
            }

            evt.StopPropagation();
            Apply();
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            evt.StopPropagation();
            Cancel();
        }

        private void OnFieldKey(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter || evt.character == '\n')
            {
                evt.StopPropagation();
                Apply();
            }
            else if (evt.keyCode == KeyCode.Escape)
            {
                evt.StopPropagation();
                Cancel();
            }
        }

        /// <summary>Digits of <paramref name="text"/> as a number (null when there are none; int.MaxValue when too long).</summary>
        private static int? DigitsOf(string text, int maxDigits)
        {
            var digits = new StringBuilder();
            foreach (var c in text ?? string.Empty)
            {
                if (c >= '0' && c <= '9')
                {
                    digits.Append(c);
                }
            }

            if (digits.Length == 0)
            {
                return null;
            }

            return digits.Length > maxDigits ? int.MaxValue : int.Parse(digits.ToString(), CultureInfo.InvariantCulture);
        }

        private static Button StepButton(string name, string text, Action clicked)
        {
            var button = new Button(clicked) { name = name, text = text };
            button.AddToClassList("mogul-button");
            button.AddToClassList("lift-passes__step");
            button.AddToClassList("details-panel__control");
            return button;
        }

        private static Label TextLabel(string name, string className, string text = "")
        {
            var label = new Label(text) { name = name, pickingMode = PickingMode.Ignore };
            label.AddToClassList(className == "lift-passes__detail" || className == "lift-passes__per-day" ? "caption" : "body");
            label.AddToClassList(className);
            return label;
        }

        /// <summary>One pass row: name, −, price field, +, then per day (or day passes), today's price and the sales.</summary>
        private sealed class Row
        {
            private readonly LiftPassesPanel _panel;

            public Row(PassType type, LiftPassesPanel panel)
            {
                _panel = panel;
                Type = type;
                var id = "lift-pass-" + type.Id;
                Element = new VisualElement { name = id };
                Element.AddToClassList(Mogul.UI.Details.DetailsRows.RowClass);
                Element.AddToClassList(Mogul.UI.Details.DetailsRows.ControlRowClass); // steppers and a field
                Element.AddToClassList("lift-passes__row");
                var name = TextLabel(id + "-name", "lift-passes__name", type.Name);
                Minus = StepButton(id + "-minus", HudFormat.Minus, () => Set(Price - 1));
                Field = new TextField { name = id + "-price", maxLength = 4 };
                Field.AddToClassList("lift-passes__price");
                Field.RegisterValueChangedCallback(evt => Typed(evt.newValue));
                Field.RegisterCallback<KeyDownEvent>(panel.OnFieldKey, TrickleDown.TrickleDown);
                Plus = StepButton(id + "-plus", "+", () => Set(Price + 1));
                var info = new VisualElement { name = id + "-info", pickingMode = PickingMode.Ignore };
                info.AddToClassList("lift-passes__info");
                PerDay = TextLabel(id + "-per-day", "lift-passes__per-day");
                TodayPrice = TextLabel(id + "-today", "lift-passes__today-price");
                Sold = TextLabel(id + "-sold", "lift-passes__detail");
                info.Add(PerDay);
                info.Add(TodayPrice);
                info.Add(Sold);
                Element.Add(name);
                Element.Add(Minus);
                Element.Add(Field);
                Element.Add(Plus);
                Element.Add(info);
            }

            public PassType Type { get; }

            public VisualElement Element { get; }

            public Button Minus { get; }

            public Button Plus { get; }

            public TextField Field { get; }

            public Label PerDay { get; }

            public Label TodayPrice { get; }

            public Label Sold { get; }

            public int Price { get; private set; }

            public void Set(int price, bool refresh = true)
            {
                Price = PassPrices.Clamp(price);
                Field.SetValueWithoutNotify(Price.ToString(CultureInfo.InvariantCulture));
                Changed(refresh);
            }

            /// <summary>The derived text, from the drafts: the 1-day price, today's period percentage and the sales.</summary>
            public void Show(int oneDayPrice, int todayPercent, int soldToday, int soldSeason)
            {
                PerDay.text = Type.Kind == PassKind.Season ? DayPassesText(Price, oneDayPrice) : PerDayText(Price, Type.Days);
                var effective = Type.Kind == PassKind.Season ? Price : PassPrices.Apply(Price, todayPercent);
                TodayPrice.text = effective != Price ? "Today " + HudFormat.Taler(effective) : string.Empty;
                TodayPrice.style.display = effective != Price ? DisplayStyle.Flex : DisplayStyle.None;
                Sold.text = SoldText(soldToday, soldSeason);
            }

            /// <summary>Typed text: digits only, limited to 0–999 (1500 shows as 999); an empty field is Tl 0 until more is typed.</summary>
            private void Typed(string text)
            {
                var value = DigitsOf(text, 4);
                if (value == null)
                {
                    Price = 0;
                    if (!string.IsNullOrEmpty(text))
                    {
                        Field.SetValueWithoutNotify(string.Empty);
                    }

                    Changed(true);
                    return;
                }

                Price = PassPrices.Clamp(value.Value);
                var shown = Price.ToString(CultureInfo.InvariantCulture);
                if (shown != text)
                {
                    Field.SetValueWithoutNotify(shown);
                }

                Changed(true);
            }

            private void Changed(bool refresh)
            {
                Minus.SetEnabled(Price > PassPrices.MinPrice);
                Plus.SetEnabled(Price < PassPrices.MaxPrice);
                if (refresh)
                {
                    _panel.RefreshAll();
                }
            }
        }

        /// <summary>
        /// The parking fee row (game-play-parking-lot-upgrade D5): "Parking fee per car per day", −, price field, + and the
        /// hint "Visitors pay up to about Tl X" at the current number of lifts. Tl 1 a tap; typing is limited to 0–50.
        /// </summary>
        private sealed class ParkingRow
        {
            private const string Id = "lift-passes-parking-fee";
            private readonly LiftPassesPanel _panel;

            public ParkingRow(LiftPassesPanel panel)
            {
                _panel = panel;
                Element = new VisualElement { name = Id };
                Element.AddToClassList(Mogul.UI.Details.DetailsRows.RowClass);
                Element.AddToClassList(Mogul.UI.Details.DetailsRows.ControlRowClass); // steppers and a field
                Element.AddToClassList("lift-passes__row");
                var name = TextLabel(Id + "-name", "lift-passes__name", ParkingFeeLabel);
                Minus = StepButton(Id + "-minus", HudFormat.Minus, () => Set(Fee - 1));
                Field = new TextField { name = Id + "-price", maxLength = 3 };
                Field.AddToClassList("lift-passes__price");
                Field.RegisterValueChangedCallback(evt => Typed(evt.newValue));
                Field.RegisterCallback<KeyDownEvent>(panel.OnFieldKey, TrickleDown.TrickleDown);
                Plus = StepButton(Id + "-plus", "+", () => Set(Fee + 1));
                var info = new VisualElement { name = Id + "-info", pickingMode = PickingMode.Ignore };
                info.AddToClassList("lift-passes__info");
                Hint = TextLabel(Id + "-hint", "lift-passes__detail");
                info.Add(Hint);
                Element.Add(name);
                Element.Add(Minus);
                Element.Add(Field);
                Element.Add(Plus);
                Element.Add(info);
            }

            public VisualElement Element { get; }

            public Button Minus { get; }

            public Button Plus { get; }

            public TextField Field { get; }

            public Label Hint { get; }

            public int Fee { get; private set; }

            private ParkingBalance Balance => _panel._session()?.ParkingFees.Balance ?? BalanceCatalogue.Shipped.Parking;

            public void Set(int fee, bool refresh = true)
            {
                Fee = Balance.ClampFee(fee);
                Field.SetValueWithoutNotify(Fee.ToString(CultureInfo.InvariantCulture));
                Changed();
            }

            /// <summary>The hint at the session's current number of built lifts, rounded to whole Taler.</summary>
            public void ShowHint(GameSession session)
            {
                var willing = session.ParkingFees.BaseWillingnessTaler(session.Lifts.Count);
                Hint.text = ParkingHintText((int)Math.Round(willing, MidpointRounding.AwayFromZero));
            }

            /// <summary>Typed text: digits only, limited to the fee limits (80 shows as 50); an empty field is Tl 0.</summary>
            private void Typed(string text)
            {
                var value = DigitsOf(text, 3);
                if (value == null)
                {
                    Fee = Balance.ClampFee(0);
                    if (!string.IsNullOrEmpty(text))
                    {
                        Field.SetValueWithoutNotify(string.Empty);
                    }

                    Changed();
                    return;
                }

                Fee = Balance.ClampFee(value.Value);
                var shown = Fee.ToString(CultureInfo.InvariantCulture);
                if (shown != text)
                {
                    Field.SetValueWithoutNotify(shown);
                }

                Changed();
            }

            private void Changed()
            {
                Minus.SetEnabled(Fee > Balance.MinFeeTaler);
                Plus.SetEnabled(Fee < Balance.MaxFeeTaler);
            }
        }

        /// <summary>One price period row: name, date ranges and demand preview, −, percentage field, +.</summary>
        private sealed class PeriodRow
        {
            private readonly LiftPassesPanel _panel;

            public PeriodRow(PricePeriod period, LiftPassesPanel panel)
            {
                _panel = panel;
                Period = period;
                var id = "lift-pass-period-" + PassPrices.KeyOf(period);
                Element = new VisualElement { name = id };
                Element.AddToClassList(Mogul.UI.Details.DetailsRows.RowClass);
                Element.AddToClassList(Mogul.UI.Details.DetailsRows.ControlRowClass); // steppers and a field
                Element.AddToClassList("lift-passes__row");
                var text = new VisualElement { name = id + "-text", pickingMode = PickingMode.Ignore };
                text.AddToClassList("lift-passes__period-text");
                text.Add(TextLabel(id + "-name", "lift-passes__name", PricePeriods.NameOf(period)));
                Ranges = TextLabel(id + "-ranges", "lift-passes__detail", PricePeriods.RangesOf(period));
                Demand = TextLabel(id + "-demand", "lift-passes__detail", "Expected demand: " + PricePeriods.DemandText(period));
                text.Add(Ranges);
                text.Add(Demand);
                Minus = StepButton(id + "-minus", HudFormat.Minus, () => Set(Percent - PassPrices.PercentStep));
                Field = new TextField { name = id + "-percent", maxLength = 3 };
                Field.AddToClassList("lift-passes__percent");
                Field.RegisterValueChangedCallback(evt => Typed(evt.newValue));
                Field.RegisterCallback<FocusOutEvent>(_ => Set(Percent));
                Field.RegisterCallback<KeyDownEvent>(panel.OnFieldKey, TrickleDown.TrickleDown);
                Plus = StepButton(id + "-plus", "+", () => Set(Percent + PassPrices.PercentStep));
                var unit = TextLabel(id + "-unit", "lift-passes__detail", "%");
                Element.Add(text);
                Element.Add(Minus);
                Element.Add(Field);
                Element.Add(unit);
                Element.Add(Plus);
            }

            public PricePeriod Period { get; }

            public VisualElement Element { get; }

            public Label Ranges { get; }

            public Label Demand { get; }

            public Button Minus { get; }

            public Button Plus { get; }

            public TextField Field { get; }

            public int Percent { get; private set; }

            public void Set(int percent, bool refresh = true)
            {
                Percent = PassPrices.ClampPercent(percent);
                Field.SetValueWithoutNotify(Percent.ToString(CultureInfo.InvariantCulture));
                Changed(refresh);
            }

            /// <summary>
            /// Typed text: digits only. While typing the value is kept as typed when in range (so "1" can become "120");
            /// the draft is limited to 50–200 in steps of 5, and the field shows that on leaving it.
            /// </summary>
            private void Typed(string text)
            {
                var value = DigitsOf(text, 3);
                if (value == null)
                {
                    if (!string.IsNullOrEmpty(text))
                    {
                        Field.SetValueWithoutNotify(string.Empty);
                    }

                    return;
                }

                Percent = PassPrices.ClampPercent(value.Value);
                if (value.Value > PassPrices.PercentMax)
                {
                    Field.SetValueWithoutNotify(Percent.ToString(CultureInfo.InvariantCulture));
                }

                Changed(true);
            }

            private void Changed(bool refresh)
            {
                Minus.SetEnabled(Percent > PassPrices.PercentMin);
                Plus.SetEnabled(Percent < PassPrices.PercentMax);
                if (refresh)
                {
                    _panel.RefreshAll();
                }
            }
        }
    }
}
