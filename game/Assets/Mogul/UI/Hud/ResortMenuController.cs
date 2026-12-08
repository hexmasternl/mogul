using System;
using System.Collections.Generic;
using Mogul.Simulation.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>One row of the Resort menu (design §7); later changes add entries (Save, Finances, …).</summary>
    public sealed class ResortMenuEntry
    {
        public ResortMenuEntry(string id, string label, string iconClass, Action action)
        {
            Id = id;
            Label = label;
            IconClass = iconClass;
            Action = action;
        }

        public string Id { get; }

        public string Label { get; }

        public string IconClass { get; }

        public Action Action { get; }
    }

    /// <summary>
    /// The resort status the pill shows (game-play-open-to-public design §7, which calls it ResortStatus; that name is
    /// taken by the HUD read-out struct in Mogul.Simulation.Views). Paused wins over open or closed.
    /// </summary>
    public enum ResortOpenStatus
    {
        Closed,
        Open,
        Paused,
    }

    /// <summary>
    /// The Resort pill and its drop-down menu (game-hud-resort-menu design §7–§8). A tap on the pill toggles the menu;
    /// choosing an entry, a tap outside (caught and consumed by the dismiss layer) or Escape closes it. Hover never
    /// opens it. It takes part in <see cref="HudPopups"/>, so it closes the drawer and the build row and they close it.
    /// </summary>
    public sealed class ResortMenuController
    {
        public const string SelectedClass = "resort-pill--selected";
        public const string ChevronOpenClass = "resort-pill__chevron--open";
        public const string EntryClass = "resort-menu__entry";
        public const string SettingsId = "settings";
        public const string ClosedText = "Closed to public";
        public const string OpenText = "Open to public";
        public const string PausedSuffix = " · Paused";

        private GameSession _game;

        private readonly HudPopups _popups;
        private readonly List<ResortMenuEntry> _entries = new();

        public ResortMenuController(VisualElement root, HudPopups popups)
        {
            _popups = popups;
            Pill = root.Q<Button>("resort-pill");
            Chevron = root.Q("resort-pill-chevron");
            Menu = root.Q("resort-menu");
            Dismiss = root.Q("resort-menu-dismiss");
            PillIcon = root.Q("resort-pill-icon");
            StatusLine = new Label(ClosedText) { name = "resort-menu-status", focusable = false, pickingMode = PickingMode.Ignore };
            StatusLine.AddToClassList("label");
            StatusLine.AddToClassList("resort-menu__status");
            Menu.Insert(0, StatusLine);
            LevelLine = new Label(LevelText(1, null)) { name = "resort-menu-level", focusable = false, pickingMode = PickingMode.Ignore };
            LevelLine.AddToClassList("caption");
            LevelLine.AddToClassList("resort-menu__status");
            LevelLine.AddToClassList("resort-menu__level");
            Menu.Insert(1, LevelLine);
            LevelBadge = new Label("1") { name = "resort-pill-level", pickingMode = PickingMode.Ignore };
            LevelBadge.AddToClassList("caption");
            LevelBadge.AddToClassList("resort-pill__level");
            PillIcon?.Add(LevelBadge); // on the icon's corner, so the pill keeps its width

            HudFade.HideNow(Menu);
            Pill.clicked += Toggle;
            root.RegisterCallback<PointerDownEvent>(OnAnyPointerDown, TrickleDown.TrickleDown);
            Menu.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Pill.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Pill.RegisterCallback<GeometryChangedEvent>(_ => Place());
            _popups?.Register(HudPopup.ResortMenu, Close);
        }

        public Button Pill { get; }

        public VisualElement Chevron { get; }

        public VisualElement Menu { get; }

        /// <summary>The full-screen layer under the HUD controls that catches taps on the world while the menu is open.</summary>
        public VisualElement Dismiss { get; }

        /// <summary>The resort icon in the pill, tinted by <see cref="Status"/>.</summary>
        public VisualElement PillIcon { get; }

        /// <summary>"Closed to public" / "Open to public" (+ " · Paused") at the top of the menu; not an entry.</summary>
        public Label StatusLine { get; }

        /// <summary>"Level 2 · Lower mountain" under the status line (resort-level spec); not an entry.</summary>
        public Label LevelLine { get; }

        /// <summary>The resort level number on the pill.</summary>
        public Label LevelBadge { get; }

        /// <summary>"Level 2 · Lower mountain"; just "Level 2" without a title.</summary>
        public static string LevelText(int level, string title) => "Level " + level + (string.IsNullOrEmpty(title) ? string.Empty : " · " + title);

        /// <summary>The status the pill shows now.</summary>
        public ResortOpenStatus Status { get; private set; } = ResortOpenStatus.Closed;

        public bool IsOpen { get; private set; }

        /// <summary>Paused wins; otherwise open or closed to the public.</summary>
        public static ResortOpenStatus StatusOf(bool openToPublic, bool paused) =>
            paused ? ResortOpenStatus.Paused : openToPublic ? ResortOpenStatus.Open : ResortOpenStatus.Closed;

        /// <summary>The menu status line for an open state and a paused state.</summary>
        public static string StatusText(bool openToPublic, bool paused) => (openToPublic ? OpenText : ClosedText) + (paused ? PausedSuffix : string.Empty);

        /// <summary>The icon class for a status.</summary>
        public static string IconClassOf(ResortOpenStatus status) => "resort-pill__icon--" + status.ToString().ToLowerInvariant();

        /// <summary>Follows <paramref name="game"/>: its open state and its speed (a new session on continue).</summary>
        public void Use(GameSession game)
        {
            if (_game != null)
            {
                _game.ResortOpenChanged -= OnOpenChanged;
                _game.Speed.Changed -= OnSpeedChanged;
                _game.Level.Changed -= OnLevelChanged;
                _game.Unlocks.ProgressChanged -= RefreshLevel;
            }

            _game = game;
            if (_game != null)
            {
                _game.ResortOpenChanged += OnOpenChanged;
                _game.Speed.Changed += OnSpeedChanged;
                _game.Level.Changed += OnLevelChanged;
                _game.Unlocks.ProgressChanged += RefreshLevel;
            }

            RefreshStatus();
            RefreshLevel();
        }

        /// <summary>Recomputes the status from the session (also called by the HUD refresh).</summary>
        public void RefreshStatus()
        {
            var open = _game != null && _game.OpenToPublic;
            var paused = _game == null || _game.Speed.IsPaused;
            Status = StatusOf(open, paused);
            foreach (ResortOpenStatus s in Enum.GetValues(typeof(ResortOpenStatus)))
            {
                PillIcon?.EnableInClassList(IconClassOf(s), s == Status);
            }

            StatusLine.text = StatusText(open, paused);
        }

        /// <summary>The level badge, the level line and the Land entry's ready marker from the session.</summary>
        public void RefreshLevel()
        {
            var level = _game?.Level.Value ?? 1;
            LevelBadge.text = level.ToString(System.Globalization.CultureInfo.InvariantCulture);
            LevelLine.text = LevelText(level, _game?.Level.Title);
            MarkEntry(ExpansionPanel.EntryId, _game != null && _game.Unlocks.IsReady);
        }

        private void OnLevelChanged(int _) => RefreshLevel();

        /// <summary>Shows or hides an entry's ready marker: a dot plus "Ready" (never colour alone).</summary>
        public void MarkEntry(string id, bool ready)
        {
            var button = EntryButton(id);
            if (button == null)
            {
                return;
            }

            var marker = button.Q("resort-menu-ready");
            if (marker == null)
            {
                marker = new VisualElement { name = "resort-menu-ready", pickingMode = PickingMode.Ignore };
                marker.AddToClassList("resort-menu__ready");
                var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                dot.AddToClassList("resort-menu__ready-dot");
                var text = new Label(ExpansionPanel.ReadyText) { pickingMode = PickingMode.Ignore };
                text.AddToClassList("caption");
                text.AddToClassList("resort-menu__ready-text");
                marker.Add(dot);
                marker.Add(text);
                button.Add(marker);
            }

            marker.style.display = ready ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void OnOpenChanged(bool _) => RefreshStatus();

        private void OnSpeedChanged(GameSpeed _) => RefreshStatus();

        public IReadOnlyList<ResortMenuEntry> Entries => _entries;

        /// <summary>Adds an entry at the end (or at <paramref name="index"/>).</summary>
        public Button AddEntry(ResortMenuEntry entry, int index = -1)
        {
            var button = new Button(() => Choose(entry)) { name = "resort-menu-" + entry.Id };
            button.AddToClassList(EntryClass);
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("hud-icon");
            icon.AddToClassList("resort-menu__icon");
            if (!string.IsNullOrEmpty(entry.IconClass))
            {
                icon.AddToClassList(entry.IconClass);
            }

            var label = new Label(entry.Label) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("label");
            label.AddToClassList("resort-menu__label");
            button.Add(icon);
            button.Add(label);

            if (index < 0 || index >= _entries.Count)
            {
                _entries.Add(entry);
                Menu.Add(button);
            }
            else
            {
                _entries.Insert(index, entry);
                Menu.Insert(Menu.IndexOf(LevelLine) + 1 + index, button);
            }

            return button;
        }

        public Button EntryButton(string id) => Menu.Q<Button>("resort-menu-" + id);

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

        public void Open()
        {
            if (IsOpen)
            {
                return;
            }

            IsOpen = true;
            _popups?.Opened(HudPopup.ResortMenu);
            Pill.AddToClassList(SelectedClass);
            Chevron.AddToClassList(ChevronOpenClass);
            Dismiss.RemoveFromClassList("hud--hidden");
            Place();
            HudFade.Show(Menu);
            if (_entries.Count > 0)
            {
                EntryButton(_entries[0].Id)?.Focus(); // the status line above it is not focusable
            }
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            Pill.RemoveFromClassList(SelectedClass);
            Chevron.RemoveFromClassList(ChevronOpenClass);
            Dismiss.AddToClassList("hud--hidden");
            HudFade.Hide(Menu);
            _popups?.Closed(HudPopup.ResortMenu);
        }

        /// <summary>Runs an entry's action after closing the menu.</summary>
        public void Choose(ResortMenuEntry entry)
        {
            Close();
            entry.Action?.Invoke();
        }

        /// <summary>Hangs the menu under the pill's right edge, at least as wide as the pill, inside the layer.</summary>
        private void Place()
        {
            var layer = Menu.parent;
            if (layer == null || float.IsNaN(Pill.worldBound.width) || float.IsNaN(layer.layout.width))
            {
                return;
            }

            var pill = Pill.worldBound;
            var corner = layer.WorldToLocal(new Vector2(pill.xMax, pill.yMax));
            Menu.style.right = Mathf.Max(0f, layer.layout.width - corner.x);
            Menu.style.top = corner.y + 4f;
            Menu.style.minWidth = Mathf.Max(pill.width, 200f);
        }

        /// <summary>
        /// Any press outside the menu and the pill closes the menu. A press on the world lands on the dismiss layer
        /// (it lies under the HUD controls) and is consumed there; a press on another HUD control still works.
        /// </summary>
        private void OnAnyPointerDown(PointerDownEvent evt)
        {
            if (!IsOpen || evt.target is not VisualElement target || Within(Menu, target) || Within(Pill, target))
            {
                return;
            }

            Close();
            if (target == Dismiss)
            {
                evt.StopPropagation();
            }
        }

        /// <summary>True for <paramref name="element"/> itself and anything inside it (<c>Contains</c> excludes the element).</summary>
        private static bool Within(VisualElement element, VisualElement target) => target == element || element.Contains(target);

        private void OnCancel(NavigationCancelEvent evt)
        {
            if (!IsOpen)
            {
                return;
            }

            evt.StopPropagation();
            Close();
            Pill.Focus();
        }
    }
}
