using System.Collections.Generic;
using Mogul.Simulation.Setup;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.MainMenu
{
    /// <summary>
    /// The scenario step's cards (game-play-new-game-setup 4.3; spec new-game-setup "Scenario list"): one card per
    /// catalogue scenario with its name, description and facts (map, difficulty, deadline), styled like the mode cards.
    /// The first scenario is selected when the step shows; a click, tap or arrow key selects another, and the selection
    /// becomes the panel's scenario choice (<see cref="NewGamePanel.SetScenario"/>), which enables Start.
    /// </summary>
    public sealed class ScenarioCards
    {
        public const string CardClass = "scenario-card";
        public const string FactsClass = "scenario-card__facts";

        private readonly NewGamePanel _panel;
        private readonly ScenarioCatalogue _catalogue;
        private readonly List<Card> _cards = new List<Card>();

        public ScenarioCards(NewGamePanel panel, ScenarioCatalogue catalogue = null)
        {
            _panel = panel;
            _catalogue = catalogue;
            panel.ScenarioStepShown += OnShown;
            panel.Panel.RegisterCallback<NavigationMoveEvent>(OnMove, TrickleDown.TrickleDown);
        }

        public IReadOnlyList<Card> Cards => _cards;

        /// <summary>The selected card, or null.</summary>
        public Card Selected { get; private set; }

        /// <summary>Selects the scenario <paramref name="id"/>; false when there is no such card.</summary>
        public bool Select(string id)
        {
            var card = _cards.Find(c => c.Entry.Id == id);
            if (card == null)
            {
                return false;
            }

            Select(card);
            return true;
        }

        private void OnShown()
        {
            if (_cards.Count == 0)
            {
                Build();
            }

            if (Selected == null && _cards.Count > 0)
            {
                Select(_cards[0]);
            }
            else if (Selected != null)
            {
                Select(Selected); // the panel cleared its choice when it opened again
            }
        }

        private void Build()
        {
            var catalogue = _catalogue ?? ScenarioCatalogue.Shipped;
            _panel.ScenarioList.Clear();
            foreach (var entry in catalogue.Entries)
            {
                var mapName = _panel.Maps.CardOf(entry.MapId)?.Map.Name ?? entry.MapId;
                var card = new Card(entry, mapName);
                card.Root.clicked += () => Select(card);
                _cards.Add(card);
                _panel.ScenarioList.Add(card.Root);
            }
        }

        private void Select(Card card)
        {
            Selected = card;
            foreach (var c in _cards)
            {
                c.SetSelected(c == card);
            }

            _panel.SetScenario(card.Entry.NewSetup(), card.Entry.MapId);
        }

        /// <summary>Arrow keys step the scenario selection (focus follows), unless the name field has focus.</summary>
        private void OnMove(NavigationMoveEvent evt)
        {
            if (_panel.Step != NewGameStep.Scenario || _cards.Count == 0 || evt.target == _panel.NameField
                || (evt.target is VisualElement ve && _panel.NameField.Contains(ve)))
            {
                return;
            }

            var step = evt.direction switch
            {
                NavigationMoveEvent.Direction.Right => 1,
                NavigationMoveEvent.Direction.Down => 1,
                NavigationMoveEvent.Direction.Left => -1,
                NavigationMoveEvent.Direction.Up => -1,
                _ => 0,
            };
            if (step == 0)
            {
                return;
            }

            evt.StopPropagation();
            _panel.Panel.focusController?.IgnoreEvent(evt);
            var index = Mathf.Clamp(_cards.IndexOf(Selected) + step, 0, _cards.Count - 1);
            Select(_cards[index]);
            _cards[index].Root.Focus();
        }

        /// <summary>One scenario's card: a button with the name, a check badge, the description and the facts.</summary>
        public sealed class Card
        {
            internal Card(ScenarioEntry entry, string mapName)
            {
                Entry = entry;
                Root = new Button { name = "scenario-card-" + entry.Id, tooltip = string.Empty };
                Root.AddToClassList("mogul-button");
                Root.AddToClassList(NewGamePanel.ModeCardClass);
                Root.AddToClassList(CardClass);

                var header = new VisualElement { pickingMode = PickingMode.Ignore };
                header.AddToClassList("mode-card__header");
                Root.Add(header);
                Name = new Label(entry.Name) { name = "scenario-card-name", pickingMode = PickingMode.Ignore };
                Name.AddToClassList("h3");
                Name.AddToClassList("mode-card__name");
                header.Add(Name);

                Check = new VisualElement { name = "scenario-card-check", pickingMode = PickingMode.Ignore };
                Check.AddToClassList("map-card__check");
                Check.AddToClassList("mode-card__check");
                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("map-card__check-icon");
                Check.Add(icon);
                header.Add(Check);

                Description = new Label(entry.Description) { name = "scenario-card-description", pickingMode = PickingMode.Ignore };
                Description.AddToClassList("body");
                Description.AddToClassList("mode-card__description");
                Root.Add(Description);

                Facts = new Label(FactsOf(entry, mapName)) { name = "scenario-card-facts", pickingMode = PickingMode.Ignore };
                Facts.AddToClassList("caption");
                Facts.AddToClassList(FactsClass);
                Root.Add(Facts);
                SetSelected(false);
            }

            public ScenarioEntry Entry { get; }

            public Button Root { get; }

            public Label Name { get; }

            public Label Description { get; }

            /// <summary>"Base map · Normal · Deadline 30 April 2028 · Goals: …".</summary>
            public Label Facts { get; }

            public VisualElement Check { get; }

            public bool IsSelected { get; private set; }

            internal void SetSelected(bool selected)
            {
                IsSelected = selected;
                Root.EnableInClassList(NewGamePanel.ModeSelectedClass, selected);
                Check.style.visibility = selected ? Visibility.Visible : Visibility.Hidden;
            }

            public static string FactsOf(ScenarioEntry entry, string mapName)
            {
                var goals = new List<string>();
                foreach (var g in entry.Goals)
                {
                    goals.Add(g.Description);
                }

                return mapName + " \u00b7 " + entry.Preset + " \u00b7 Deadline " + entry.DeadlineText + "\nGoals: " + string.Join(", ", goals);
            }
        }
    }
}
