using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Accommodation;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Lodging;
using UnityEngine.UIElements;

namespace Mogul.UI.Build.Apartment
{
    /// <summary>
    /// The accommodation choice (spec apartment-build-tool, "Choose one of all apartment designs";
    /// game-play-chalets-guesthouses-hostels design §3): a scrolling list with the sections Apartments, Chalets,
    /// Guesthouses and Hostels, a card per design in catalogue order with its name, guests, levels, footprint and included
    /// services (lodging cards also where it may stand), and Cancel. Cards are buttons, so a click, a tap and keyboard
    /// Submit all choose. (The class keeps its apartment name so scenes and tests keep their references.)
    /// </summary>
    public sealed class ApartmentDesignPicker
    {
        public const string ValleyOnlyText = "Valley only";
        public const string ValleyAndMountainText = "Valley and mountain";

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
        private readonly Dictionary<AccommodationType, VisualElement> _sections = new Dictionary<AccommodationType, VisualElement>();

        /// <summary>Apartments only (the apartment catalogue), as before lodging existed.</summary>
        public ApartmentDesignPicker(VisualTreeAsset asset, IReadOnlyList<ApartmentDesign> designs)
            : this(asset, Wrap(designs))
        {
        }

        public ApartmentDesignPicker(VisualTreeAsset asset, IReadOnlyList<AccommodationDesign> designs)
        {
            Root = asset.Instantiate();
            Root.name = "apartment-picker-root";
            Root.pickingMode = PickingMode.Ignore;
            Root.style.flexGrow = 0;
            Cards = Root.Q("apartment-picker-cards");
            foreach (var design in designs)
            {
                var chosen = design;
                var card = new Button(() => Choose(chosen)) { name = "apartment-card-" + KeyOf(design) };
                card.AddToClassList("mogul-button");
                card.AddToClassList("apartment-picker__card");
                card.Add(Line("apartment-card-name", NameOf(design), "apartment-picker__name"));
                card.Add(Line("apartment-card-guests", GuestsText(design), "body"));
                card.Add(Line("apartment-card-levels", LevelsText(design), "body"));
                card.Add(Line("apartment-card-footprint", FootprintText(design), "body"));
                card.Add(Line("apartment-card-services", ServicesText(design), "body"));
                if (design.IsLodging)
                {
                    card.Add(Line("apartment-card-region", RegionText(design.Lodging), "body"));
                }

                SectionCards(design.Type).Add(card);
                _cards.Add(card);
            }

            CancelButton = Root.Q<Button>("apartment-picker-cancel");
            CancelButton.clicked += () => Cancelled?.Invoke();
        }

        public VisualElement Root { get; }

        /// <summary>The scrolling content: one section per type (heading and its cards).</summary>
        public VisualElement Cards { get; }

        /// <summary>Every card, in the order shown.</summary>
        public IReadOnlyList<Button> AllCards => _cards;

        public Button CancelButton { get; }

        public event Action<AccommodationDesign> Chosen;

        public event Action Cancelled;

        /// <summary>Raised when the player chooses Open Research on a locked card (research-locks "Open Research").</summary>
        public event Action OpenResearchRequested;

        private readonly HashSet<string> _locked = new HashSet<string>();

        /// <summary>The section of <paramref name="type"/> (its heading and card row), or null when it has no design.</summary>
        public VisualElement SectionOf(AccommodationType type) => _sections.TryGetValue(type, out var s) ? s : null;

        /// <summary>The section heading text: Apartments, Chalets, Guesthouses, Hostels.</summary>
        public static string HeadingOf(AccommodationType type) => type + "s";

        /// <summary>Whether <paramref name="design"/>'s card is locked (choosing it does nothing).</summary>
        public bool IsLocked(in AccommodationDesign design) => _locked.Contains(KeyOf(design));

        /// <summary>
        /// Shows <paramref name="design"/> locked (research-locks "Locked items are shown, not hidden"; game-research-tree
        /// locks the Luxurious apartments): a lock icon, "Requires research: …" and an Open Research button.
        /// </summary>
        public void SetLocked(in AccommodationDesign design, string projectName)
        {
            var card = CardOf(design);
            if (!_locked.Add(KeyOf(design)))
            {
                return;
            }

            card.AddToClassList("apartment-picker__card--locked");
            var row = new VisualElement { name = "apartment-card-lock-row" };
            row.AddToClassList("apartment-picker__lock-row");
            var icon = new VisualElement { name = "apartment-card-lock" };
            icon.AddToClassList("apartment-picker__lock");
            row.Add(icon);
            row.Add(Line("apartment-card-requires", Mogul.UI.Build.TowLift.TowLiftTypePicker.RequiresText(projectName), "apartment-picker__requires"));
            card.Add(row);
            var open = new Button(() => OpenResearchRequested?.Invoke()) { name = "apartment-card-open-research", text = "Open Research" };
            open.AddToClassList("mogul-button");
            open.AddToClassList("apartment-picker__open-research");
            card.Add(open);
        }

        private void Choose(AccommodationDesign design)
        {
            if (!IsLocked(design))
            {
                Chosen?.Invoke(design);
            }
        }

        public Button CardOf(in AccommodationDesign design) => Root.Q<Button>("apartment-card-" + KeyOf(design));

        private VisualElement SectionCards(AccommodationType type)
        {
            if (!_sections.TryGetValue(type, out var section))
            {
                var key = HeadingOf(type).ToLowerInvariant();
                section = new VisualElement { name = "accommodation-section-" + key };
                section.AddToClassList("apartment-picker__section");
                section.Add(Line("accommodation-heading-" + key, HeadingOf(type), "apartment-picker__heading"));
                var row = new VisualElement { name = "accommodation-cards-" + key };
                row.AddToClassList("apartment-picker__cards");
                section.Add(row);
                Cards.Add(section);
                _sections.Add(type, section);
            }

            return section.Q(className: "apartment-picker__cards");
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

        /// <summary>Element-name key: "small-regular", "large-luxurious" for apartments; "chalet-small", "hostel-large" for lodging.</summary>
        public static string KeyOf(in AccommodationDesign design) => design.IsApartment ? KeyOf(design.Apartment) : KeyOf(design.Lodging);

        public static string KeyOf(in ApartmentDesign design) =>
            $"{design.Size.ToString().ToLowerInvariant()}-{design.Variant.ToString().ToLowerInvariant()}";

        public static string KeyOf(in LodgingDesign design) =>
            $"{design.Type.ToString().ToLowerInvariant()}-{design.Size.ToString().ToLowerInvariant()}";

        /// <summary>"Regular Small", "Luxurious Large" for apartments; "Small chalet", "Medium hostel" for lodging.</summary>
        public static string NameOf(in AccommodationDesign design) => design.IsApartment ? NameOf(design.Apartment) : NameOf(design.Lodging);

        public static string NameOf(in ApartmentDesign design) => $"{design.Variant} {design.Size}";

        public static string NameOf(in LodgingDesign design) => $"{design.Size} {design.Type.ToString().ToLowerInvariant()}";

        public static string GuestsText(in AccommodationDesign design) => Guests(design.MaxGuests);

        public static string GuestsText(in ApartmentDesign design) => Guests(design.MaxGuests);

        /// <summary>Every level, the Luxurious apartment garage included.</summary>
        public static string LevelsText(in AccommodationDesign design) => Levels(design.Levels);

        public static string LevelsText(in ApartmentDesign design) => Levels(design.TotalLevels);

        public static string FootprintText(in AccommodationDesign design) => Footprint(design.FootprintM.x, design.FootprintM.y);

        public static string FootprintText(in ApartmentDesign design) => Footprint(design.FootprintM.x, design.FootprintM.y);

        public static string ServicesText(in AccommodationDesign design) => design.IsApartment ? ServicesText(design.Apartment) : ServicesText(design.Lodging);

        /// <summary>The included services in a fixed order, e.g. "Sauna, extra bathroom, breakfast".</summary>
        public static string ServicesText(in ApartmentDesign design)
        {
            var names = new List<string>();
            foreach (var (service, name) in ServiceNames)
            {
                if ((design.IncludedServices & service) != 0)
                {
                    names.Add(name);
                }
            }

            return Sentence(names);
        }

        /// <summary>The included services of a lodging type, e.g. "Shared kitchen, common room".</summary>
        public static string ServicesText(in LodgingDesign design)
        {
            var names = new List<string>();
            foreach (var (service, name) in LodgingServiceNames)
            {
                if ((design.IncludedServices & service) != 0)
                {
                    names.Add(name);
                }
            }

            return Sentence(names);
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

        private static string Footprint(float x, float z) => $"{x.ToString("0.#", Figures)} × {z.ToString("0.#", Figures)} m";

        private static string Sentence(List<string> names)
        {
            if (names.Count == 0)
            {
                return "No extra services";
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
