using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Economy;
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

        /// <summary>The catalogue id of the card's picture (game-ui-build-cards design §5); null shows the placeholder.</summary>
        public string ThumbnailId { get; private set; }

        /// <summary>The card's price row (the build cost), or null when the item has no price list entry.</summary>
        public CardPrice? Price { get; private set; }

        /// <summary>This card, with the picture of catalogue id <paramref name="thumbnailId"/>.</summary>
        public ServiceCard WithPicture(string thumbnailId)
        {
            ThumbnailId = thumbnailId;
            return this;
        }

        /// <summary>This card, with <paramref name="price"/> in its price row (null: no price).</summary>
        public ServiceCard WithPrice(CardPrice? price)
        {
            Price = price;
            return this;
        }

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
    /// the service buildings"; game-ui-build-cards design §1): a build card per service item, in the order they are added,
    /// in a wrapping row, and Cancel. Cards are buttons, so a click, a tap and keyboard Submit all choose;
    /// <see cref="Chosen"/> gives the card's key and the tool starts that item's placement mode. Each card shows its
    /// picture, up to three fact lines (the <see cref="ServiceCard.Lines"/>) and its build price; a disabled card (the
    /// ski school without a garden) is dimmed with its caption and does nothing when chosen.
    /// </summary>
    public sealed class ServicePicker
    {
        public const string CardPrefix = "service-card-";

        public const string NoVehicles = "No vehicles";
        public const string AnywhereText = "Anywhere on the map";
        public const string ValleyOnlyText = "Valley only";

        private static readonly CultureInfo Figures = CultureInfo.GetCultureInfo("en-GB");

        private readonly List<ServiceCard> _cards = new List<ServiceCard>();
        private readonly List<BuildCard> _buildCards = new List<BuildCard>();
        private readonly Dictionary<string, BuildCard> _byKey = new Dictionary<string, BuildCard>();

        public ServicePicker(VisualTreeAsset asset)
        {
            Root = asset.Instantiate();
            Root.name = "service-picker-root";
            Root.pickingMode = PickingMode.Ignore;
            Root.style.flexGrow = 0;
            Cards = Root.Q("service-picker-cards");
            CancelButton = Root.Q<Button>("service-picker-cancel");
            CancelButton.clicked += () => Cancelled?.Invoke();
            BuildCardGrid.Wire(Root, () => _buildCards.ConvertAll(c => (VisualElement)c.Root), CancelButton, Root.Q<ScrollView>("service-picker-scroll"));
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

            if (card.Lines.Count > BuildCardData.MaxFacts)
            {
                throw new ArgumentException($"A service card shows at most {BuildCardData.MaxFacts} facts.", nameof(card));
            }

            var key = card.Key;
            var facts = new BuildCardFact[card.Lines.Count];
            for (var i = 0; i < facts.Length; i++)
            {
                facts[i] = new BuildCardFact(card.Lines[i].Name, card.Lines[i].Text);
            }

            var data = new BuildCardData(CardPrefix, key, card.Name, card.ThumbnailId, BuildCardCategory.Service, facts, card.Price);
            var buildCard = new BuildCard(data, () => Chosen?.Invoke(key));
            Cards.Add(buildCard.Root);
            _buildCards.Add(buildCard);
            _byKey.Add(key, buildCard);
            if (card.IsLocked)
            {
                SetLocked(key, card.LockedCaption);
            }

            _cards.Add(card);
            return buildCard.Root;
        }

        public Button CardOf(string key) => BuildCardOf(key)?.Root;

        /// <summary>The build card of <paramref name="key"/>, or null.</summary>
        public BuildCard BuildCardOf(string key) => key != null && _byKey.TryGetValue(key, out var card) ? card : null;

        /// <summary>Every build card, in the order shown.</summary>
        public IReadOnlyList<BuildCard> BuildCards => _buildCards;

        /// <summary>Name of the caption label on a locked card.</summary>
        public const string LockedName = CardPrefix + "locked";

        /// <summary>
        /// Disables the card of <paramref name="key"/> (dimmed, with <paramref name="caption"/> shown on its picture;
        /// choosing it does nothing) or, with a null caption, enables it again (build-cards "Disabled and locked cards").
        /// Does nothing for an unknown key.
        /// </summary>
        public void SetLocked(string key, string caption)
        {
            var card = BuildCardOf(key);
            if (card == null)
            {
                return;
            }

            if (caption == null)
            {
                card.SetUnlocked();
            }
            else
            {
                card.SetDisabled(caption);
            }
        }

        /// <summary>Whether the card of <paramref name="key"/> is disabled (choosing it does nothing).</summary>
        public bool IsLocked(string key) => BuildCardOf(key)?.IsDisabled ?? false;

        /// <summary>The caption of a locked card, or null when it can be chosen.</summary>
        public string LockedCaptionOf(string key) => CardOf(key)?.Q<Label>(LockedName)?.text;

        /// <summary>Marks the cards the player can't afford with <paramref name="balanceTaler"/> (build-cards "Affordability").</summary>
        public void ApplyBalance(long balanceTaler)
        {
            foreach (var card in _buildCards)
            {
                card.ApplyBalance(balanceTaler);
            }
        }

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

        /// <summary>
        /// The card of a service building: name, its picture, footprint, vehicles and region, and its build cost when the
        /// price list (<paramref name="prices"/>, the default list when null) has one.
        /// </summary>
        public static ServiceCard CardFor(in ServiceBuildingDesign design, BuildCardPrices prices = null) =>
            new ServiceCard(KeyOf(design), design.Name,
                    new ServiceCardLine("footprint", FootprintText(design)),
                    new ServiceCardLine("vehicles", VehiclesText(design)),
                    new ServiceCardLine("region", RegionText(design)))
                .WithPicture(design.Id)
                .WithPrice((prices ?? DefaultCardPrices).TryBuilding(design.Id));

        /// <summary>Card prices from the game's default price list.</summary>
        public static BuildCardPrices DefaultCardPrices => _defaultPrices ??= new BuildCardPrices(DefaultPrices.List);

        private static BuildCardPrices _defaultPrices;

        /// <summary>The cards of <paramref name="designs"/>, in their order.</summary>
        public static IEnumerable<ServiceCard> CardsFor(IEnumerable<ServiceBuildingDesign> designs, BuildCardPrices prices = null)
        {
            foreach (var design in designs)
            {
                yield return CardFor(design, prices);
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
    }
}
