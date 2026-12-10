using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using UnityEngine.UIElements;

namespace Mogul.UI.Build.TowLift
{
    /// <summary>
    /// The lift type choice (spec tow-lift-build-tool "Start from the build menu", game-ui-build-cards task 4.1): a
    /// build card per type with its picture, name, riders per carrier, capacity at full speed, length range and "from"
    /// price, and Cancel. Cards are buttons, so a click, a tap and keyboard Submit all choose. Card parts keep the
    /// <c>tow-card-…</c> element names.
    /// </summary>
    public sealed class TowLiftTypePicker
    {
        public const string ElementPrefix = "tow-card-";

        private static readonly CultureInfo Figures = CultureInfo.GetCultureInfo("en-GB");

        private readonly Dictionary<string, BuildCard> _cards = new Dictionary<string, BuildCard>();
        private readonly List<BuildCard> _ordered = new List<BuildCard>();
        private readonly HashSet<string> _locked = new HashSet<string>();
        private readonly BuildCardPrices _prices;

        public TowLiftTypePicker(VisualTreeAsset asset, IReadOnlyList<TowLiftType> types)
            : this(asset, types, Array.Empty<GondolaLiftType>())
        {
        }

        /// <summary>
        /// The lift type choice from small to large (tow-lift-build-tool "Start from the build menu"): the tow lifts, the
        /// fixed-grip chairlifts, the detachables, the gondolas, then the cable cars.
        /// </summary>
        public TowLiftTypePicker(VisualTreeAsset asset, IReadOnlyList<TowLiftType> types, IReadOnlyList<GondolaLiftType> gondolas,
            IReadOnlyList<CableCarType> cableCars = null, BuildCardPrices prices = null,
            IReadOnlyList<ChairLiftType> chairs = null, IReadOnlyList<DetachableLiftType> detachables = null)
        {
            _prices = prices ?? new BuildCardPrices(DefaultPrices.List);
            Root = asset.Instantiate();
            Root.name = "tow-picker-root";
            Root.pickingMode = PickingMode.Ignore;
            Root.style.flexGrow = 0;
            CardsParent = Root.Q("tow-picker-cards");
            foreach (var type in types)
            {
                var chosen = type;
                AddCard(KeyOf(type), type.DisplayName, type.Id,
                    RidersText(type), CapacityText(type), LengthText(type), type.MinLength, () => Choose(chosen));
            }

            foreach (var chair in chairs ?? Array.Empty<ChairLiftType>())
            {
                var chosen = chair;
                AddCard(KeyOf(chair), chair.DisplayName, chair.Id,
                    RidersText(chair), CapacityText(chair), LengthText(chair), chair.MinLength, () => ChooseChair(chosen));
            }

            foreach (var detachable in detachables ?? Array.Empty<DetachableLiftType>())
            {
                var chosen = detachable;
                AddCard(KeyOf(detachable), detachable.DisplayName, detachable.Id,
                    RidersText(detachable), CapacityText(detachable), LengthText(detachable), detachable.MinLength, () => ChooseDetachable(chosen));
            }

            foreach (var gondola in gondolas)
            {
                var chosen = gondola;
                AddCard(KeyOf(gondola), gondola.DisplayName, gondola.Id,
                    RidersText(gondola), CapacityText(gondola), LengthText(gondola), gondola.MinLength, () => ChooseGondola(chosen));
            }

            foreach (var car in cableCars ?? Array.Empty<CableCarType>())
            {
                var chosen = car;
                AddCard(KeyOf(car), car.DisplayName, car.Id,
                    RidersText(car), CapacityText(car), LengthText(car), car.MinLength, () => ChooseCableCar(chosen));
            }

            CancelButton = Root.Q<Button>("tow-picker-cancel");
            CancelButton.clicked += () => Cancelled?.Invoke();
            BuildCardGrid.Wire(Root, () => _ordered.ConvertAll(c => (VisualElement)c.Root), CancelButton, Root.Q<ScrollView>("tow-picker-scroll"));
        }

        public VisualElement Root { get; }

        /// <summary>The wrapping row the cards sit in.</summary>
        public VisualElement CardsParent { get; }

        /// <summary>Every card, in the order shown.</summary>
        public IReadOnlyList<BuildCard> Cards => _ordered;

        public Button CancelButton { get; }

        public event Action<TowLiftType> Chosen;

        public event Action Cancelled;

        /// <summary>Raised when the player chooses Open Research on a locked card (research-locks "Open Research").</summary>
        public event Action OpenResearchRequested;

        /// <summary>The build card of <paramref name="key"/> ("button", "gondola-8", "cablecar-100"), or null.</summary>
        public BuildCard BuildCardOf(string key) => _cards.TryGetValue(key, out var card) ? card : null;

        /// <summary>Refreshes every card's affordability against the balance (build-cards "Money comes in while open").</summary>
        public void ApplyBalance(long balanceTaler)
        {
            foreach (var card in _ordered)
            {
                card.ApplyBalance(balanceTaler);
            }
        }

        private void AddCard(string key, string name, string id, string riders, string capacity, string length, float minLength, Action choose)
        {
            var data = new BuildCardData(ElementPrefix, key, name, id, BuildCardCategory.Lift, new[]
            {
                new BuildCardFact("riders", riders),
                new BuildCardFact("capacity", capacity),
                new BuildCardFact("length", length),
            }, _prices.Prices.TryGetLift(id, out _) ? _prices.Lift(id, minLength) : (CardPrice?)null);
            var card = new BuildCard(data, choose);
            _cards[key] = card;
            _ordered.Add(card);
            CardsParent.Add(card.Root);
        }

        // --- tow lifts ------------------------------------------------------------------------------------------

        /// <summary>Whether <paramref name="type"/>'s card is locked (choosing it does nothing).</summary>
        public bool IsLocked(in TowLiftType type) => _locked.Contains(KeyOf(type));

        /// <summary>The "Requires research: …" text for a project name.</summary>
        public static string RequiresText(string projectName) => "Requires research: " + projectName;

        /// <summary>
        /// Shows <paramref name="type"/> locked (research-locks "Locked items are shown, not hidden"): a lock icon, the
        /// reason in text and an Open Research button; the card body no longer chooses the type.
        /// </summary>
        public void SetLocked(in TowLiftType type, string projectName) => Lock(KeyOf(type), RequiresText(projectName));

        /// <summary>Unlocks a card in place (research-locks "Pickers update on invention").</summary>
        public void SetUnlocked(in TowLiftType type) => Unlock(KeyOf(type));

        private void Choose(TowLiftType type)
        {
            if (!IsLocked(type))
            {
                Chosen?.Invoke(type);
            }
        }

        private void Lock(string key, string caption)
        {
            if (!_cards.TryGetValue(key, out var card))
            {
                return;
            }

            _locked.Add(key);
            card.SetLocked(caption, () => OpenResearchRequested?.Invoke());
        }

        private void Unlock(string key)
        {
            if (_locked.Remove(key) && _cards.TryGetValue(key, out var card))
            {
                card.SetUnlocked();
            }
        }

        // --- gondolas (gondola tow-lift-build-tool spec) -----------------------------------------------------------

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

        /// <summary>Shows a gondola card locked: a lock icon, "Requires research: <name>" and Open Research.</summary>
        public void SetLocked(in GondolaLiftType type, string projectName) => Lock(KeyOf(type), RequiresText(projectName));

        public void SetUnlocked(in GondolaLiftType type) => Unlock(KeyOf(type));

        /// <summary>The research a locked gondola names when the research tree has no name for it.</summary>
        public const string GondolaResearchName = "Gondola";

        /// <summary>
        /// Locks or unlocks every lift card by <paramref name="unlocks"/> with one caption, "Requires research: <project
        /// name>" (tow-lift-build-tool "Locked lift types", research-locks). <paramref name="projectName"/> maps a lift
        /// type id to the name of the project that still locks it; without one (or without an answer) the card names the
        /// gondola or cable car project, or the lift type itself.
        /// </summary>
        public void ApplyUnlocks(Mogul.Simulation.Lifts.ILiftUnlocks unlocks, Func<string, string> projectName = null)
        {
            foreach (var type in TowLiftCatalogue.All)
            {
                Apply(KeyOf(type), type.Id, type.DisplayName);
            }

            foreach (var chair in ChairLiftCatalogue.All)
            {
                Apply(KeyOf(chair), chair.Id, chair.DisplayName);
            }

            foreach (var detachable in DetachableLiftCatalogue.All)
            {
                Apply(KeyOf(detachable), detachable.Id, detachable.DisplayName);
            }

            foreach (var gondola in GondolaLiftCatalogue.All)
            {
                Apply(KeyOf(gondola), gondola.Id, GondolaResearchName);
            }

            foreach (var car in CableCarCatalogue.All)
            {
                Apply(KeyOf(car), car.Id, CableCarResearchName);
            }

            void Apply(string key, string id, string fallbackName)
            {
                if (!_cards.ContainsKey(key))
                {
                    return;
                }

                if (unlocks.IsUnlocked(id))
                {
                    Unlock(key);
                }
                else if (!_locked.Contains(key))
                {
                    Lock(key, RequiresText(projectName?.Invoke(id) ?? fallbackName));
                }
            }
        }

        public Button CardOf(in GondolaLiftType type) => BuildCardOf(KeyOf(type))?.Root;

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
        public void SetLocked(in CableCarType type, string projectName) => Lock(KeyOf(type), RequiresText(projectName));

        public void SetUnlocked(in CableCarType type) => Unlock(KeyOf(type));

        public Button CardOf(in CableCarType type) => BuildCardOf(KeyOf(type))?.Root;

        public static string KeyOf(in CableCarType type) => "cablecar-" + type.CabinSize;

        public static string RidersText(in CableCarType type) => $"{type.CabinSize} riders per cabin";

        /// <summary>The capacity of a 2,000 m cabin path at full speed, labelled "at 2 km".</summary>
        public static string CapacityText(in CableCarType type) =>
            $"{CableCarProfile.Capacity(type.CabinSize, CableCarCardLength, type.MaxSpeed).ToString("N0", Figures)} skiers per hour at 2 km";

        public static string LengthText(in CableCarType type) =>
            $"{type.MinLength.ToString("N0", Figures)}–{type.MaxLength.ToString("N0", Figures)} m long";


        // --- chairlifts (game-play-chairlift-build-and-lift-picker) -------------------------------------------------

        /// <summary>Raised when an unlocked fixed-grip chairlift card is chosen.</summary>
        public event Action<ChairLiftType> ChairChosen;

        /// <summary>Raised when an unlocked detachable chairlift card is chosen.</summary>
        public event Action<DetachableLiftType> DetachableChosen;

        public bool IsLocked(in ChairLiftType type) => _locked.Contains(KeyOf(type));

        public bool IsLocked(in DetachableLiftType type) => _locked.Contains(KeyOf(type));

        /// <summary>Chooses a fixed-grip chairlift type, as its card does; does nothing while it is locked.</summary>
        public void ChooseChair(ChairLiftType type)
        {
            if (!IsLocked(type))
            {
                ChairChosen?.Invoke(type);
            }
        }

        /// <summary>Chooses a detachable chairlift type, as its card does; does nothing while it is locked.</summary>
        public void ChooseDetachable(DetachableLiftType type)
        {
            if (!IsLocked(type))
            {
                DetachableChosen?.Invoke(type);
            }
        }

        public void SetLocked(in ChairLiftType type, string projectName) => Lock(KeyOf(type), RequiresText(projectName));

        public void SetLocked(in DetachableLiftType type, string projectName) => Lock(KeyOf(type), RequiresText(projectName));

        public void SetUnlocked(in ChairLiftType type) => Unlock(KeyOf(type));

        public void SetUnlocked(in DetachableLiftType type) => Unlock(KeyOf(type));

        public Button CardOf(in ChairLiftType type) => BuildCardOf(KeyOf(type))?.Root;

        public Button CardOf(in DetachableLiftType type) => BuildCardOf(KeyOf(type))?.Root;

        /// <summary>"chair-double", "chair-triple", "chair-quad".</summary>
        public static string KeyOf(in ChairLiftType type) => "chair-" + LastPart(type.Id);

        /// <summary>"detachable-quad", "detachable-six", "detachable-eight".</summary>
        public static string KeyOf(in DetachableLiftType type) => "detachable-" + LastPart(type.Id);

        public static string RidersText(in ChairLiftType type) => $"{type.Seats} riders per chair";

        public static string RidersText(in DetachableLiftType type) => $"{type.Seats} riders per chair";

        public static string CapacityText(in ChairLiftType type) =>
            $"{ChairLiftFigures.NominalCapacity(type).ToString("N0", Figures)} skiers per hour";

        public static string CapacityText(in DetachableLiftType type) =>
            $"{DetachableLiftFigures.NominalCapacity(type).ToString("N0", Figures)} skiers per hour";

        public static string LengthText(in ChairLiftType type) =>
            $"{type.MinLength.ToString("N0", Figures)}–{type.MaxLength.ToString("N0", Figures)} m long";

        public static string LengthText(in DetachableLiftType type) =>
            $"{type.MinLength.ToString("N0", Figures)}–{type.MaxLength.ToString("N0", Figures)} m long";

        private static string LastPart(string id) => id.Substring(id.LastIndexOf('.') + 1);

        // --- tow lift texts -------------------------------------------------------------------------------------

        public Button CardOf(in TowLiftType type) => BuildCardOf(KeyOf(type))?.Root;

        public static string KeyOf(in TowLiftType type) => type.Id == TowLiftCatalogue.ButtonId ? "button" : "tbar";

        public static string RidersText(in TowLiftType type) =>
            type.RidersPerCarrier == 1 ? "1 rider per carrier" : $"{type.RidersPerCarrier} riders per carrier";

        public static string CapacityText(in TowLiftType type) =>
            $"{TowLiftFigures.NominalCapacity(type).ToString("N0", Figures)} skiers per hour";

        public static string LengthText(in TowLiftType type) =>
            $"{type.MinLength.ToString("N0", Figures)}–{type.MaxLength.ToString("N0", Figures)} m long";

        /// <summary>Focuses the first card (for keyboard and controller players).</summary>
        public void Focus()
        {
            if (_ordered.Count > 0)
            {
                _ordered[0].Root.Focus();
            }
            else
            {
                CancelButton.Focus();
            }
        }
    }
}
