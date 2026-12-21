using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.MainMenu
{
    /// <summary>
    /// The map section of the New game screen (game-play-map-selection design §8; spec map-selection): one card per
    /// catalogue map in a row that scrolls sideways, or a list that scrolls down when the panel is narrow. Each card is a
    /// button with the preview, name, description, climate and difficulty chips and the valley and summit altitudes as
    /// text. Exactly one card is selected: a brand ring and a check badge (not colour alone). A tap or click selects a
    /// card; <see cref="Move"/> steps the selection (the screen's arrow keys).
    /// </summary>
    public sealed class MapCardList
    {
        public const string CardClass = "map-card";
        public const string SelectedClass = "map-card--selected";
        public const string VerticalClass = "map-cards--vertical";

        /// <summary>Below this list width (reference px) the cards stack in a vertical list.</summary>
        public const float NarrowWidth = 600f;

        private readonly List<Card> _cards = new List<Card>();
        private readonly string _defaultId;

        /// <param name="list">The scroll view the cards go in.</param>
        /// <param name="cards">The maps, in catalogue order.</param>
        /// <param name="defaultId">The map selected on <see cref="SelectDefault"/>; the first card when it is not listed.</param>
        public MapCardList(ScrollView list, IReadOnlyList<MapCard> cards, string defaultId)
        {
            List = list ?? throw new ArgumentNullException(nameof(list));
            _defaultId = defaultId;
            List.mode = ScrollViewMode.Horizontal;
            List.horizontalScrollerVisibility = ScrollerVisibility.Auto;
            List.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            List.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            List.RegisterCallback<GeometryChangedEvent>(_ => FitToWidth());

            foreach (var map in cards ?? Array.Empty<MapCard>())
            {
                if (map == null)
                {
                    continue;
                }

                var card = new Card(map);
                card.Root.clicked += () => Select(card.Map.Id);
                _cards.Add(card);
                List.Add(card.Root);
            }

            SelectDefault();
        }

        public ScrollView List { get; }

        /// <summary>The cards in catalogue order.</summary>
        public IReadOnlyList<Card> Cards => _cards;

        /// <summary>The selected card; null only when there are no cards.</summary>
        public Card Selected { get; private set; }

        /// <summary>The selected map's id; null when there are no cards.</summary>
        public string SelectedId => Selected != null ? Selected.Map.Id : null;

        /// <summary>True while the cards stack vertically (narrow panel).</summary>
        public bool IsVertical { get; private set; }

        /// <summary>Raised when another card becomes selected.</summary>
        public event Action<MapCard> SelectionChanged;

        public Card CardOf(string id) => _cards.Find(c => c.Map.Id == id);

        /// <summary>Selects the default map's card (the base map), or the first.</summary>
        public void SelectDefault()
        {
            var card = CardOf(_defaultId) ?? (_cards.Count > 0 ? _cards[0] : null);
            if (card != null)
            {
                Select(card.Map.Id);
            }
        }

        /// <summary>Selects the card of map <paramref name="id"/>; false when no card has that id.</summary>
        public bool Select(string id)
        {
            var card = CardOf(id);
            if (card == null)
            {
                return false;
            }

            var changed = card != Selected;
            Selected = card;
            foreach (var c in _cards)
            {
                c.SetSelected(c == card);
            }

            if (changed)
            {
                SelectionChanged?.Invoke(card.Map);
            }

            return true;
        }

        /// <summary>Moves the selection <paramref name="step"/> cards on, clamped to the ends, and scrolls it into view.</summary>
        public Card Move(int step)
        {
            if (_cards.Count == 0)
            {
                return null;
            }

            var index = Selected != null ? _cards.IndexOf(Selected) : 0;
            var next = _cards[Mathf.Clamp(index + step, 0, _cards.Count - 1)];
            Select(next.Map.Id);
            ScrollToSelected();
            return next;
        }

        public void ScrollToSelected()
        {
            if (Selected != null && List.panel != null)
            {
                List.ScrollTo(Selected.Root);
            }
        }

        /// <summary>A row of cards that scrolls sideways; a vertical list when the panel is narrower than two cards.</summary>
        private void FitToWidth()
        {
            var width = List.resolvedStyle.width;
            if (float.IsNaN(width) || width <= 0f)
            {
                return;
            }

            var vertical = width < NarrowWidth;
            if (vertical == IsVertical)
            {
                return;
            }

            IsVertical = vertical;
            List.mode = vertical ? ScrollViewMode.Vertical : ScrollViewMode.Horizontal;
            List.horizontalScrollerVisibility = vertical ? ScrollerVisibility.Hidden : ScrollerVisibility.Auto;
            List.verticalScrollerVisibility = vertical ? ScrollerVisibility.Auto : ScrollerVisibility.Hidden;
            List.EnableInClassList(VerticalClass, vertical);
        }

        /// <summary>One map's card: a button (the whole card is the hit target) holding its picture and its facts.</summary>
        public sealed class Card
        {
            internal Card(MapCard map)
            {
                Map = map;
                Root = new Button { name = "map-card-" + map.Id, tooltip = string.Empty };
                Root.AddToClassList("mogul-button");
                Root.AddToClassList(CardClass);

                Preview = new VisualElement { name = "map-card-preview", pickingMode = PickingMode.Ignore };
                Preview.AddToClassList("map-card__preview");
                if (map.Preview != null)
                {
                    Preview.style.backgroundImage = new StyleBackground(map.Preview);
                }

                Root.Add(Preview);

                Check = new VisualElement { name = "map-card-check", pickingMode = PickingMode.Ignore };
                Check.AddToClassList("map-card__check");
                var checkIcon = new VisualElement { pickingMode = PickingMode.Ignore };
                checkIcon.AddToClassList("map-card__check-icon");
                Check.Add(checkIcon);
                Preview.Add(Check);

                var text = new VisualElement { pickingMode = PickingMode.Ignore };
                text.AddToClassList("map-card__text");
                Root.Add(text);

                Name = AddLabel(text, "map-card-name", map.Name, "h3", "map-card__name");
                Description = AddLabel(text, "map-card-description", map.Description, "body", "map-card__description");

                var chips = new VisualElement { pickingMode = PickingMode.Ignore };
                chips.AddToClassList("map-card__chips");
                text.Add(chips);
                Climate = AddLabel(chips, "map-card-climate", MapCard.ClimateText(map.TemperatureOffset, map.PrecipitationFactor), "label", "map-card__chip");
                Difficulty = AddLabel(chips, "map-card-difficulty", MapCard.DifficultyText(map.Difficulty), "label", "map-card__chip");
                Altitudes = AddLabel(text, "map-card-altitudes", MapCard.AltitudeText(map.ValleyFloor, map.Summit), "caption", "map-card__altitudes");
            }

            public MapCard Map { get; }

            public Button Root { get; }

            public VisualElement Preview { get; }

            /// <summary>The check badge on the picture; shown on the selected card only.</summary>
            public VisualElement Check { get; }

            public Label Name { get; }

            public Label Description { get; }

            public Label Climate { get; }

            public Label Difficulty { get; }

            /// <summary>"Valley 800 m · Summit 1,950 m".</summary>
            public Label Altitudes { get; }

            public bool IsSelected { get; private set; }

            internal void SetSelected(bool selected)
            {
                IsSelected = selected;
                Root.EnableInClassList(SelectedClass, selected);
                Check.style.display = selected ? DisplayStyle.Flex : DisplayStyle.None;
            }

            private static Label AddLabel(VisualElement parent, string name, string text, string style, string cls)
            {
                var label = new Label(text ?? string.Empty) { name = name, pickingMode = PickingMode.Ignore };
                label.AddToClassList(style);
                label.AddToClassList(cls);
                parent.Add(label);
                return label;
            }
        }
    }
}
