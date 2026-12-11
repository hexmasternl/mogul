using System;
using System.Globalization;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.UI.Hud;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// A ski rental's or sports shop's details (game-play-ski-rental-and-shop object-details-panel spec). A rental shows
    /// its line now, visitors served and income today and the one rental price for every rental (− / field / +); a shop
    /// shows its shoppers against its capacity, visits, sales and income today. Refreshes while open. Typing in the price
    /// field turns the game's keyboard shortcuts off through <c>UiService</c>'s text-input focus, like every text field.
    /// </summary>
    public sealed class RetailDetailsContent : IDetailsContent
    {
        private readonly Func<GameSession> _session;

        /// <summary>The Demolish and Move buttons and the demolition confirmation (game-play-demolish-move-structures 7.2, 7.3).</summary>
        public StructureActionsBlock Actions { get; }

        public RetailDetailsContent(Func<GameSession> session, int retailId)
        {
            _session = session;
            RetailId = retailId;
            Root = new VisualElement { name = "retail-details" };
            Actions = new StructureActionsBlock(Root, session, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Retail, retailId), true);
            Facts = new StructureFactsBlock(Root, new StructureRef(StructureKind.Retail, retailId));
            var kind = Building?.Design.Kind ?? RetailKind.Rental;
            if (kind == RetailKind.Rental)
            {
                LineLabel = DetailsRows.Row(Root, "In line now", "retail-line");
                ServedLabel = DetailsRows.Row(Root, "Served today", "retail-served");
            }
            else
            {
                ShoppersLabel = DetailsRows.Row(Root, "Shoppers", "retail-shoppers");
                ServedLabel = DetailsRows.Row(Root, "Visits today", "retail-visits");
                SalesLabel = DetailsRows.Row(Root, "Sales today", "retail-sales");
            }

            IncomeLabel = DetailsRows.Row(Root, "Income today", "retail-income");
            if (kind == RetailKind.Rental)
            {
                AddPriceRow();
                var note = new Label("The rental price per ski day applies to every rental.") { name = "retail-price-note", pickingMode = PickingMode.Ignore };
                note.AddToClassList("body");
                Root.Add(note);
            }
        }

        public int RetailId { get; }

        public VisualElement Root { get; }

        public StructureFactsBlock Facts { get; }

        public Label LineLabel { get; }

        public Label ShoppersLabel { get; }

        public Label ServedLabel { get; }

        /// <summary>A shop's sales today (visits that ended in a sale); null for rentals.</summary>
        public Label SalesLabel { get; }

        public Label IncomeLabel { get; }

        public Button PriceMinus { get; private set; }

        public Button PricePlus { get; private set; }

        public TextField PriceField { get; private set; }

        /// <summary>The rental value beside the price ("Value Tl 30": what visitors expect to pay per ski day).</summary>
        public Label ValueLabel { get; private set; }

        /// <summary>The rental price shown.</summary>
        public int Price { get; private set; }

        private BuiltRetail Building => _session()?.Retail.Find(RetailId);

        public string Title => Building?.Design.Name ?? "Retail";

        public bool IsValid => Building != null;

        public void Refresh()
        {
            var session = _session();
            var building = Building;
            if (building == null)
            {
                return;
            }

            Facts.Refresh(session);
            var visitors = session.Visitors;
            visitors.RentalServedToday.TryGetValue(RetailId, out var served);
            ServedLabel.text = served.ToString(CultureInfo.InvariantCulture);
            visitors.Income.ByRetailToday.TryGetValue(new StructureRef(StructureKind.Retail, RetailId), out var income);
            IncomeLabel.text = HudFormat.Taler(income);
            if (LineLabel != null)
            {
                LineLabel.text = (visitors.RentalLines.TryGetValue(RetailId, out var line) ? line.Visitors.Count : 0).ToString(CultureInfo.InvariantCulture);
            }

            if (ShoppersLabel != null)
            {
                ShoppersLabel.text = visitors.ShoppersIn(RetailId) + " / " + building.Design.Capacity;
            }

            if (SalesLabel != null)
            {
                SalesLabel.text = (visitors.ShopSalesToday.TryGetValue(RetailId, out var sales) ? sales : 0).ToString(CultureInfo.InvariantCulture);
            }

            if (PriceField != null && PriceField.focusController?.focusedElement != PriceField)
            {
                ShowPrice(visitors.RentalPricing.Price);
            }
        }

        /// <summary>Sets the rental price (clamped to 0–999) for every rental and shows it.</summary>
        public void SetPrice(int price)
        {
            var pricing = _session()?.Visitors.RentalPricing;
            if (pricing != null)
            {
                pricing.Price = price;
                ShowPrice(pricing.Price);
            }
            else
            {
                ShowPrice(Math.Max(0, Math.Min(Mogul.Simulation.Visitors.RentalPricing.MaxPrice, price)));
            }
        }

        private void ShowPrice(int price)
        {
            Price = price;
            PriceField.SetValueWithoutNotify(price.ToString(CultureInfo.InvariantCulture));
        }

        private void AddPriceRow()
        {
            var row = new VisualElement { name = "retail-price", pickingMode = PickingMode.Ignore };
            row.AddToClassList(DetailsRows.RowClass);
            var key = new Label("Rental price per ski day") { pickingMode = PickingMode.Ignore };
            key.AddToClassList("body");
            key.AddToClassList("details-panel__key");
            var controls = new VisualElement { pickingMode = PickingMode.Ignore };
            controls.style.flexDirection = FlexDirection.Row;
            controls.style.alignItems = Align.Center;
            PriceMinus = Step("retail-price-minus", HudFormat.Minus, -1);
            PricePlus = Step("retail-price-plus", "+", 1);
            PriceField = new TextField { name = "retail-price-field", maxLength = 3 };
            PriceField.style.width = 64;
            PriceField.RegisterValueChangedCallback(evt => Typed(evt.newValue));
            controls.Add(PriceMinus);
            controls.Add(PriceField);
            controls.Add(PricePlus);
            ValueLabel = new Label("Value " + HudFormat.Taler(Mogul.Simulation.Visitors.RentalPricing.ExpectedPrice))
            {
                name = "retail-price-value", pickingMode = PickingMode.Ignore,
            };
            ValueLabel.AddToClassList("body");
            ValueLabel.style.marginLeft = 8;
            controls.Add(ValueLabel);
            row.Add(key);
            row.Add(controls);
            Root.Add(row);
            ShowPrice(_session()?.Visitors.RentalPricing.Price ?? Mogul.Simulation.Visitors.RentalPricing.DefaultPrice);
        }

        private Button Step(string name, string text, int delta)
        {
            var button = new Button(() => SetPrice(Price + delta)) { name = name, text = text };
            button.AddToClassList("mogul-button");
            // 48, not 44: layout snaps to physical pixels at the panel scale, which can shave a fraction off.
            button.style.width = 48;
            button.style.minWidth = 48;
            button.style.height = 48;
            button.style.minHeight = 48;
            return button;
        }

        /// <summary>Typed text: digits only (up to 999); an empty field is Tl 0 until more is typed.</summary>
        private void Typed(string text)
        {
            var digits = new System.Text.StringBuilder();
            foreach (var ch in text ?? string.Empty)
            {
                if (ch >= '0' && ch <= '9')
                {
                    digits.Append(ch);
                }
            }

            SetPrice(digits.Length == 0 ? 0 : int.Parse(digits.ToString(), CultureInfo.InvariantCulture));
            if (digits.ToString() != text)
            {
                PriceField.SetValueWithoutNotify(digits.Length == 0 ? string.Empty : Price.ToString(CultureInfo.InvariantCulture));
            }
        }
    }
}
