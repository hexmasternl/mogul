using System;
using System.Collections.Generic;
using System.Text;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Lift passes panel (lift-pass-pricing spec, game-play-economy design §6), opened from the Resort menu and
    /// built like the Resort settings panel: a modal over a scrim with one row per pass (name, − button, price field,
    /// + button, price per day) and Apply / Cancel. Edits stay in the panel until Apply; Cancel and closing discard
    /// them. Every control works by tap alone; typing is optional. The price fields are text fields, so the UI
    /// service's text-input guard suspends game shortcuts while one has focus. Enter applies, Escape cancels.
    /// </summary>
    public sealed class LiftPassesPanel
    {
        public const string EntryId = "lift-passes";
        public const string EntryLabel = "Lift passes";
        public const string IconClass = "hud-icon--ticket";

        private readonly Func<GameSession> _session;
        private readonly Dictionary<string, Row> _rows = new Dictionary<string, Row>();

        /// <param name="root">The HUD document root.</param>
        /// <param name="session">The running game.</param>
        public LiftPassesPanel(VisualElement root, Func<GameSession> session)
        {
            _session = session;
            Container = root.Q("lift-passes-instance");
            Scrim = root.Q("lift-passes-scrim");
            Panel = root.Q("lift-passes-panel");
            ApplyButton = root.Q<Button>("lift-passes-apply");
            CancelButton = root.Q<Button>("lift-passes-cancel");
            var rows = root.Q("lift-passes-rows");
            foreach (var type in PassPrices.Types)
            {
                var row = new Row(type, this);
                _rows[type.Id] = row;
                rows.Add(row.Element);
            }

            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Panel.RegisterCallback<NavigationSubmitEvent>(OnSubmit);
            ApplyButton.clicked += Apply;
            CancelButton.clicked += Cancel;
            Scrim.RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
        }

        public VisualElement Container { get; }

        public VisualElement Scrim { get; }

        public VisualElement Panel { get; }

        public Button ApplyButton { get; }

        public Button CancelButton { get; }

        public bool IsOpen { get; private set; }

        public event Action Closed;

        /// <summary>The price shown for pass <paramref name="id"/> (not applied until Apply).</summary>
        public int Draft(string id) => _rows[id].Price;

        public TextField PriceField(string id) => _rows[id].Field;

        public Button MinusButton(string id) => _rows[id].Minus;

        public Button PlusButton(string id) => _rows[id].Plus;

        public Label PerDayLabel(string id) => _rows[id].PerDay;

        /// <summary><c>Tl 38 / day</c>.</summary>
        public static string PerDayText(int price, int days) => HudFormat.Taler(PassPrices.PerDay(price, days)) + " / day";

        public void Open()
        {
            var session = _session();
            if (IsOpen || session == null)
            {
                return;
            }

            IsOpen = true;
            foreach (var row in _rows.Values)
            {
                row.Set(session.PassPrices.Get(row.Type.Id));
            }

            Container.RemoveFromClassList("hud--hidden");
            Container.style.display = DisplayStyle.Flex;
        }

        /// <summary>Sets every pass to the price shown, then closes.</summary>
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

            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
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

        /// <summary>One pass row: name, −, price field, +, price per day.</summary>
        private sealed class Row
        {
            public Row(PassType type, LiftPassesPanel panel)
            {
                Type = type;
                Element = new VisualElement { name = "lift-pass-" + type.Id };
                Element.AddToClassList("lift-passes__row");
                var name = new Label(type.Name) { name = "lift-pass-" + type.Id + "-name", pickingMode = PickingMode.Ignore };
                name.AddToClassList("body");
                name.AddToClassList("lift-passes__name");
                Minus = new Button(() => Set(Price - 1)) { name = "lift-pass-" + type.Id + "-minus", text = HudFormat.Minus };
                Minus.AddToClassList("mogul-button");
                Minus.AddToClassList("lift-passes__step");
                Field = new TextField { name = "lift-pass-" + type.Id + "-price", maxLength = 4 };
                Field.AddToClassList("lift-passes__price");
                Field.RegisterValueChangedCallback(evt => Typed(evt.newValue));
                Field.RegisterCallback<KeyDownEvent>(panel.OnFieldKey, TrickleDown.TrickleDown);
                Plus = new Button(() => Set(Price + 1)) { name = "lift-pass-" + type.Id + "-plus", text = "+" };
                Plus.AddToClassList("mogul-button");
                Plus.AddToClassList("lift-passes__step");
                PerDay = new Label { name = "lift-pass-" + type.Id + "-per-day", pickingMode = PickingMode.Ignore };
                PerDay.AddToClassList("body");
                PerDay.AddToClassList("lift-passes__per-day");
                Element.Add(name);
                Element.Add(Minus);
                Element.Add(Field);
                Element.Add(Plus);
                Element.Add(PerDay);
            }

            public PassType Type { get; }

            public VisualElement Element { get; }

            public Button Minus { get; }

            public Button Plus { get; }

            public TextField Field { get; }

            public Label PerDay { get; }

            public int Price { get; private set; }

            public void Set(int price)
            {
                Price = PassPrices.Clamp(price);
                Field.SetValueWithoutNotify(Price.ToString(System.Globalization.CultureInfo.InvariantCulture));
                Refresh();
            }

            /// <summary>Typed text: digits only, limited to 0–999 (1500 shows as 999); an empty field is Tl 0 until more is typed.</summary>
            private void Typed(string text)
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
                    Price = 0;
                    if (!string.IsNullOrEmpty(text))
                    {
                        Field.SetValueWithoutNotify(string.Empty);
                    }

                    Refresh();
                    return;
                }

                var value = digits.Length > 4 ? int.MaxValue : int.Parse(digits.ToString(), System.Globalization.CultureInfo.InvariantCulture);
                Price = PassPrices.Clamp(value);
                var shown = Price.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (shown != text)
                {
                    Field.SetValueWithoutNotify(shown);
                }

                Refresh();
            }

            private void Refresh()
            {
                PerDay.text = PerDayText(Price, Type.Days);
                Minus.SetEnabled(Price > PassPrices.MinPrice);
                Plus.SetEnabled(Price < PassPrices.MaxPrice);
            }
        }
    }
}
