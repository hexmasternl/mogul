using System;
using System.Collections.Generic;
using Mogul.UI.Hud;
using UnityEngine.UIElements;

namespace Mogul.UI.Build
{
    /// <summary>
    /// The Build button and its fold-up row (game-player-hud design §6, spec build-menu): Build at the bottom
    /// centre opens and closes a row of Slopes, Lifts, Accommodation and Services tiles above it and shows as selected while
    /// the row is open. A tile whose category has no registered tool is disabled with "Coming soon". Choosing an
    /// available tile folds the row away and starts its tool through the <see cref="BuildToolRegistry"/>; while a
    /// tool runs the whole group hides, and it comes back with the row closed when the tool ends. Arrow keys move
    /// between the tiles and Build, Cancel (Escape) folds the row away and returns focus to Build.
    /// </summary>
    public sealed class BuildMenuController
    {
        public const string SelectedClass = "build-button--selected";
        public const string HiddenClass = "build--hidden";
        public const string ComingSoon = "Coming soon";

        public static readonly BuildCategory[] Order =
        {
            BuildCategory.Slopes, BuildCategory.Lifts, BuildCategory.Accommodation, BuildCategory.Services, BuildCategory.FoodAndDrink,
        };

        private readonly Dictionary<BuildCategory, Button> _tiles = new Dictionary<BuildCategory, Button>();

        public BuildMenuController(VisualElement root, BuildToolRegistry registry)
        {
            Registry = registry;
            Group = root.Q("build-group");
            Row = root.Q("build-row");
            BuildButton = root.Q<Button>("build");
            Layer = root.Q("build-tool-layer");
            Registry.ToolLayer = Layer;

            foreach (var category in Order)
            {
                var tile = root.Q<Button>(TileName(category));
                var chosen = category;
                tile.clicked += () => Choose(chosen);
                _tiles[category] = tile;
            }

            BuildButton.clicked += Toggle;
            Group.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Group.RegisterCallback<NavigationMoveEvent>(OnMove);
            Registry.Registered += _ => RefreshAvailability();
            Registry.ActiveToolChanged += OnActiveToolChanged;

            HudFade.HideNow(Row);
            RefreshAvailability();
        }

        public BuildToolRegistry Registry { get; }

        /// <summary>The Build button and the row above it.</summary>
        public VisualElement Group { get; }

        public VisualElement Row { get; }

        public Button BuildButton { get; }

        /// <summary>Where the active tool puts its UI.</summary>
        public VisualElement Layer { get; }

        /// <summary>The running tool, if any.</summary>
        public IBuildTool Active => Registry.Active;

        public bool IsOpen { get; private set; }

        public bool BuildButtonVisible => !Group.ClassListContains(HiddenClass);

        public static string TileName(BuildCategory category) =>
            category == BuildCategory.FoodAndDrink ? "build-tile-food-drink" : "build-tile-" + category.ToString().ToLowerInvariant();

        public Button TileOf(BuildCategory category) => _tiles[category];

        public void Open()
        {
            if (IsOpen || Active != null)
            {
                return;
            }

            IsOpen = true;
            _popups?.Opened(HudPopup.BuildRow);
            BuildButton.AddToClassList(SelectedClass);
            HudFade.Show(Row);
        }

        /// <summary>The top popups the build row takes part in (game-hud-resort-menu design §8); null outside the HUD.</summary>
        public HudPopups Popups
        {
            get => _popups;
            set
            {
                _popups = value;
                _popups?.Register(HudPopup.BuildRow, Close);
            }
        }

        private HudPopups _popups;

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            _popups?.Closed(HudPopup.BuildRow);
            IsOpen = false;
            BuildButton.RemoveFromClassList(SelectedClass);
            HudFade.Hide(Row);
        }

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        /// <summary>Starts a category's tool, as choosing its tile does; nothing happens if it has none.</summary>
        public bool Choose(BuildCategory category)
        {
            if (!Registry.IsAvailable(category) || Active != null)
            {
                return false;
            }

            Close();
            HudFade.HideNow(Row);
            return Registry.Start(category);
        }

        private void RefreshAvailability()
        {
            foreach (var category in Order)
            {
                var available = Registry.IsAvailable(category);
                var tile = _tiles[category];
                tile.SetEnabled(available);
                tile.Q<Label>(className: "build-tile__soon").text = available ? string.Empty : ComingSoon;
                tile.Q<Label>(className: "build-tile__soon").EnableInClassList(HiddenClass, available);
            }
        }

        private void OnActiveToolChanged()
        {
            var running = Active != null;
            if (running)
            {
                IsOpen = false;
                _popups?.Closed(HudPopup.BuildRow);
                BuildButton.RemoveFromClassList(SelectedClass);
                HudFade.HideNow(Row);
            }

            Group.EnableInClassList(HiddenClass, running);
            if (!running)
            {
                BuildButton.Focus();
            }
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            if (!IsOpen)
            {
                return;
            }

            Close();
            BuildButton.Focus();
            evt.StopPropagation();
            Group.focusController?.IgnoreEvent(evt);
        }

        private void OnMove(NavigationMoveEvent evt)
        {
            var focused = evt.target as VisualElement;
            var enabled = new List<Button>();
            foreach (var category in Order)
            {
                if (_tiles[category].enabledSelf)
                {
                    enabled.Add(_tiles[category]);
                }
            }

            VisualElement next = null;
            var index = focused is Button button ? enabled.IndexOf(button) : -1;
            switch (evt.direction)
            {
                case NavigationMoveEvent.Direction.Left when index > 0:
                    next = enabled[index - 1];
                    break;
                case NavigationMoveEvent.Direction.Right when index >= 0 && index < enabled.Count - 1:
                    next = enabled[index + 1];
                    break;
                case NavigationMoveEvent.Direction.Down when index >= 0:
                    next = BuildButton;
                    break;
                case NavigationMoveEvent.Direction.Up when focused == BuildButton && IsOpen && enabled.Count > 0:
                    next = enabled[0];
                    break;
            }

            if (next != null)
            {
                next.Focus();
                evt.StopPropagation();
                Group.focusController?.IgnoreEvent(evt); // keep the panel's own spatial navigation from moving focus again
            }
        }
    }
}
