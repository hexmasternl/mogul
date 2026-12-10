using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Build
{
    /// <summary>
    /// One overlay line of a build card: the suffix of its label's element name and its text. A line with
    /// <see cref="Items"/> is a list ("Sauna, breakfast, whirlpool") that the card shortens with "+N more" when it
    /// doesn't fit (game-ui-build-cards design §3).
    /// </summary>
    public sealed class BuildCardFact
    {
        public BuildCardFact(string name, string text)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Text = text ?? string.Empty;
        }

        public BuildCardFact(string name, IReadOnlyList<string> items, string emptyText)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Items = items ?? Array.Empty<string>();
            Text = Items.Count == 0 ? emptyText ?? string.Empty : FactLineFitter.Sentence(Items);
        }

        public string Name { get; }

        /// <summary>The full text of the line.</summary>
        public string Text { get; }

        /// <summary>The list items of a list line, or null for a plain line.</summary>
        public IReadOnlyList<string> Items { get; }
    }

    /// <summary>
    /// What a build card shows (game-ui-build-cards design §1): the element's name, its thumbnail id and category, up to
    /// three overlay facts and its price. <see cref="ElementPrefix"/> names the card's parts (the root is
    /// <c>prefix + key</c>, the header <c>prefix + "name"</c>, a fact <c>prefix + fact name</c>), so each picker keeps
    /// the element names its tools and tests use.
    /// </summary>
    public sealed class BuildCardData
    {
        /// <summary>The most overlay lines a card shows (build-cards "Facts overlay").</summary>
        public const int MaxFacts = 3;

        public BuildCardData(string elementPrefix, string key, string name, string thumbnailId, BuildCardCategory category,
            IReadOnlyList<BuildCardFact> facts, CardPrice? price)
        {
            ElementPrefix = elementPrefix ?? "build-card-";
            Key = key ?? throw new ArgumentNullException(nameof(key));
            Name = name ?? string.Empty;
            ThumbnailId = thumbnailId;
            Category = category;
            Facts = facts ?? Array.Empty<BuildCardFact>();
            if (Facts.Count > MaxFacts)
            {
                throw new ArgumentException($"A build card shows at most {MaxFacts} facts.", nameof(facts));
            }

            Price = price;
        }

        public string ElementPrefix { get; }

        public string Key { get; }

        public string Name { get; }

        /// <summary>The catalogue id the thumbnail registry knows the picture by.</summary>
        public string ThumbnailId { get; }

        public BuildCardCategory Category { get; }

        public IReadOnlyList<BuildCardFact> Facts { get; }

        /// <summary>The price row, or null when the element has no price list entry.</summary>
        public CardPrice? Price { get; }
    }

    /// <summary>
    /// The one build card every build picker uses (game-ui-build-cards design §1–§2, §7; spec build-cards): a button of a
    /// fixed 200 × 280 reference pixels with the name header, a square picture with the facts overlay, and the price row.
    /// It is built in code, like the pickers that use it, so no picker needs another asset; the styles are the
    /// <c>.build-card</c> rules in Build.uss.
    /// </summary>
    public sealed class BuildCard
    {
        public const string NotEnoughMoneyText = "Not enough money";
        public const string OpenResearchText = "Open Research";

        /// <summary>Width and height of every card, in reference pixels (build-cards "Same size everywhere").</summary>
        public const float Width = 200f;

        public const float Height = 280f;

        /// <summary>Width the overlay text has: the card minus the overlay's side padding.</summary>
        public const float OverlayTextWidth = Width - 16f;

        private readonly Dictionary<string, Label> _facts = new Dictionary<string, Label>();
        private VisualElement _stateRow;
        private Button _openResearch;
        private readonly Action _chosen;

        public BuildCard(BuildCardData data, Action chosen)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            var prefix = data.ElementPrefix;
            _chosen = chosen;
            Root = new Button(Choose) { name = prefix + data.Key };
            Root.AddToClassList("mogul-button");
            Root.AddToClassList("build-card");
            Root.AddToClassList("build-card--" + data.Category.ToString().ToLowerInvariant());

            Header = new Label(data.Name) { name = prefix + "name" };
            Header.AddToClassList("build-card__name");
            Root.Add(Header);

            Picture = new VisualElement { name = prefix + "picture" };
            Picture.AddToClassList("build-card__picture");
            var texture = BuildThumbnails.Get(data.ThumbnailId, data.Category);
            Picture.style.backgroundImage = new StyleBackground(texture);
            HasPlaceholder = BuildThumbnails.IsPlaceholder(texture);
            if (HasPlaceholder)
            {
                var icon = new VisualElement { name = prefix + "placeholder-icon" };
                icon.AddToClassList("build-card__placeholder-icon");
                icon.AddToClassList("build-card__placeholder-icon--" + data.Category.ToString().ToLowerInvariant());
                Picture.Add(icon);
            }

            Overlay = new VisualElement { name = prefix + "overlay" };
            Overlay.AddToClassList("build-card__overlay");
            foreach (var fact in data.Facts)
            {
                var label = new Label(fact.Text) { name = prefix + fact.Name };
                label.AddToClassList("build-card__fact");
                Overlay.Add(label);
                _facts[fact.Name] = label;
                if (fact.Items != null && fact.Items.Count > 0)
                {
                    var items = fact.Items;
                    label.text = FactLineFitter.Fit(items, OverlayTextWidth, FactLineFitter.EstimateWidth);
                    label.RegisterCallback<GeometryChangedEvent>(_ => RefitList(label, items));
                }
            }

            Picture.Add(Overlay);
            Root.Add(Picture);

            var priceRow = new VisualElement { name = prefix + "price-row" };
            priceRow.AddToClassList("build-card__price-row");
            PriceLabel = new Label(data.Price.HasValue ? PriceText(data.Price.Value) : string.Empty) { name = prefix + "price" };
            PriceLabel.AddToClassList("build-card__price");
            priceRow.Add(PriceLabel);
            PriceCaption = new Label(NotEnoughMoneyText) { name = prefix + "price-caption" };
            PriceCaption.AddToClassList("build-card__price-caption");
            PriceCaption.style.display = DisplayStyle.None;
            priceRow.Add(PriceCaption);
            Root.Add(priceRow);
        }

        public BuildCardData Data { get; }

        public Button Root { get; }

        public Label Header { get; }

        public VisualElement Picture { get; }

        public VisualElement Overlay { get; }

        public Label PriceLabel { get; }

        /// <summary>The "Not enough money" caption under the price (shown only while the price can't be paid).</summary>
        public Label PriceCaption { get; }

        /// <summary>True when the picture is the category placeholder, not a rendered thumbnail.</summary>
        public bool HasPlaceholder { get; }

        public bool IsAffordable { get; private set; } = true;

        public bool IsLocked { get; private set; }

        private long? _lastBalance;

        public bool IsDisabled { get; private set; }

        /// <summary>The Open Research button of a locked card, or null.</summary>
        public Button OpenResearchButton => _openResearch;

        /// <summary>Chooses the card, as a click, a tap or Submit on it does: nothing happens while it is locked or disabled.</summary>
        public void Choose()
        {
            if (!IsLocked && !IsDisabled)
            {
                _chosen?.Invoke();
            }
        }

        /// <summary>The overlay label of the fact named <paramref name="name"/>, or null.</summary>
        public Label FactLabel(string name) => _facts.TryGetValue(name, out var label) ? label : null;

        /// <summary>"Tl 120,000" for a building, "from Tl 85,000" for a lift.</summary>
        public static string PriceText(CardPrice price) => BuildCardText.Price(price);

        /// <summary>
        /// Shows whether the balance pays for the card's price (build-cards "Price the player cannot afford"): when it
        /// doesn't, the price turns the <c>invalid</c> colour and "Not enough money" shows under it. The card stays choosable.
        /// </summary>
        public void SetAffordable(bool affordable)
        {
            IsAffordable = affordable;
            if (IsLocked)
            {
                return;
            }

            PriceLabel.EnableInClassList("build-card__price--invalid", !affordable);
            PriceCaption.style.display = affordable ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>Refreshes affordability against <paramref name="balanceTaler"/>; a card without a price is always affordable.</summary>
        public void ApplyBalance(long balanceTaler)
        {
            _lastBalance = balanceTaler;
            if (IsLocked)
            {
                return;
            }

            SetAffordable(!Data.Price.HasValue || Data.Price.Value.AffordableWith(balanceTaler));
        }

        /// <summary>The text that replaces a research-locked card's price (build-cards "Disabled and locked cards").</summary>
        public const string NotAvailableText = "Not available";

        /// <summary>
        /// Dims the card and shows <paramref name="caption"/> (null clears it): choosing the card does nothing
        /// (build-cards "Disabled and locked cards"). The caption label is named <c>prefix + "locked"</c>.
        /// </summary>
        public void SetDisabled(string caption)
        {
            ClearState();
            IsDisabled = caption != null;
            Root.EnableInClassList("build-card--disabled", IsDisabled);
            if (caption != null)
            {
                AddStateRow(caption, false, Data.ElementPrefix + "locked");
            }
        }

        /// <summary>
        /// Shows the card research-locked: dimmed, a lock icon, <paramref name="caption"/> ("Requires research: Cable car"
        /// or "Needs research") and an Open Research button of at least 44 × 44 that runs <paramref name="openResearch"/>
        /// and doesn't choose the card.
        /// </summary>
        public void SetLocked(string caption, Action openResearch)
        {
            ClearState();
            IsLocked = true;
            Root.AddToClassList("build-card--disabled");
            Root.AddToClassList("build-card--locked");
            AddStateRow(caption, true, Data.ElementPrefix + "requires");
            PriceLabel.text = NotAvailableText;
            PriceLabel.AddToClassList("build-card__price--invalid");
            PriceCaption.style.display = DisplayStyle.None;
            _openResearch = new Button(() => openResearch?.Invoke()) { name = Data.ElementPrefix + "open-research", text = OpenResearchText };
            _openResearch.AddToClassList("mogul-button");
            _openResearch.AddToClassList("build-card__open-research");
            _stateRow.Add(_openResearch);
        }

        /// <summary>Clears a lock or disabled state in place (research-locks "Pickers update on invention").</summary>
        public void SetUnlocked()
        {
            ClearState();
            Root.RemoveFromClassList("build-card--disabled");
        }

        private void ClearState()
        {
            if (IsLocked)
            {
                // Bring the price back and re-apply the last known balance.
                IsLocked = false;
                PriceLabel.text = Data.Price.HasValue ? PriceText(Data.Price.Value) : string.Empty;
                if (_lastBalance.HasValue)
                {
                    ApplyBalance(_lastBalance.Value);
                }
                else
                {
                    SetAffordable(IsAffordable);
                }
            }

            IsLocked = false;
            IsDisabled = false;
            Root.RemoveFromClassList("build-card--locked");
            _stateRow?.RemoveFromHierarchy();
            _stateRow = null;
            _openResearch = null;
        }

        private void AddStateRow(string caption, bool locked, string captionName)
        {
            var prefix = Data.ElementPrefix;
            _stateRow = new VisualElement { name = prefix + "lock-row" };
            _stateRow.AddToClassList("build-card__state");
            var line = new VisualElement();
            line.AddToClassList("build-card__state-line");
            if (locked)
            {
                var icon = new VisualElement { name = prefix + "lock" };
                icon.AddToClassList("build-card__lock");
                line.Add(icon);
            }

            var label = new Label(caption) { name = captionName };
            label.AddToClassList("build-card__state-caption");
            line.Add(label);
            _stateRow.Add(line);
            Picture.Insert(Picture.IndexOf(Overlay), _stateRow);
        }

        private static void RefitList(Label label, IReadOnlyList<string> items)
        {
            var width = label.contentRect.width;
            if (float.IsNaN(width) || width <= 1f)
            {
                return;
            }

            var fitted = FactLineFitter.Fit(items, width, text =>
            {
                var size = label.MeasureTextSize(text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                return size.x;
            });
            if (fitted != label.text)
            {
                label.text = fitted;
            }
        }
    }
}
