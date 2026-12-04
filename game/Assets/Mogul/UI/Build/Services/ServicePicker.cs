using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Services;
using UnityEngine.UIElements;

namespace Mogul.UI.Build.Services
{
    /// <summary>One line of a <see cref="ServiceCard"/>: an element-name suffix and its text.</summary>
    public readonly struct ServiceCardLine
    {
        public ServiceCardLine(string name, string text)
        {
            Name = name;
            Text = text;
        }

        /// <summary>Suffix of the label's element name, e.g. "footprint" gives <c>service-card-footprint</c>.</summary>
        public string Name { get; }

        public string Text { get; }
    }

    /// <summary>
    /// One choice in the <see cref="ServicePicker"/>: a stable key (also the card's element name after
    /// <see cref="ServicePicker.CardPrefix"/>), the bold name and the lines under it. Service buildings make theirs with
    /// <see cref="ServicePicker.CardFor"/>; other service items (the ski garden and ski school of assets-ski-school)
    /// make their own and add them with <see cref="ServicePicker.AddCard"/>.
    /// </summary>
    public sealed class ServiceCard
    {
        public ServiceCard(string key, string name, params ServiceCardLine[] lines)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("A service card needs a key.", nameof(key));
            }

            Key = key;
            Name = name;
            Lines = lines ?? Array.Empty<ServiceCardLine>();
        }

        public string Key { get; }

        public string Name { get; }

        public IReadOnlyList<ServiceCardLine> Lines { get; }

        /// <summary>
        /// Null for a card that can be chosen; otherwise the caption shown on the disabled card (e.g. "Place a ski
        /// garden first", assets-ski-school spec ski-school-build-tool). A locked card does nothing when chosen.
        /// </summary>
        public string LockedCaption { get; private set; }

        public bool IsLocked => LockedCaption != null;

        /// <summary>This card, locked with <paramref name="caption"/> (null unlocks it).</summary>
        public ServiceCard WithLock(string caption)
        {
            LockedCaption = caption;
            return this;
        }
    }

    /// <summary>
    /// The one Services picker (game-play-build-service-buildings design §7, spec service-build-tool "Choose one of
    /// the service buildings"): a card per service item, in the order they are added, and Cancel. Cards are buttons,
    /// so a click, a tap and keyboard Submit all choose; <see cref="Chosen"/> gives the card's key and the tool
    /// starts that item's placement mode. The three service building cards show name, footprint, included vehicles
    /// and where the building may stand.
    /// </summary>
    public sealed class ServicePicker
    {
        public const string CardPrefix = "service-card-";

        public const string NoVehicles = "No vehicles";
        public const string AnywhereText = "Anywhere on the map";
        public const string ValleyOnlyText = "Valley only";

        private static readonly CultureInfo Figures = CultureInfo.GetCultureInfo("en-GB");

        private readonly List<ServiceCard> _cards = new List<ServiceCard>();

        public ServicePicker(VisualTreeAsset asset)
        {
            Root = asset.Instantiate();
            Root.name = "service-picker-root";
            Root.pickingMode = PickingMode.Ignore;
            Root.style.flexGrow = 0;
            Cards = Root.Q("service-picker-cards");
            CancelButton = Root.Q<Button>("service-picker-cancel");
            CancelButton.clicked += () => Cancelled?.Invoke();
        }

        /// <summary>A picker with <paramref name="cards"/> added in order.</summary>
        public ServicePicker(VisualTreeAsset asset, IEnumerable<ServiceCard> cards)
            : this(asset)
        {
            foreach (var card in cards)
            {
                AddCard(card);
            }
        }

        public VisualElement Root { get; }

        /// <summary>The card buttons' parent, in the order shown.</summary>
        public VisualElement Cards { get; }

        public Button CancelButton { get; }

        /// <summary>The cards added so far, in order.</summary>
        public IReadOnlyList<ServiceCard> Items => _cards;

        /// <summary>Raised with the chosen card's key.</summary>
        public event Action<string> Chosen;

        public event Action Cancelled;

        /// <summary>Adds a card after the ones already shown; its button is named <see cref="CardPrefix"/> + key.</summary>
        public Button AddCard(ServiceCard card)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            if (CardOf(card.Key) != null)
            {
                throw new ArgumentException($"The service picker already has a card '{card.Key}'.", nameof(card));
            }

            var key = card.Key;
            Button button = null;
            button = new Button(() =>
            {
                if (button.enabledSelf)
                {
                    Chosen?.Invoke(key);
                }
            }) { name = CardPrefix + key };
            button.AddToClassList("mogul-button");
            button.AddToClassList("service-picker__card");
            button.Add(Line(CardPrefix + "name", card.Name, "service-picker__name"));
            foreach (var line in card.Lines)
            {
                button.Add(Line(CardPrefix + line.Name, line.Text, "body"));
            }

            Cards.Add(button);
            if (card.IsLocked)
            {
                SetLocked(key, card.LockedCaption);
            }

            _cards.Add(card);
            return button;
        }

        public Button CardOf(string key) => Cards.Q<Button>(CardPrefix + key);

        /// <summary>Name of the caption label on a locked card.</summary>
        public const string LockedName = CardPrefix + "locked";

        /// <summary>
        /// Locks the card of <paramref name="key"/> (disabled, with <paramref name="caption"/> shown under its lines)
        /// or, with a null caption, unlocks it. Does nothing for an unknown key.
        /// </summary>
        public void SetLocked(string key, string caption)
        {
            var button = CardOf(key);
            if (button == null)
            {
                return;
            }

            var label = button.Q<Label>(LockedName);
            if (caption == null)
            {
                label?.RemoveFromHierarchy();
                button.SetEnabled(true);
                button.RemoveFromClassList("service-picker__card--locked");
                return;
            }

            if (label == null)
            {
                label = new Label { name = LockedName };
                label.AddToClassList("body");
                label.AddToClassList("service-picker__locked");
                button.Add(label);
            }

            label.text = caption;
            button.SetEnabled(false);
            button.AddToClassList("service-picker__card--locked");
        }

        /// <summary>The caption of a locked card, or null when it can be chosen.</summary>
        public string LockedCaptionOf(string key) => CardOf(key)?.Q<Label>(LockedName)?.text;

        public Button CardOf(in ServiceBuildingDesign design) => CardOf(KeyOf(design));

        /// <summary>Focuses the first card (for keyboard and controller players).</summary>
        public void Focus()
        {
            if (Cards.childCount > 0)
            {
                Cards[0].Focus();
            }
            else
            {
                CancelButton.Focus();
            }
        }

        // --- service building cards ---------------------------------------------------------------------------------

        /// <summary>Card key of a service building: its id without the <c>service.</c> prefix ("rescue-station", …).</summary>
        public static string KeyOf(in ServiceBuildingDesign design)
        {
            const string prefix = "service.";
            var id = design.Id ?? string.Empty;
            return id.StartsWith(prefix, StringComparison.Ordinal) ? id.Substring(prefix.Length) : id;
        }

        /// <summary>The card of a service building: name, footprint, vehicles and region.</summary>
        public static ServiceCard CardFor(in ServiceBuildingDesign design) =>
            new ServiceCard(KeyOf(design), design.Name,
                new ServiceCardLine("footprint", FootprintText(design)),
                new ServiceCardLine("vehicles", VehiclesText(design)),
                new ServiceCardLine("region", RegionText(design)));

        /// <summary>The cards of <paramref name="designs"/>, in their order.</summary>
        public static IEnumerable<ServiceCard> CardsFor(IEnumerable<ServiceBuildingDesign> designs)
        {
            foreach (var design in designs)
            {
                yield return CardFor(design);
            }
        }

        /// <summary>"12 × 16 m" (width × depth, forecourt included).</summary>
        public static string FootprintText(in ServiceBuildingDesign design) =>
            $"{design.FootprintM.x.ToString("0.#", Figures)} × {design.FootprintM.y.ToString("0.#", Figures)} m";

        /// <summary>"2 piste groomers", "1 snowmobile, 1 snowmobile with rescue sled" or "No vehicles".</summary>
        public static string VehiclesText(in ServiceBuildingDesign design)
        {
            var kinds = new List<ServiceVehicleKind>();
            var counts = new List<int>();
            foreach (var spot in design.Vehicles)
            {
                var index = kinds.IndexOf(spot.Kind);
                if (index < 0)
                {
                    kinds.Add(spot.Kind);
                    counts.Add(1);
                }
                else
                {
                    counts[index]++;
                }
            }

            if (kinds.Count == 0)
            {
                return NoVehicles;
            }

            var parts = new List<string>();
            for (var i = 0; i < kinds.Count; i++)
            {
                parts.Add($"{counts[i]} {VehicleName(kinds[i], counts[i])}");
            }

            return string.Join(", ", parts);
        }

        /// <summary>"Anywhere on the map" or "Valley only".</summary>
        public static string RegionText(in ServiceBuildingDesign design) => design.ValleyOnly ? ValleyOnlyText : AnywhereText;

        /// <summary>The vehicle kind's name in running text, singular or plural.</summary>
        public static string VehicleName(ServiceVehicleKind kind, int count)
        {
            var one = count == 1;
            switch (kind)
            {
                case ServiceVehicleKind.PisteGroomer: return one ? "piste groomer" : "piste groomers";
                case ServiceVehicleKind.Snowmobile: return one ? "snowmobile" : "snowmobiles";
                case ServiceVehicleKind.SnowmobileWithRescueSled: return one ? "snowmobile with rescue sled" : "snowmobiles with rescue sled";
                default: return ServiceVehicles.NameOf(kind).ToLowerInvariant();
            }
        }

        private static Label Line(string name, string text, string style)
        {
            var label = new Label(text) { name = name };
            label.AddToClassList(style);
            return label;
        }
    }
}
