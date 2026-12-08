using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Gondola;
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
            : this(asset, types, Array.Empty<GondolaLiftType>())
        {
        }

        /// <summary>The lift type choice: the tow lifts, then the gondolas, then the cable cars (gondola and cable car tow-lift-build-tool specs).</summary>
        public TowLiftTypePicker(VisualTreeAsset asset, IReadOnlyList<TowLiftType> types, IReadOnlyList<GondolaLiftType> gondolas,
            IReadOnlyList<CableCarType> cableCars = null)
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

            foreach (var gondola in gondolas)
            {
                var chosen = gondola;
                var key = KeyOf(gondola);
                var card = new Button(() => ChooseGondola(chosen)) { name = "tow-card-" + key };
                card.AddToClassList("mogul-button");
                card.AddToClassList("tow-picker__card");
                var icon = new Label("▣") { name = "tow-card-icon" };
                icon.AddToClassList("tow-picker__icon");
                icon.AddToClassList("tow-picker__icon--gondola");
                card.Add(icon);
                var text = new VisualElement();
                text.AddToClassList("tow-picker__text");
                text.Add(Line("tow-card-name", gondola.DisplayName, "tow-picker__name"));
                text.Add(Line("tow-card-riders", RidersText(gondola), "body"));
                text.Add(Line("tow-card-capacity", CapacityText(gondola), "body"));
                text.Add(Line("tow-card-length", LengthText(gondola), "body"));
                card.Add(text);
                _texts[key] = text;
                cards.Add(card);
            }

            AddCableCarCards(cards, cableCars ?? Array.Empty<CableCarType>());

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

        // --- gondolas (gondola tow-lift-build-tool spec) -----------------------------------------------------------

        /// <summary>The caption of a gondola card that research has not unlocked yet.</summary>
        public const string NeedsResearchText = "Needs research";

        /// <summary>Raised when an unlocked gondola card is chosen.</summary>
        public event Action<GondolaLiftType> GondolaChosen;

        public bool IsLocked(in GondolaLiftType type) => _locked.Contains(KeyOf(type));

        /// <summary>Chooses a gondola type, as its card does; does nothing while it is locked.</summary>
        public void ChooseGondola(GondolaLiftType type)
        {
            if (!IsLocked(type))
            {
                GondolaChosen?.Invoke(type);
            }
        }

        /// <summary>Shows a gondola card disabled with the "Needs research" caption, a lock icon and Open Research.</summary>
        public void SetLocked(in GondolaLiftType type)
        {
            var key = KeyOf(type);
            var card = CardOf(type);
            var text = _texts[key];
            if (!_locked.Add(key))
            {
                return;
            }

            card.AddToClassList("tow-picker__card--locked");
            card.AddToClassList("tow-picker__card--disabled");
            var row = new VisualElement { name = "tow-card-lock-row" };
            row.AddToClassList("tow-picker__lock-row");
            var icon = new VisualElement { name = "tow-card-lock" };
            icon.AddToClassList("tow-picker__lock");
            row.Add(icon);
            row.Add(Line("tow-card-requires", NeedsResearchText, "tow-picker__requires"));
            text.Add(row);
            var open = new Button(() => OpenResearchRequested?.Invoke()) { name = "tow-card-open-research", text = "Open Research" };
            open.AddToClassList("mogul-button");
            open.AddToClassList("tow-picker__open-research");
            text.Add(open);
        }

        public void SetUnlocked(in GondolaLiftType type)
        {
            var key = KeyOf(type);
            if (!_locked.Remove(key))
            {
                return;
            }

            var card = CardOf(type);
            card.RemoveFromClassList("tow-picker__card--locked");
            card.RemoveFromClassList("tow-picker__card--disabled");
            _texts[key].Q("tow-card-lock-row")?.RemoveFromHierarchy();
            _texts[key].Q("tow-card-open-research")?.RemoveFromHierarchy();
        }

        /// <summary>
        /// Locks or unlocks every gondola and cable car card by <paramref name="unlocks"/> (gondola task 1.2, cable car
        /// task 7.1); <paramref name="researchName"/> names the research a cable car needs (default "Cable car").
        /// </summary>
        public void ApplyUnlocks(Mogul.Simulation.Lifts.ILiftUnlocks unlocks, Func<string, string> researchName = null)
        {
            foreach (var car in CableCarCatalogue.All)
            {
                if (CardOf(car) == null)
                {
                    continue;
                }

                if (unlocks.IsUnlocked(car.Id))
                {
                    SetUnlocked(car);
                }
                else
                {
                    SetLocked(car, researchName?.Invoke(car.ResearchId) ?? CableCarResearchName);
                }
            }

            foreach (var gondola in GondolaLiftCatalogue.All)
            {
                if (CardOf(gondola) == null)
                {
                    continue;
                }

                if (unlocks.IsUnlocked(gondola.Id))
                {
                    SetUnlocked(gondola);
                }
                else
                {
                    SetLocked(gondola);
                }
            }
        }

        public Button CardOf(in GondolaLiftType type) => Root.Q<Button>("tow-card-" + KeyOf(type));

        public static string KeyOf(in GondolaLiftType type) => type.Id == GondolaLiftCatalogue.Gondola8Id ? "gondola-8" : "gondola-10";

        public static string RidersText(in GondolaLiftType type) => $"{type.Seats} riders per cabin";

        public static string CapacityText(in GondolaLiftType type) =>
            $"{GondolaLiftFigures.NominalCapacity(type).ToString("N0", Figures)} skiers per hour";

        public static string LengthText(in GondolaLiftType type) =>
            $"{type.MinLength.ToString("N0", Figures)}–{type.MaxLength.ToString("N0", Figures)} m long";

        // --- cable cars (cable car tow-lift-build-tool spec) -------------------------------------------------------

        /// <summary>The length a cable car card's capacity is shown for (m): capacity depends on the length.</summary>
        public const float CableCarCardLength = 2000f;

        /// <summary>The research a locked cable car names when the research tree has no name for it.</summary>
        public const string CableCarResearchName = "Cable car";

        /// <summary>Raised when an unlocked cable car card is chosen.</summary>
        public event Action<CableCarType> CableCarChosen;

        private void AddCableCarCards(VisualElement cards, IReadOnlyList<CableCarType> cableCars)
        {
            foreach (var car in cableCars)
            {
                var chosen = car;
                var key = KeyOf(car);
                var card = new Button(() => ChooseCableCar(chosen)) { name = "tow-card-" + key };
                card.AddToClassList("mogul-button");
                card.AddToClassList("tow-picker__card");
                var icon = new Label("◧") { name = "tow-card-icon" };
                icon.AddToClassList("tow-picker__icon");
                icon.AddToClassList("tow-picker__icon--cablecar");
                card.Add(icon);
                var text = new VisualElement();
                text.AddToClassList("tow-picker__text");
                text.Add(Line("tow-card-name", car.DisplayName, "tow-picker__name"));
                text.Add(Line("tow-card-riders", RidersText(car), "body"));
                text.Add(Line("tow-card-capacity", CapacityText(car), "body"));
                text.Add(Line("tow-card-length", LengthText(car), "body"));
                card.Add(text);
                _texts[key] = text;
                cards.Add(card);
            }
        }

        public bool IsLocked(in CableCarType type) => _locked.Contains(KeyOf(type));

        /// <summary>Chooses a cable car type, as its card does; does nothing while it is locked.</summary>
        public void ChooseCableCar(CableCarType type)
        {
            if (!IsLocked(type))
            {
                CableCarChosen?.Invoke(type);
            }
        }

        /// <summary>Shows a cable car card locked: a lock icon, "Requires research: <name>" and Open Research.</summary>
        public void SetLocked(in CableCarType type, string projectName)
        {
            var key = KeyOf(type);
            var text = _texts[key];
            text.Q("tow-card-lock-row")?.RemoveFromHierarchy();
            text.Q("tow-card-open-research")?.RemoveFromHierarchy();
            _locked.Add(key);
            CardOf(type).AddToClassList("tow-picker__card--locked");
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

        public void SetUnlocked(in CableCarType type)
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

        public Button CardOf(in CableCarType type) => Root.Q<Button>("tow-card-" + KeyOf(type));

        public static string KeyOf(in CableCarType type) => "cablecar-" + type.CabinSize;

        public static string RidersText(in CableCarType type) => $"{type.CabinSize} riders per cabin";

        /// <summary>The capacity of a 2,000 m cabin path at full speed, labelled "at 2 km".</summary>
        public static string CapacityText(in CableCarType type) =>
            $"{CableCarProfile.Capacity(type.CabinSize, CableCarCardLength, type.MaxSpeed).ToString("N0", Figures)} skiers per hour at 2 km";

        public static string LengthText(in CableCarType type) =>
            $"{type.MinLength.ToString("N0", Figures)}–{type.MaxLength.ToString("N0", Figures)} m long";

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
