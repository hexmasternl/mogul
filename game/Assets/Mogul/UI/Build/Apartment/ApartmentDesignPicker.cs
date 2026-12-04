using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Accommodation.Apartments;
using UnityEngine.UIElements;

namespace Mogul.UI.Build.Apartment
{
    /// <summary>
    /// The apartment design choice (spec apartment-build-tool, "Choose one of all apartment designs"): a card per
    /// design in catalogue order with its name, guests, levels, footprint and included services, and Cancel. Cards
    /// are buttons, so a click, a tap and keyboard Submit all choose.
    /// </summary>
    public sealed class ApartmentDesignPicker
    {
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

        public ApartmentDesignPicker(VisualTreeAsset asset, IReadOnlyList<ApartmentDesign> designs)
        {
            Root = asset.Instantiate();
            Root.name = "apartment-picker-root";
            Root.pickingMode = PickingMode.Ignore;
            Root.style.flexGrow = 0;
            Cards = Root.Q("apartment-picker-cards");
            foreach (var design in designs)
            {
                var chosen = design;
                var card = new Button(() => Chosen?.Invoke(chosen)) { name = "apartment-card-" + KeyOf(design) };
                card.AddToClassList("mogul-button");
                card.AddToClassList("apartment-picker__card");
                card.Add(Line("apartment-card-name", NameOf(design), "apartment-picker__name"));
                card.Add(Line("apartment-card-guests", GuestsText(design), "body"));
                card.Add(Line("apartment-card-levels", LevelsText(design), "body"));
                card.Add(Line("apartment-card-footprint", FootprintText(design), "body"));
                card.Add(Line("apartment-card-services", ServicesText(design), "body"));
                Cards.Add(card);
            }

            CancelButton = Root.Q<Button>("apartment-picker-cancel");
            CancelButton.clicked += () => Cancelled?.Invoke();
        }

        public VisualElement Root { get; }

        public VisualElement Cards { get; }

        public Button CancelButton { get; }

        public event Action<ApartmentDesign> Chosen;

        public event Action Cancelled;

        public Button CardOf(in ApartmentDesign design) => Root.Q<Button>("apartment-card-" + KeyOf(design));

        /// <summary>Element-name key: "small-regular", "large-luxurious", …</summary>
        public static string KeyOf(in ApartmentDesign design) =>
            $"{design.Size.ToString().ToLowerInvariant()}-{design.Variant.ToString().ToLowerInvariant()}";

        /// <summary>"Regular Small", "Luxurious Large", …</summary>
        public static string NameOf(in ApartmentDesign design) => $"{design.Variant} {design.Size}";

        public static string GuestsText(in ApartmentDesign design) =>
            design.MaxGuests == 1 ? "1 guest" : $"{design.MaxGuests} guests";

        /// <summary>Every level, the Luxurious garage included.</summary>
        public static string LevelsText(in ApartmentDesign design) =>
            design.TotalLevels == 1 ? "1 level" : $"{design.TotalLevels} levels";

        public static string FootprintText(in ApartmentDesign design) =>
            $"{design.FootprintM.x.ToString("0.#", Figures)} × {design.FootprintM.y.ToString("0.#", Figures)} m";

        /// <summary>The included services in a fixed order, e.g. "sauna, extra bathroom, breakfast".</summary>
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

            if (names.Count == 0)
            {
                return "No extra services";
            }

            var text = string.Join(", ", names);
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        /// <summary>Focuses the first card (for keyboard and controller players).</summary>
        public void Focus() => Cards[0].Focus();

        private static Label Line(string name, string text, string style)
        {
            var label = new Label(text) { name = name };
            label.AddToClassList(style);
            return label;
        }
    }
}
