using System;
using System.Globalization;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Viewing;
using Mogul.UI.Hud;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// An amenity's details (structure-details spec, game-play-guest-amenities task 8.1): the common facts, then per kind a
    /// pass office's line, passes sold, average wait and give-ups today; a locker room's lockers in use, income today and
    /// the one resort-wide locker price (− / field / +, Tl 0–99); a toilet block's places in use and visits today. Every
    /// panel has a Show coverage toggle that draws the kind's 300 m rings and uncovered points; closing the panel turns it
    /// off. Refreshes while open; typing in the price field turns the keyboard shortcuts off like every text field.
    /// </summary>
    public sealed class AmenityDetailsContent : IDetailsContent
    {
        public const string ShowCoverageText = "Show coverage";
        public const string HideCoverageText = "Hide coverage";

        private readonly Func<GameSession> _session;

        /// <summary>The Demolish and Move buttons and the demolition confirmation (game-play-demolish-move-structures 7.2, 7.3).</summary>
        public StructureActionsBlock Actions { get; }

        public AmenityDetailsContent(Func<GameSession> session, int amenityId)
        {
            _session = session;
            AmenityId = amenityId;
            Root = new VisualElement { name = "amenity-details" };
            Actions = new StructureActionsBlock(Root, session, new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Amenity, amenityId), true);
            Facts = new StructureFactsBlock(Root, Structure);
            Kind = Amenity?.Kind ?? AmenityKind.Toilets;
            switch (Kind)
            {
                case AmenityKind.PassOffice:
                    LineLabel = DetailsRows.Row(Root, "In line now", "amenity-line");
                    SoldLabel = DetailsRows.Row(Root, "Passes sold today", "amenity-sold");
                    WaitLabel = DetailsRows.Row(Root, "Average wait", "amenity-wait");
                    GaveUpLabel = DetailsRows.Row(Root, "Gave up today", "amenity-gave-up");
                    IncomeLabel = DetailsRows.Row(Root, "Income today", "amenity-income");
                    break;
                case AmenityKind.Lockers:
                    InUseLabel = DetailsRows.Row(Root, "Lockers in use", "amenity-in-use");
                    IncomeLabel = DetailsRows.Row(Root, "Income today", "amenity-income");
                    AddPriceRow();
                    var note = new Label("The locker price per day applies to every locker room.") { name = "amenity-price-note", pickingMode = PickingMode.Ignore };
                    note.AddToClassList("body");
                    Root.Add(note);
                    break;
                default:
                    InUseLabel = DetailsRows.Row(Root, "In use", "amenity-in-use");
                    VisitsLabel = DetailsRows.Row(Root, "Visits today", "amenity-visits");
                    break;
            }

            CoverageButton = new Button(ToggleCoverage) { name = "amenity-coverage", text = ShowCoverageText };
            CoverageButton.AddToClassList("mogul-button");
            CoverageButton.style.minHeight = 48;
            CoverageButton.style.minWidth = 48;
            CoverageButton.style.marginTop = 8;
            Root.Add(CoverageButton);
            Root.RegisterCallback<DetachFromPanelEvent>(_ => SetCoverage(false));
        }

        public int AmenityId { get; }

        public AmenityKind Kind { get; }

        public StructureRef Structure => new StructureRef(StructureKind.Amenity, AmenityId);

        public VisualElement Root { get; }

        public StructureFactsBlock Facts { get; }

        public Label LineLabel { get; }

        public Label SoldLabel { get; }

        public Label WaitLabel { get; }

        public Label GaveUpLabel { get; }

        public Label IncomeLabel { get; }

        public Label InUseLabel { get; }

        public Label VisitsLabel { get; }

        public Button CoverageButton { get; }

        /// <summary>Whether this panel's Show coverage toggle is on.</summary>
        public bool CoverageShown { get; private set; }

        public Button PriceMinus { get; private set; }

        public Button PricePlus { get; private set; }

        public TextField PriceField { get; private set; }

        /// <summary>The locker price shown.</summary>
        public int Price { get; private set; }

        private BuiltAmenity Amenity => _session()?.Amenities.Find(AmenityId);

        public string Title => Amenity?.Design.Name ?? "Amenity";

        public bool IsValid => Amenity != null;

        public void ToggleCoverage() => SetCoverage(!CoverageShown);

        public void SetCoverage(bool on)
        {
            if (on == CoverageShown)
            {
                return;
            }

            CoverageShown = on;
            CoverageButton.text = on ? HideCoverageText : ShowCoverageText;
            AmenityCoverageLink.Request(on ? Kind : (AmenityKind?)null);
        }

        public void Refresh()
        {
            var session = _session();
            var amenity = Amenity;
            if (amenity == null)
            {
                return;
            }

            Facts.Refresh(session);
            var visitors = session.Visitors;
            var c = CultureInfo.InvariantCulture;
            switch (Kind)
            {
                case AmenityKind.PassOffice:
                    LineLabel.text = (visitors.PassLines.TryGetValue(Structure, out var line) ? line.Visitors.Count : 0).ToString(c);
                    visitors.PassFigures.TryGetValue(Structure, out var f);
                    SoldLabel.text = (f?.ServedToday ?? 0).ToString(c);
                    WaitLabel.text = Math.Round(f?.AverageWaitMinutes ?? 0).ToString(c) + " min";
                    GaveUpLabel.text = (f?.GaveUpToday ?? 0).ToString(c);
                    visitors.Income.BySalesPointToday.TryGetValue(Structure, out var sold);
                    IncomeLabel.text = HudFormat.Taler(sold);
                    break;
                case AmenityKind.Lockers:
                    InUseLabel.text = visitors.LockersInUse(AmenityId) + " / " + amenity.Design.Capacity;
                    visitors.Income.ByLockerRoomToday.TryGetValue(Structure, out var income);
                    IncomeLabel.text = HudFormat.Taler(income);
                    if (PriceField != null && PriceField.focusController?.focusedElement != PriceField)
                    {
                        ShowPrice(visitors.LockerPricing.Price);
                    }

                    break;
                default:
                    InUseLabel.text = visitors.InToilet(Structure) + " / " + amenity.Design.Capacity;
                    VisitsLabel.text = (visitors.ToiletVisitsToday.TryGetValue(AmenityId, out var visits) ? visits : 0).ToString(c);
                    break;
            }
        }

        /// <summary>Sets the locker price (clamped to 0–99) for every locker room and shows it.</summary>
        public void SetPrice(int price)
        {
            var pricing = _session()?.Visitors.LockerPricing;
            if (pricing != null)
            {
                pricing.Price = price;
                ShowPrice(pricing.Price);
            }
            else
            {
                ShowPrice(Math.Max(0, Math.Min(Mogul.Simulation.Visitors.AmenityTuning.LockerMaxPrice, price)));
            }
        }

        private void ShowPrice(int price)
        {
            Price = price;
            PriceField.SetValueWithoutNotify(price.ToString(CultureInfo.InvariantCulture));
        }

        private void AddPriceRow()
        {
            var row = new VisualElement { name = "amenity-price", pickingMode = PickingMode.Ignore };
            row.AddToClassList(DetailsRows.RowClass);
            var key = new Label("Locker price per day") { pickingMode = PickingMode.Ignore };
            key.AddToClassList("body");
            key.AddToClassList("details-panel__key");
            var controls = new VisualElement { pickingMode = PickingMode.Ignore };
            controls.style.flexDirection = FlexDirection.Row;
            controls.style.alignItems = Align.Center;
            PriceMinus = Step("amenity-price-minus", HudFormat.Minus, -1);
            PricePlus = Step("amenity-price-plus", "+", 1);
            PriceField = new TextField { name = "amenity-price-field", maxLength = 2 };
            PriceField.style.width = 56;
            PriceField.RegisterValueChangedCallback(evt => Typed(evt.newValue));
            controls.Add(PriceMinus);
            controls.Add(PriceField);
            controls.Add(PricePlus);
            row.Add(key);
            row.Add(controls);
            Root.Add(row);
            ShowPrice(_session()?.Visitors.LockerPricing.Price ?? Mogul.Simulation.Visitors.AmenityTuning.LockerDefaultPrice);
        }

        private Button Step(string name, string text, int delta)
        {
            var button = new Button(() => SetPrice(Price + delta)) { name = name, text = text };
            button.AddToClassList("mogul-button");
            button.style.width = 48;
            button.style.minWidth = 48;
            button.style.height = 48;
            button.style.minHeight = 48;
            return button;
        }

        /// <summary>Typed text: digits only (up to 99); an empty field is Tl 0 until more is typed.</summary>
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
