using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services.FoodAndDrink;
using UnityEngine.UIElements;

namespace Mogul.UI.Build.FoodAndDrink
{
    /// <summary>
    /// The Food &amp; drink picker (game-play-food-drink-catalogue-expansion design §8, task 3.2): Restaurants, Bars &amp;
    /// clubs and Mountain tabs over the build cards of the buildable designs of that group (legacy designs never get a
    /// card), and Cancel. Each card shows the picture, size and seats, opening hours, the placement rule and the build
    /// price; a design that needs research is locked with the usual lock caption and Open Research, and choosing it does
    /// nothing. Cards are buttons, so a click, a tap and keyboard Submit all choose; <see cref="Chosen"/> gives the
    /// design id.
    /// </summary>
    public sealed class VenuePicker
    {
        public const string CardPrefix = "venue-card-";
        public const string TabPrefix = "venue-picker-tab-";

        public const string ValleyRuleText = "Valley only";
        public const string MountainRuleText = "Anywhere on the map";
        public const string SlopesideRuleText = "Next to a slope that runs to the valley";

        public const string ValleyHoursText = "Open 16:30–21:00";
        public const string MountainHoursText = "Open lift opening–16:00";
        public const string SlopesideHoursText = "Day restaurant · party 16:00–19:00";

        public static readonly VenueBuildGroup[] Tabs = { VenueBuildGroup.Restaurants, VenueBuildGroup.BarsAndClubs, VenueBuildGroup.Mountain };

        private static readonly CultureInfo Figures = CultureInfo.GetCultureInfo("en-GB");

        private readonly List<BuildCard> _cards = new List<BuildCard>();
        private readonly Dictionary<string, BuildCard> _byId = new Dictionary<string, BuildCard>();
        private readonly Dictionary<VenueBuildGroup, Button> _tabs = new Dictionary<VenueBuildGroup, Button>();
        private readonly BuildCardPrices _prices;
        private readonly Func<string, string> _lockingProject;
        private long? _balance;

        /// <param name="asset">VenuePicker.uxml.</param>
        /// <param name="prices">Card prices; the shipped price list when null.</param>
        /// <param name="lockingProject">The name of the research project a design id needs, or null when it is unlocked; all unlocked when null.</param>
        public VenuePicker(VisualTreeAsset asset, BuildCardPrices prices = null, Func<string, string> lockingProject = null)
        {
            _prices = prices ?? new BuildCardPrices(DefaultPrices.List);
            _lockingProject = lockingProject;
            Root = asset.Instantiate();
            Root.name = "venue-picker-root";
            Root.pickingMode = PickingMode.Ignore;
            Root.style.flexGrow = 0;
            Cards = Root.Q("venue-picker-cards");
            CancelButton = Root.Q<Button>("venue-picker-cancel");
            CancelButton.clicked += () => Cancelled?.Invoke();
            _tabs[VenueBuildGroup.Restaurants] = Root.Q<Button>(TabPrefix + "restaurants");
            _tabs[VenueBuildGroup.BarsAndClubs] = Root.Q<Button>(TabPrefix + "bars");
            _tabs[VenueBuildGroup.Mountain] = Root.Q<Button>(TabPrefix + "mountain");
            foreach (var pair in _tabs)
            {
                var group = pair.Key;
                pair.Value.clicked += () => ShowGroup(group);
            }

            BuildCardGrid.Wire(Root, () => _cards.ConvertAll(c => (VisualElement)c.Root), CancelButton, Root.Q<ScrollView>("venue-picker-scroll"));
            ShowGroup(VenueBuildGroup.Restaurants);
        }

        public VisualElement Root { get; }

        /// <summary>The card buttons' parent, in the order shown.</summary>
        public VisualElement Cards { get; }

        public Button CancelButton { get; }

        /// <summary>The tab that is showing.</summary>
        public VenueBuildGroup Group { get; private set; }

        /// <summary>The build cards of the tab that is showing, in catalogue order.</summary>
        public IReadOnlyList<BuildCard> BuildCards => _cards;

        /// <summary>Raised with the chosen design's id.</summary>
        public event Action<string> Chosen;

        public event Action Cancelled;

        /// <summary>Raised when Open Research is pressed on a locked card.</summary>
        public event Action OpenResearchRequested;

        public Button TabOf(VenueBuildGroup group) => _tabs.TryGetValue(group, out var tab) ? tab : null;

        /// <summary>The card of <paramref name="designId"/> on the tab that is showing, or null.</summary>
        public BuildCard CardOf(string designId) => designId != null && _byId.TryGetValue(designId, out var card) ? card : null;

        public bool IsLocked(string designId) => CardOf(designId)?.IsLocked ?? false;

        /// <summary>Shows the cards of <paramref name="group"/> and marks its tab as selected.</summary>
        public void ShowGroup(VenueBuildGroup group)
        {
            Group = group;
            foreach (var pair in _tabs)
            {
                pair.Value.EnableInClassList("venue-picker__tab--selected", pair.Key == group);
            }

            Cards.Clear();
            _cards.Clear();
            _byId.Clear();
            foreach (var design in VenueCatalogue.InGroup(group))
            {
                var id = design.Id;
                var card = new BuildCard(DataFor(design, _prices), () => Choose(id));
                var project = _lockingProject?.Invoke(id);
                if (project != null)
                {
                    card.SetLocked(TowLift.TowLiftTypePicker.RequiresText(project), () => OpenResearchRequested?.Invoke());
                }

                Cards.Add(card.Root);
                _cards.Add(card);
                _byId.Add(id, card);
            }

            if (_balance.HasValue)
            {
                ApplyBalance(_balance.Value);
            }
        }

        /// <summary>Chooses <paramref name="designId"/> as a click on its card would: nothing happens for a locked or unknown card.</summary>
        public bool Choose(string designId)
        {
            var card = CardOf(designId);
            if (card == null || card.IsLocked || card.IsDisabled)
            {
                return false;
            }

            Chosen?.Invoke(designId);
            return true;
        }

        /// <summary>Marks the cards the player can't afford with <paramref name="balanceTaler"/>.</summary>
        public void ApplyBalance(long balanceTaler)
        {
            _balance = balanceTaler;
            foreach (var card in _cards)
            {
                card.ApplyBalance(balanceTaler);
            }
        }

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

        // --- card text ----------------------------------------------------------------------------------------------

        /// <summary>The card of <paramref name="design"/>: name, picture, size and seats, hours, placement rule and price.</summary>
        public static BuildCardData DataFor(in VenueDesign design, BuildCardPrices prices) =>
            new BuildCardData(CardPrefix, design.Id, design.Name, design.Id, BuildCardCategory.Service,
                new[]
                {
                    new BuildCardFact("size", SizeText(design)),
                    new BuildCardFact("hours", HoursText(design.PlacementClass)),
                    new BuildCardFact("rule", RuleText(design.PlacementClass)),
                },
                prices?.TryBuilding(design.Id));

        /// <summary>"16 × 12 m · 40 seats" (full footprint, terrace included).</summary>
        public static string SizeText(in VenueDesign design)
        {
            var size = design.FullFootprint;
            return $"{size.x.ToString("0.#", Figures)} × {size.y.ToString("0.#", Figures)} m · {design.Capacity} seats";
        }

        public static string HoursText(VenuePlacementClass placement)
        {
            switch (placement)
            {
                case VenuePlacementClass.Valley: return ValleyHoursText;
                case VenuePlacementClass.Slopeside: return SlopesideHoursText;
                default: return MountainHoursText;
            }
        }

        public static string RuleText(VenuePlacementClass placement)
        {
            switch (placement)
            {
                case VenuePlacementClass.Valley: return ValleyRuleText;
                case VenuePlacementClass.Slopeside: return SlopesideRuleText;
                default: return MountainRuleText;
            }
        }
    }
}
