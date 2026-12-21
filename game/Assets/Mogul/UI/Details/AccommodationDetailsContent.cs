using System;
using System.Collections.Generic;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.UI.Build;
using Mogul.UI.Hud;
using UnityEngine.UIElements;

namespace Mogul.UI.Details
{
    /// <summary>
    /// An apartment's, hotel's, chalet's, guesthouse's or hostel's details (structure-details spec "Accommodation facts",
    /// accommodation-options spec): the common facts, capacity, occupation ("No guests yet" until the visitor simulation
    /// books guests), stars with the options the next star needs, the nightly value per guest, the visitor budgets it
    /// suits, the nightly price, the included services and a row per option with
    /// its price, running cost and an On/Off switch. A switch opens the panel's <see cref="ConfirmDialog"/> with the
    /// price or the refund; only Confirm sends the command, and Confirm is disabled with the reason when unaffordable.
    /// </summary>
    public sealed class AccommodationDetailsContent : IDetailsContent
    {
        public const string NoGuestsYet = "No guests yet";

        private readonly Func<GameSession> _session;
        private readonly ConfirmDialog _confirm;
        private readonly List<(AccommodationOption Option, Button Switch)> _switches = new List<(AccommodationOption, Button)>();

        /// <summary>The Demolish and Move buttons and the demolition confirmation (game-play-demolish-move-structures 7.2, 7.3).</summary>
        public StructureActionsBlock Actions { get; }

        public AccommodationDetailsContent(Func<GameSession> session, StructureRef building, ConfirmDialog confirm)
        {
            _session = session;
            _confirm = confirm;
            Building = building;
            Root = new VisualElement { name = "accommodation-details" };
            Actions = new StructureActionsBlock(Root, session, building, true);
            Facts = new StructureFactsBlock(Root, building);
            CapacityLabel = DetailsRows.Row(Root, "Capacity", "accommodation-capacity");
            OccupationLabel = DetailsRows.Row(Root, "Occupation", "accommodation-occupation");
            StarsLabel = DetailsRows.Row(Root, "Stars", "accommodation-stars");
            NextStarLabel = DetailsRows.Row(Root, "Next star", "accommodation-next-star");
            NightlyValueLabel = DetailsRows.Row(Root, "Nightly value", "accommodation-nightly-value");
            SuitsLabel = DetailsRows.Row(Root, "Suits", "accommodation-suits");
            AddPriceRow();
            FullHouseLabel = DetailsRows.Row(Root, "Full house per night", "accommodation-full-house");
            var s = session();
            DetailsRows.Section(Root, "Included");
            IncludedList = new VisualElement { name = "accommodation-included", pickingMode = PickingMode.Ignore };
            Root.Add(IncludedList);
            foreach (var name in IncludedServices(s, building))
            {
                IncludedList.Add(Item(name));
            }

            if (IncludedList.childCount == 0)
            {
                IncludedList.Add(Item("None"));
            }

            DetailsRows.Section(Root, "Options");
            if (s != null)
            {
                foreach (var option in s.OptionsOf(building))
                {
                    AddOptionRow(option);
                }
            }
        }

        public StructureRef Building { get; }

        public VisualElement Root { get; }

        public StructureFactsBlock Facts { get; }

        public Label CapacityLabel { get; }

        public Label OccupationLabel { get; }

        public Label StarsLabel { get; }

        public Label NextStarLabel { get; }

        public Label NightlyValueLabel { get; }

        /// <summary>The visitor budgets the building attracts: "economy", "economy, standard", "premium, luxury".</summary>
        public Label SuitsLabel { get; }

        /// <summary>The nightly price row (game-play-visitor-spawning 4.4): − / field / + set the price per guest at once.</summary>
        public Button PriceMinus { get; private set; }

        public Button PricePlus { get; private set; }

        public TextField PriceField { get; private set; }

        /// <summary>One full night's income: the nightly price per guest × the beds (game-economy-accommodation-income D1).</summary>
        public Label FullHouseLabel { get; }

        /// <summary>The price shown (and stored in the session's price book).</summary>
        public int Price { get; private set; }

        public VisualElement IncludedList { get; }

        public int OptionCount => _switches.Count;

        /// <summary>The On/Off switch of <paramref name="option"/>; null when the building has no such option.</summary>
        public Button SwitchOf(AccommodationOption option) => _switches.Find(s => s.Option == option).Switch;

        public string Title => Facts.Name ?? (Building.Kind == StructureKind.Hotel ? "Hotel" : Building.Kind == StructureKind.Lodging ? "Lodging" : "Apartment");

        public bool IsValid
        {
            get
            {
                var session = _session();
                return session != null && session.AccommodationExists(Building);
            }
        }

        public void Refresh()
        {
            var session = _session();
            if (session == null || !IsValid)
            {
                return;
            }

            Facts.Refresh(session);
            CapacityLabel.text = Capacity(session) + " guests";
            OccupationLabel.text = OccupationText(session);
            if (PriceField.focusController?.focusedElement != PriceField)
            {
                ShowPrice(session.NightlyPriceOf(Building));
            }

            var stars = session.StarsOf(Building);
            StarsLabel.text = StarText(stars.Stars);
            NextStarLabel.text = NextStarText(stars);
            NightlyValueLabel.text = HudFormat.Taler((long)Math.Round(session.NightlyValueOf(Building), MidpointRounding.AwayFromZero)) + " per guest";
            SuitsLabel.text = BudgetsText(session.BudgetsOf(Building));
            ShowFullHouse();
            var options = session.AccommodationOptions.Of(Building);
            foreach (var (option, button) in _switches)
            {
                var on = options.IsEnabled(option);
                button.text = on ? "On" : "Off";
                button.EnableInClassList("details-panel__switch--on", on);
            }
        }

        /// <summary><c>2 stars</c> (plain text: the UI font has no star glyph guaranteed).</summary>
        public static string StarText(int stars) =>
            stars + (stars == 1 ? " star" : " stars");

        /// <summary><c>1 more option for 2 stars</c>, or <c>Highest for this building</c>.</summary>
        public static string NextStarText(StarRating rating) =>
            rating.OptionsForNextStar == 0
                ? "Highest for this building"
                : rating.OptionsForNextStar + (rating.OptionsForNextStar == 1 ? " more option" : " more options") + " for " + (rating.Stars + 1) + " stars";

        /// <summary>Opens the confirm dialog for switching <paramref name="option"/> (what a tap on its switch does).</summary>
        public void AskToggle(AccommodationOption option)
        {
            var session = _session();
            if (session == null)
            {
                return;
            }

            var price = AccommodationOptionTable.Get(option);
            var options = session.AccommodationOptions.Of(Building);
            if (options.IsEnabled(option))
            {
                var refund = DisableOptionCommand.RefundOf(options.PaidTaler(option));
                _confirm.Ask("Turn off " + price.Name + "? Refund " + HudFormat.Taler(refund) + ".", "Turn off", () =>
                {
                    new DisableOptionCommand(Building, option).Execute(_session());
                    Refresh();
                });
                return;
            }

            var quote = EnableOptionCommand.QuoteOf(option, session.Prices); // × the game's construction prices
            var check = session.CanAfford(quote);
            _confirm.Ask("Turn on " + price.Name + "? Price " + HudFormat.Taler(quote.TotalTaler) + ".", "Turn on", () =>
            {
                new EnableOptionCommand(Building, option).Execute(_session());
                Refresh();
            }, BuildStepBar.AffordabilityText(check));
        }

        private void AddOptionRow(AccommodationOption option)
        {
            var price = AccommodationOptionTable.Get(option);
            var row = new VisualElement { name = "option-" + option, pickingMode = PickingMode.Ignore };
            row.AddToClassList(DetailsRows.RowClass);
            row.AddToClassList(DetailsRows.ControlRowClass);
            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.AddToClassList("details-panel__option-text");
            var name = new Label(price.Name) { pickingMode = PickingMode.Ignore };
            name.AddToClassList("body");
            name.AddToClassList("details-panel__value");
            name.style.unityTextAlign = UnityEngine.TextAnchor.MiddleLeft;
            var cost = new Label(HudFormat.Taler(EnableOptionCommand.QuoteOf(option, _session()?.Prices).TotalTaler) + " · " + StructureFactsBlock.PerHour(price.RunningPerHourTaler))
            {
                name = "option-cost-" + option, pickingMode = PickingMode.Ignore,
            };
            cost.AddToClassList("caption");
            cost.AddToClassList("details-panel__key");
            text.Add(name);
            text.Add(cost);
            var button = new Button(() => AskToggle(option)) { text = "Off", name = "option-switch-" + option };
            button.AddToClassList("mogul-button");
            button.AddToClassList("details-panel__button");
            button.AddToClassList("details-panel__switch");
            row.Add(text);
            row.Add(button);
            Root.Add(row);
            _switches.Add((option, button));
        }

        /// <summary>Guests booked tonight, or <see cref="NoGuestsYet"/>.</summary>
        private string OccupationText(GameSession session)
        {
            var kind = Mogul.Simulation.Visitors.VisitorHomeKinds.Of(Building.Kind);
            var guests = session.Visitors.GuestsOn(kind, Building.Id, Mogul.Simulation.Visitors.VisitorSystem.DayOf(session.Calendar.GameSeconds));
            return guests == 0 ? "0 · " + NoGuestsYet : guests + " of " + Capacity(session) + " guests";
        }

        /// <summary>Sets the nightly price (clamped to 0–9,999) in the session and shows it.</summary>
        public void SetPrice(int price)
        {
            var session = _session();
            ShowPrice(session != null ? session.SetNightlyPrice(Building, price) : Mogul.Simulation.Visitors.PriceBook.Clamp(price));
        }

        private void ShowPrice(int price)
        {
            Price = price;
            PriceField.SetValueWithoutNotify(price.ToString(System.Globalization.CultureInfo.InvariantCulture));
            ShowFullHouse();
        }

        private void AddPriceRow()
        {
            var row = new VisualElement { name = "accommodation-price", pickingMode = PickingMode.Ignore };
            row.AddToClassList(DetailsRows.RowClass);
            row.AddToClassList(DetailsRows.ControlRowClass);
            var key = new Label("Nightly price per guest") { pickingMode = PickingMode.Ignore };
            key.AddToClassList("label");
            key.AddToClassList("details-panel__key");
            var controls = new VisualElement { pickingMode = PickingMode.Ignore };
            controls.style.flexDirection = FlexDirection.Row;
            controls.style.alignItems = Align.Center;
            PriceMinus = Step("accommodation-price-minus", HudFormat.Minus, -1);
            PricePlus = Step("accommodation-price-plus", "+", 1);
            PriceField = new TextField { name = "accommodation-price-field", maxLength = 4 };
            PriceField.style.width = 72;
            PriceField.RegisterValueChangedCallback(evt => Typed(evt.newValue));
            controls.Add(PriceMinus);
            controls.Add(PriceField);
            controls.Add(PricePlus);
            row.Add(key);
            row.Add(controls);
            Root.Add(row);
        }

        private Button Step(string name, string text, int delta)
        {
            var button = new Button(() => SetPrice(Price + delta)) { name = name, text = text };
            button.AddToClassList("mogul-button");
            // 48, not 44: layout snaps to physical pixels at the panel scale, which can shave a fraction off.
            button.AddToClassList("details-panel__control");
            return button;
        }

        /// <summary>Typed text: digits only (up to 9,999); an empty field is Tl 0 until more is typed.</summary>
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

            var price = digits.Length == 0 ? 0 : int.Parse(digits.ToString(), System.Globalization.CultureInfo.InvariantCulture);
            var session = _session();
            Price = session != null ? session.SetNightlyPrice(Building, price) : Mogul.Simulation.Visitors.PriceBook.Clamp(price);
            ShowFullHouse();
            if (digits.ToString() != text)
            {
                PriceField.SetValueWithoutNotify(digits.Length == 0 ? string.Empty : Price.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
        }

        /// <summary>Shows price × beds in the full-house row; empty until the session and building stand.</summary>
        private void ShowFullHouse()
        {
            if (FullHouseLabel == null)
            {
                return;
            }

            var session = _session();
            FullHouseLabel.text = session != null && session.AccommodationExists(Building)
                ? HudFormat.Taler((long)Price * Capacity(session))
                : string.Empty;
        }

        private int Capacity(GameSession session) => session.GuestCapacityOf(Building);

        /// <summary>
        /// The budgets a mix has a share of, lower case and comma separated (structure-details "Accommodation facts"):
        /// <c>economy</c>, <c>economy, standard</c>, <c>premium, luxury</c>.
        /// </summary>
        public static string BudgetsText(BudgetMix mix)
        {
            var mixOrRegular = mix.IsSet ? mix : BudgetMix.Regular;
            var names = new List<string>(4);
            foreach (VisitorBudget budget in Enum.GetValues(typeof(VisitorBudget)))
            {
                if (mixOrRegular.PercentOf(budget) > 0)
                {
                    names.Add(budget.ToString().ToLowerInvariant());
                }
            }

            return string.Join(", ", names);
        }

        /// <summary>
        /// The services an apartment's variant or a lodging type always includes; hotels list none (their extras are options).
        /// </summary>
        public static IEnumerable<string> IncludedServices(GameSession session, StructureRef building)
        {
            var lodging = building.Kind == StructureKind.Lodging ? session?.Lodging.Find(building.Id) : null;
            if (lodging != null)
            {
                foreach (LodgingService service in Enum.GetValues(typeof(LodgingService)))
                {
                    if (service != LodgingService.None && (lodging.Design.IncludedServices & service) != 0)
                    {
                        yield return ServiceName(service);
                    }
                }

                yield break;
            }

            var apartment = building.Kind == StructureKind.Apartment ? session?.Apartments.Find(building.Id) : null;
            if (apartment == null)
            {
                yield break;
            }

            foreach (ApartmentService service in Enum.GetValues(typeof(ApartmentService)))
            {
                if (service != ApartmentService.None && (apartment.Design.IncludedServices & service) != 0)
                {
                    yield return ServiceName(service);
                }
            }
        }

        public static string ServiceName(ApartmentService service)
        {
            switch (service)
            {
                case ApartmentService.ExtraBathroom: return "Extra bathroom";
                case ApartmentService.IndoorPool: return "Indoor pool";
                default: return service.ToString();
            }
        }

        /// <summary><c>Private kitchen</c>, <c>Fireplace</c>, <c>Breakfast</c>, <c>Shared kitchen</c>, <c>Common room</c>.</summary>
        public static string ServiceName(LodgingService service)
        {
            switch (service)
            {
                case LodgingService.PrivateKitchen: return "Private kitchen";
                case LodgingService.SharedKitchen: return "Shared kitchen";
                case LodgingService.CommonRoom: return "Common room";
                default: return service.ToString();
            }
        }

        private static Label Item(string text)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("body");
            return label;
        }
    }
}
