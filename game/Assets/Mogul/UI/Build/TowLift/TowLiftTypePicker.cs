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
                var card = new Button(() => Choose(chosen)) { name = "tow-card-" + KeyOf(type) };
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
                _texts[KeyOf(type)] = text;
                cards.Add(card);
            }

            CancelButton = Root.Q<Button>("tow-picker-cancel");
            CancelButton.clicked += () => Cancelled?.Invoke();
        }

        public VisualElement Root { get; }

        public Button CancelButton { get; }

        public event Action<TowLiftType> Chosen;

        public event Action Cancelled;

        /// <summary>Raised when the player chooses Open Research on a locked card (research-locks "Open Research").</summary>
        public event Action OpenResearchRequested;

        private readonly Dictionary<string, VisualElement> _texts = new Dictionary<string, VisualElement>();
        private readonly HashSet<string> _locked = new HashSet<string>();

        /// <summary>Whether <paramref name="type"/>'s card is locked (choosing it does nothing).</summary>
        public bool IsLocked(in TowLiftType type) => _locked.Contains(KeyOf(type));

        /// <summary>The "Requires research: …" text for a project name.</summary>
        public static string RequiresText(string projectName) => "Requires research: " + projectName;

        /// <summary>
        /// Shows <paramref name="type"/> locked (research-locks "Locked items are shown, not hidden"): a lock icon, the
        /// reason in text and an Open Research button; the card body no longer chooses the type.
        /// </summary>
        public void SetLocked(in TowLiftType type, string projectName)
        {
            var key = KeyOf(type);
            var card = CardOf(type);
            var text = _texts[key];
            text.Q("tow-card-lock-row")?.RemoveFromHierarchy();
            text.Q("tow-card-open-research")?.RemoveFromHierarchy();
            _locked.Add(key);
            card.AddToClassList("tow-picker__card--locked");
            var row = new VisualElement { name = "tow-card-lock-row" };
            row.AddToClassList("tow-picker__lock-row");
            var icon = new VisualElement { name = "tow-card-lock" };
            icon.AddToClassList("tow-picker__lock");
            row.Add(icon);
            row.Add(Line("tow-card-requires", RequiresText(projectName), "tow-picker__requires"));
            text.Add(row);
            var open = new Button(() => OpenResearchRequested?.Invoke()) { name = "tow-card-open-research", text = "Open Research" };
            open.AddToClassList("mogul-button");
            open.AddToClassList("tow-picker__open-research");
            text.Add(open);
        }

        /// <summary>Unlocks a card in place (research-locks "Pickers update on invention").</summary>
        public void SetUnlocked(in TowLiftType type)
        {
            var key = KeyOf(type);
            if (!_locked.Remove(key))
            {
                return;
            }

            CardOf(type).RemoveFromClassList("tow-picker__card--locked");
            _texts[key].Q("tow-card-lock-row")?.RemoveFromHierarchy();
            _texts[key].Q("tow-card-open-research")?.RemoveFromHierarchy();
        }

        private void Choose(TowLiftType type)
        {
            if (!IsLocked(type))
            {
                Chosen?.Invoke(type);
            }
        }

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
