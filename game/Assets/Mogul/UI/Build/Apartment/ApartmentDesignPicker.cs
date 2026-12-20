using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Economy;
using UnityEngine.UIElements;

namespace Mogul.UI.Build.Apartment
{
    /// <summary>
    /// The accommodation choice (spec apartment-build-tool, "Choose one of all apartment designs";
    /// game-play-chalets-guesthouses-hostels design §3; game-ui-build-cards design §1): a scrolling list with the sections
    /// Apartments, Chalets, Guesthouses and Hostels, a build card per design in catalogue order, and Cancel. Each card shows
    /// the design's picture, guests, levels · footprint (· where lodging may stand), the included services ending in
    /// "+N more" when they don't fit, and the build price. Cards are buttons, so a click, a tap and keyboard Submit all
    /// choose. (The class keeps its apartment name so scenes and tests keep their references.)
    /// </summary>
    public sealed class ApartmentDesignPicker
    {
        public const string ValleyOnlyText = "Valley only";
        public const string ValleyAndMountainText = "Valley and mountain";
        public const string ElementPrefix = "apartment-card-";
        public const string NoServicesText = "No extra services";

        /// <summary>A hotel's services row: its add-ons are chosen in the details panel after building (accommodation-options).</summary>
        public const string HotelAddOnsText = "Add-ons after building";

        private static readonly CultureInfo Figures = CultureInfo.GetCultureInfo("en-GB");

        private static readonly (ApartmentService Service, string Name)[] ServiceNames =
        {
            (ApartmentService.Sauna, "sauna"),
            (ApartmentService.ExtraBathroom, "extra bathroom"),
            (ApartmentService.Breakfast, "breakfast"),
            (ApartmentService.Whirlpool, "whirlpool"),
            (ApartmentService.IndoorPool, "private indoor pool"),
            (ApartmentService.Butler, "butler"),
        };

        private static readonly (LodgingService Service, string Name)[] LodgingServiceNames =
        {
            (LodgingService.PrivateKitchen, "private kitchen"),
            (LodgingService.Fireplace, "fireplace"),
            (LodgingService.Breakfast, "breakfast"),
            (LodgingService.SharedKitchen, "shared kitchen"),
            (LodgingService.CommonRoom, "common room"),
        };

        private readonly List<Button> _cards = new List<Button>();
        private readonly List<BuildCard> _buildCards = new List<BuildCard>();
        private readonly Dictionary<string, BuildCard> _byKey = new Dictionary<string, BuildCard>();
        private readonly Dictionary<AccommodationType, VisualElement> _sections = new Dictionary<AccommodationType, VisualElement>();

        /// <summary>Apartments only (the apartment catalogue), as before lodging existed.</summary>
        public ApartmentDesignPicker(VisualTreeAsset asset, IReadOnlyList<ApartmentDesign> designs, BuildCardPrices prices = null)
            : this(asset, Wrap(designs), prices)
        {
        }

        /// <param name="prices">Build prices for the cards; the default price list when null.</param>
        public ApartmentDesignPicker(VisualTreeAsset asset, IReadOnlyList<AccommodationDesign> designs, BuildCardPrices prices = null)
        {
            prices ??= new BuildCardPrices(DefaultPrices.List);
            Root = asset.Instantiate();
            Root.name = "apartment-picker-root";
            Root.pickingMode = PickingMode.Ignore;
            Root.style.flexGrow = 0;
            Cards = Root.Q("apartment-picker-cards");
            foreach (var design in designs)
            {
                var chosen = design;
                var data = new BuildCardData(ElementPrefix, KeyOf(design), NameOf(design), design.Id, BuildCardCategory.Accommodation, new[]
                {
                    new BuildCardFact("guests", GuestsText(design)),
                    new BuildCardFact("size", SizeText(design)),
                    new BuildCardFact("services", ServiceItems(design), design.IsHotel ? HotelAddOnsText : NoServicesText),
                }, PriceOf(design, prices));
                var card = new BuildCard(data, () => Choose(chosen));
                SectionCards(design.Type).Add(card.Root);
                _cards.Add(card.Root);
                _buildCards.Add(card);
                _byKey.Add(data.Key, card);
            }

            CancelButton = Root.Q<Button>("apartment-picker-cancel");
            CancelButton.clicked += () => Cancelled?.Invoke();
            BuildCardGrid.Wire(Root, () => _cards.ConvertAll(c => (VisualElement)c), CancelButton, Root.Q<ScrollView>("apartment-picker-scroll"));
        }

        public VisualElement Root { get; }

        /// <summary>The scrolling content: one section per type (heading and its wrapping row of cards).</summary>
        public VisualElement Cards { get; }

        /// <summary>Every card, in the order shown.</summary>
        public IReadOnlyList<Button> AllCards => _cards;

        /// <summary>Every build card, in the order shown.</summary>
        public IReadOnlyList<BuildCard> BuildCards => _buildCards;

        public Button CancelButton { get; }

        public event Action<AccommodationDesign> Chosen;

        public event Action Cancelled;

        /// <summary>Raised when the player chooses Open Research on a locked card (research-locks "Open Research").</summary>
        public event Action OpenResearchRequested;

        /// <summary>The section of <paramref name="type"/> (its heading and card row), or null when it has no design.</summary>
        public VisualElement SectionOf(AccommodationType type) => _sections.TryGetValue(type, out var s) ? s : null;

        /// <summary>The section heading text: Apartments, Chalets, Guesthouses, Hostels.</summary>
        public static string HeadingOf(AccommodationType type) => type + "s";

        /// <summary>Whether <paramref name="design"/>'s card is locked (choosing it does nothing).</summary>
        public bool IsLocked(in AccommodationDesign design) => BuildCardOf(design)?.IsLocked ?? false;

        /// <summary>
        /// Shows <paramref name="design"/> locked (research-locks "Locked items are shown, not hidden"; game-research-tree
        /// locks the Luxurious apartments): a lock icon, "Requires research: …" and an Open Research button.
        /// </summary>
        public void SetLocked(in AccommodationDesign design, string projectName)
        {
            var card = BuildCardOf(design);
            if (card == null || card.IsLocked)
            {
                return;
            }

            card.SetLocked(Mogul.UI.Build.TowLift.TowLiftTypePicker.RequiresText(projectName), () => OpenResearchRequested?.Invoke());
        }

        /// <summary>Clears <paramref name="design"/>'s lock in place (research-locks "Pickers update on invention").</summary>
        public void SetUnlocked(in AccommodationDesign design)
        {
            var card = BuildCardOf(design);
            if (card != null && card.IsLocked)
            {
                card.SetUnlocked();
            }
        }

        /// <summary>Marks the cards the player can't afford with <paramref name="balanceTaler"/> (build-cards "Affordability").</summary>
        public void ApplyBalance(long balanceTaler)
        {
            foreach (var card in _buildCards)
            {
                card.ApplyBalance(balanceTaler);
            }
        }

        private void Choose(AccommodationDesign design)
        {
            if (!IsLocked(design))
            {
                Chosen?.Invoke(design);
            }
        }

        public Button CardOf(in AccommodationDesign design) => BuildCardOf(design)?.Root;

        public BuildCard BuildCardOf(in AccommodationDesign design) => BuildCardOf(KeyOf(design));

        /// <summary>The build card with element key <paramref name="key"/> ("large-luxurious", "hostel-medium"), or null.</summary>
        public BuildCard BuildCardOf(string key) => _byKey.TryGetValue(key, out var card) ? card : null;

        private VisualElement SectionCards(AccommodationType type)
        {
            if (!_sections.TryGetValue(type, out var section))
            {
                var key = HeadingOf(type).ToLowerInvariant();
                section = new VisualElement { name = "accommodation-section-" + key };
                section.AddToClassList("apartment-picker__section");
                section.Add(Line("accommodation-heading-" + key, HeadingOf(type), "apartment-picker__heading"));
                var row = new VisualElement { name = "accommodation-cards-" + key };
                row.AddToClassList("build-card-row");
                section.Add(row);
                Cards.Add(section);
                _sections.Add(type, section);
            }

            return section.Q(className: "build-card-row");
        }

        private static AccommodationDesign[] Wrap(IReadOnlyList<ApartmentDesign> designs)
        {
            var list = new AccommodationDesign[designs.Count];
            for (var i = 0; i < list.Length; i++)
            {
                list[i] = designs[i];
            }

            return list;
        }

        // --- card texts -------------------------------------------------------------------------------------------

        /// <summary>
        /// The card price: the design's build cost; for a hotel the smallest layout's, shown as "from Tl …"
        /// (hotel-build-tool "Hotel cards in the accommodation choice").
        /// </summary>
        public static CardPrice? PriceOf(in AccommodationDesign design, BuildCardPrices prices)
        {
            var price = prices.TryBuilding(design.Id);
            return design.IsHotel && price.HasValue ? new CardPrice(price.Value.Taler, true) : price;
        }

        /// <summary>
        /// Element-name key: "small-regular", "large-luxurious" for apartments; "chalet-small", "hostel-large" for lodging;
        /// "hotel-small-regular" for hotels.
        /// </summary>
        public static string KeyOf(in AccommodationDesign design) =>
            design.IsApartment ? KeyOf(design.Apartment) : design.IsHotel ? KeyOf(design.Hotel) : KeyOf(design.Lodging);

        public static string KeyOf(in HotelDesign design) =>
            $"hotel-{design.Size.ToString().ToLowerInvariant()}-{design.Variant.ToString().ToLowerInvariant()}";

        public static string KeyOf(in ApartmentDesign design) =>
            $"{design.Size.ToString().ToLowerInvariant()}-{design.Variant.ToString().ToLowerInvariant()}";

        public static string KeyOf(in LodgingDesign design) =>
            $"{design.Type.ToString().ToLowerInvariant()}-{design.Size.ToString().ToLowerInvariant()}";

        /// <summary>"Regular Small", "Luxurious Large" for apartments; "Small chalet", "Medium hostel" for lodging.</summary>
        public static string NameOf(in AccommodationDesign design) =>
            design.IsApartment ? NameOf(design.Apartment) : design.IsHotel ? NameOf(design.Hotel) : NameOf(design.Lodging);

        /// <summary>"Small Regular hotel", "Large Luxurious hotel".</summary>
        public static string NameOf(in HotelDesign design) => $"{design.Size} {design.Variant} hotel";

        public static string NameOf(in ApartmentDesign design) => $"{design.Variant} {design.Size}";

        public static string NameOf(in LodgingDesign design) => $"{design.Size} {design.Type.ToString().ToLowerInvariant()}";

        /// <summary>"6 guests"; a hotel's smallest layout as a starting value, "from 36 guests".</summary>
        public static string GuestsText(in AccommodationDesign design) => (design.IsHotel ? "from " : string.Empty) + Guests(design.MaxGuests);

        public static string GuestsText(in ApartmentDesign design) => Guests(design.MaxGuests);

        /// <summary>Every level, the Luxurious apartment garage included.</summary>
        public static string LevelsText(in AccommodationDesign design) => design.IsHotel ? Stories(design.Levels) : Levels(design.Levels);

        public static string LevelsText(in ApartmentDesign design) => Levels(design.TotalLevels);

        public static string FootprintText(in AccommodationDesign design) => Footprint(design.FootprintM.x, design.FootprintM.y);

        public static string FootprintText(in ApartmentDesign design) => Footprint(design.FootprintM.x, design.FootprintM.y);

        /// <summary>The card's second fact: "4 levels · 15 × 11 m", with " · Valley only" or " · Valley and mountain" for lodging.</summary>
        public static string SizeText(in AccommodationDesign design)
        {
            var text = LevelsText(design) + " · " + FootprintText(design);
            return design.IsLodging ? text + " · " + RegionText(design.Lodging)
                : design.IsHotel ? text + " · " + ValleyOnlyText // hotels stand in the valley (hotel-placement)
                : text;
        }

        public static string ServicesText(in AccommodationDesign design) =>
            design.IsApartment ? ServicesText(design.Apartment) : design.IsHotel ? HotelAddOnsText : ServicesText(design.Lodging);

        /// <summary>The included services in a fixed order, e.g. "Sauna, extra bathroom, breakfast".</summary>
        public static string ServicesText(in ApartmentDesign design) => Sentence(ServiceItems(design));

        /// <summary>The included services of a lodging type, e.g. "Shared kitchen, common room".</summary>
        public static string ServicesText(in LodgingDesign design) => Sentence(ServiceItems(design));

        /// <summary>The included service names in their fixed order, lower case ("sauna", "extra bathroom").</summary>
        public static IReadOnlyList<string> ServiceItems(in AccommodationDesign design) =>
            design.IsApartment ? ServiceItems(design.Apartment) : design.IsHotel ? Array.Empty<string>() : ServiceItems(design.Lodging);

        public static IReadOnlyList<string> ServiceItems(in ApartmentDesign design)
        {
            var names = new List<string>();
            foreach (var (service, name) in ServiceNames)
            {
                if ((design.IncludedServices & service) != 0)
                {
                    names.Add(name);
                }
            }

            return names;
        }

        public static IReadOnlyList<string> ServiceItems(in LodgingDesign design)
        {
            var names = new List<string>();
            foreach (var (service, name) in LodgingServiceNames)
            {
                if ((design.IncludedServices & service) != 0)
                {
                    names.Add(name);
                }
            }

            return names;
        }

        /// <summary>"Valley only" or "Valley and mountain".</summary>
        public static string RegionText(in LodgingDesign design) => design.ValleyOnly ? ValleyOnlyText : ValleyAndMountainText;

        /// <summary>Focuses the first card (for keyboard and controller players).</summary>
        public void Focus()
        {
            if (_cards.Count > 0)
            {
                _cards[0].Focus();
            }
        }

        private static string Guests(int guests) => guests == 1 ? "1 guest" : $"{guests} guests";

        private static string Levels(int levels) => levels == 1 ? "1 level" : $"{levels} levels";

        private static string Stories(int stories) => stories == 1 ? "1 story" : $"{stories} stories";

        private static string Footprint(float x, float z) => $"{x.ToString("0.#", Figures)} × {z.ToString("0.#", Figures)} m";

        private static string Sentence(IReadOnlyList<string> names)
        {
            if (names.Count == 0)
            {
                return NoServicesText;
            }

            var text = string.Join(", ", names);
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private static Label Line(string name, string text, string style)
        {
            var label = new Label(text) { name = name };
            label.AddToClassList(style);
            return label;
        }
    }
}
