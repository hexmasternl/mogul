using System;
using System.Text;
using Mogul.Simulation.Economy;
using Mogul.UI.Hud;
using UnityEngine.UIElements;

namespace Mogul.UI.Build
{
    /// <summary>
    /// The step bar of a build tool (tow lifts design §8): title, figures, the price of the preview with its parts
    /// (game-play-economy design §3), a state line with an icon and a reason (valid and invalid, never by colour alone),
    /// and Back / Confirm / Cancel. Confirm is disabled while the placement is invalid or the price cannot be paid; a
    /// placement reason always comes before the money reason. Back shows only in steps that have one.
    /// </summary>
    public sealed class BuildStepBar
    {
        public const string ValidClass = "step-bar__state--valid";
        public const string InvalidClass = "step-bar__state--invalid";
        public const string ValidIcon = "✓";
        public const string InvalidIcon = "!";

        private readonly Label _title;
        private readonly Label _figures;
        private readonly Label _price;
        private readonly VisualElement _state;
        private readonly Label _icon;
        private readonly Label _reason;
        private bool _placementValid;
        private string _placementText = string.Empty;

        public BuildStepBar(VisualTreeAsset asset)
        {
            Root = asset.Instantiate();
            Root.name = "step-bar-root";
            Root.pickingMode = PickingMode.Ignore;
            Root.style.flexGrow = 0;
            _title = Root.Q<Label>("step-bar-title");
            _figures = Root.Q<Label>("step-bar-figures");
            _price = Root.Q<Label>("step-bar-price");
            _state = Root.Q("step-bar-state");
            _icon = Root.Q<Label>("step-bar-icon");
            _reason = Root.Q<Label>("step-bar-reason");
            BackButton = Root.Q<Button>("step-bar-back");
            ConfirmButton = Root.Q<Button>("step-bar-confirm");
            CancelButton = Root.Q<Button>("step-bar-cancel");
            BackButton.clicked += () => Back?.Invoke();
            ConfirmButton.clicked += () =>
            {
                if (IsValid)
                {
                    Confirmed?.Invoke();
                }
            };
            CancelButton.clicked += () => Cancelled?.Invoke();
            SetPrice(null, default);
        }

        public VisualElement Root { get; }

        public Button BackButton { get; }

        public Button ConfirmButton { get; }

        public Button CancelButton { get; }

        public string Title => _title.text;

        public string Figures => _figures.text;

        /// <summary>The price line (empty when no price is shown).</summary>
        public string PriceText => _price?.text ?? string.Empty;

        public string Reason => _reason.text;

        public string Icon => _icon.text;

        /// <summary>Whether Confirm is enabled: the placement is valid and, when a price is shown, it can be paid.</summary>
        public bool IsValid { get; private set; }

        /// <summary>The price shown, or null.</summary>
        public Quote Quote { get; private set; }

        /// <summary>Whether the shown price can be paid (Ok when no price is shown).</summary>
        public Affordability Affordability { get; private set; }

        public event Action Confirmed;

        public event Action Back;

        public event Action Cancelled;

        public void SetStep(string title, bool showBack)
        {
            _title.text = title;
            BackButton.style.display = showBack ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetFigures(string figures)
        {
            _figures.text = figures ?? string.Empty;
            _figures.style.display = string.IsNullOrEmpty(figures) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>
        /// The placement state. Valid: a tick and <paramref name="text"/>. Invalid: the warning icon and the reason;
        /// Confirm disabled. A price that cannot be paid turns a valid placement invalid with the money reason.
        /// </summary>
        public void SetState(bool valid, string text)
        {
            _placementValid = valid;
            _placementText = text ?? string.Empty;
            Render();
        }

        /// <summary>
        /// Shows <paramref name="quote"/> (null hides the price line) and whether it can be paid. Every build tool calls
        /// this for every preview; an unaffordable price disables Confirm with a text reason after any placement reason.
        /// </summary>
        public void SetPrice(Quote quote, Affordability affordability)
        {
            Quote = quote;
            Affordability = quote == null ? new Affordability(AffordabilityKind.Ok, 0, 0) : affordability;
            if (_price != null)
            {
                _price.text = quote == null ? string.Empty : PriceLine(quote);
                _price.style.display = quote == null ? DisplayStyle.None : DisplayStyle.Flex;
            }

            Render();
        }

        /// <summary>Keyboard Submit: confirms when Confirm is enabled.</summary>
        public void Submit()
        {
            if (IsValid)
            {
                Confirmed?.Invoke();
            }
        }

        /// <summary>What a part that rounds to Tl 0 shows instead of an amount.</summary>
        public const string Included = "included";

        /// <summary>
        /// <c>Price: Tl 364,000 (stations Tl 200,000, line Tl 164,000, clearing 3 trees included)</c>: the rounded total and
        /// its parts on the total's step, adding up to it; a part that costs something but rounds to Tl 0 shows as
        /// <c>included</c> (price-rounding "Shown parts add up to the rounded price").
        /// </summary>
        public static string PriceLine(Quote quote)
        {
            var text = new StringBuilder("Price: ").Append(HudFormat.Taler(quote.TotalTaler));
            if (quote.Parts.Count > 0)
            {
                text.Append(" (");
                for (var i = 0; i < quote.Parts.Count; i++)
                {
                    var part = quote.Parts[i];
                    if (i > 0)
                    {
                        text.Append(", ");
                    }

                    text.Append(PartLabel(part.Kind, quote)).Append(' ').Append(part.IsIncluded ? Included : HudFormat.Taler(part.Taler));
                }

                text.Append(')');
            }

            return text.ToString();
        }

        /// <summary>The reason a price cannot be paid, or null when it can.</summary>
        public static string AffordabilityText(Affordability affordability)
        {
            switch (affordability.Kind)
            {
                case AffordabilityKind.TooExpensive:
                    return "Not enough money: " + HudFormat.Taler(affordability.PriceTaler) + " needed.";
                case AffordabilityKind.NegativeBalance:
                    return "The balance is negative (" + HudFormat.Taler(affordability.BalanceTaler) + "): nothing can be built.";
                case AffordabilityKind.PriceChanged:
                    return "The price changed: check the preview again.";
                case AffordabilityKind.Locked:
                    return "Requires research: this item is not invented yet.";
                default:
                    return null;
            }
        }

        private static string PartLabel(QuotePartKind kind, Quote quote)
        {
            switch (kind)
            {
                case QuotePartKind.Stations:
                    return "stations";
                case QuotePartKind.Line:
                    return "line";
                case QuotePartKind.Building:
                    return "building";
                case QuotePartKind.Earthworks:
                    return "earthworks";
                case QuotePartKind.Slope:
                    return "slope";
                case QuotePartKind.Move:
                    return "move";
                case QuotePartKind.TerrainWork:
                    return "terrain work";
                default:
                    return Clearing(quote.Trees, quote.Rocks);
            }
        }

        private static string Clearing(int trees, int rocks)
        {
            var label = "clearing";
            if (trees > 0)
            {
                label += " " + trees + (trees == 1 ? " tree" : " trees");
            }

            if (rocks > 0)
            {
                label += (trees > 0 ? " and " : " ") + rocks + (rocks == 1 ? " rock" : " rocks");
            }

            return label;
        }

        private void Render()
        {
            var money = AffordabilityText(Affordability);
            var valid = _placementValid && money == null;
            var text = !_placementValid || money == null ? _placementText : money;
            IsValid = valid;
            _state.EnableInClassList(ValidClass, valid);
            _state.EnableInClassList(InvalidClass, !valid);
            _icon.text = valid ? ValidIcon : InvalidIcon;
            _reason.text = text;
            ConfirmButton.SetEnabled(valid);
        }
    }
}
