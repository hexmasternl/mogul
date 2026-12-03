using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Lifts.Tow;
using UnityEngine.UIElements;

namespace Mogul.UI.Build.TowLift
{
    /// <summary>
    /// The tow lift type choice (spec "Start from the build menu"): a card per type with its icon, name, riders
    /// per carrier, capacity at full speed and length range, and Cancel. Cards are buttons, so a click, a tap and
    /// keyboard Submit all choose.
    /// </summary>
    public sealed class TowLiftTypePicker
    {
        private static readonly CultureInfo Figures = CultureInfo.GetCultureInfo("en-GB");

        public TowLiftTypePicker(VisualTreeAsset asset, IReadOnlyList<TowLiftType> types)
        {
            Root = asset.Instantiate();
            Root.name = "tow-picker-root";
            Root.pickingMode = PickingMode.Ignore;
            Root.style.flexGrow = 0;
            var cards = Root.Q("tow-picker-cards");
            foreach (var type in types)
            {
                var chosen = type;
                var card = new Button(() => Chosen?.Invoke(chosen)) { name = "tow-card-" + KeyOf(type) };
                card.AddToClassList("mogul-button");
                card.AddToClassList("tow-picker__card");
                var icon = new Label(type.Id == TowLiftCatalogue.ButtonId ? "●" : "T") { name = "tow-card-icon" };
                icon.AddToClassList("tow-picker__icon");
                icon.AddToClassList("tow-picker__icon--" + KeyOf(type));
                card.Add(icon);
                var text = new VisualElement();
                text.AddToClassList("tow-picker__text");
                text.Add(Line("tow-card-name", type.DisplayName, "tow-picker__name"));
                text.Add(Line("tow-card-riders", RidersText(type), "body"));
                text.Add(Line("tow-card-capacity", CapacityText(type), "body"));
                text.Add(Line("tow-card-length", LengthText(type), "body"));
                card.Add(text);
                cards.Add(card);
            }

            CancelButton = Root.Q<Button>("tow-picker-cancel");
            CancelButton.clicked += () => Cancelled?.Invoke();
        }

        public VisualElement Root { get; }

        public Button CancelButton { get; }

        public event Action<TowLiftType> Chosen;

        public event Action Cancelled;

        public Button CardOf(in TowLiftType type) => Root.Q<Button>("tow-card-" + KeyOf(type));

        public static string KeyOf(in TowLiftType type) => type.Id == TowLiftCatalogue.ButtonId ? "button" : "tbar";

        public static string RidersText(in TowLiftType type) =>
            type.RidersPerCarrier == 1 ? "1 rider per carrier" : $"{type.RidersPerCarrier} riders per carrier";

        public static string CapacityText(in TowLiftType type) =>
            $"{TowLiftFigures.NominalCapacity(type).ToString("N0", Figures)} skiers per hour";

        public static string LengthText(in TowLiftType type) =>
            $"{type.MinLength.ToString("N0", Figures)}–{type.MaxLength.ToString("N0", Figures)} m long";

        /// <summary>Focuses the first card (for keyboard and controller players).</summary>
        public void Focus() => Root.Q("tow-picker-cards")[0].Focus();

        private static Label Line(string name, string text, string style)
        {
            var label = new Label(text) { name = name };
            label.AddToClassList(style);
            return label;
        }
    }
}
