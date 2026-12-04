using System;
using System.Collections.Generic;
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

        private readonly HudPopups _popups;
        private readonly List<ResortMenuEntry> _entries = new();

        public ResortMenuController(VisualElement root, HudPopups popups)
        {
            _popups = popups;
            Pill = root.Q<Button>("resort-pill");
            Chevron = root.Q("resort-pill-chevron");
            Menu = root.Q("resort-menu");
            Dismiss = root.Q("resort-menu-dismiss");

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

        public bool IsOpen { get; private set; }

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
                Menu.Insert(index, button);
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
            if (Menu.childCount > 0)
            {
                Menu[0].Focus();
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
