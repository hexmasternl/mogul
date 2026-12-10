using System.Collections.Generic;
using Mogul.Simulation.Viewing;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The HUD's overlay control (map-overlays spec "Overlays button", "One overlay at a time", "Legend"; design §5). An
    /// Overlays button in the bottom-left slot, next to Main menu, unfolds a column of one button per available overlay
    /// above it; tapping one turns it on (the one that was on goes off), tapping the active one turns it off. Folding the
    /// column leaves the overlay on, and the Overlays button then shows its icon with a selected ring. While an overlay is
    /// on, a legend above the column lists its bands (swatch, icon, label with numbers) with collapse and close buttons.
    /// Every control is a button of at least 44 × 44 reference pixels; nothing needs hover or right-click.
    /// </summary>
    public sealed class MapOverlayControl
    {
        public const string GroupName = "overlay-group";
        public const string ButtonName = "overlays-button";
        public const string ColumnName = "overlay-column";
        public const string LegendName = "overlay-legend";
        public const string DefaultIcon = "hud-icon--top";

        /// <summary>Seconds between availability checks while the column is open.</summary>
        public const float AvailabilitySeconds = 0.5f;

        private readonly MapOverlayService _service;
        private readonly Dictionary<string, Button> _buttons = new Dictionary<string, Button>();
        private string _buttonIcon = DefaultIcon;
        private string _legendFor;
        private float _sinceAvailability;

        public MapOverlayControl(VisualElement root, MapOverlayService service)
        {
            _service = service;
            Group = new VisualElement { name = GroupName, pickingMode = PickingMode.Ignore };
            Group.AddToClassList("overlay-group");

            Stack = new VisualElement { name = "overlay-stack", pickingMode = PickingMode.Ignore };
            Stack.AddToClassList("overlay-stack");
            Group.Add(Stack);

            Legend = BuildLegend();
            Stack.Add(Legend);
            Column = new VisualElement { name = ColumnName, pickingMode = PickingMode.Ignore };
            Column.AddToClassList("overlay-column");
            Stack.Add(Column);

            Button = new Button(Toggle) { name = ButtonName, text = string.Empty, tooltip = "Overlays" };
            Button.AddToClassList("mogul-button");
            Button.AddToClassList("overlays-button");
            ButtonIcon = new VisualElement { name = "overlays-button-icon", pickingMode = PickingMode.Ignore };
            ButtonIcon.AddToClassList("hud-icon");
            ButtonIcon.AddToClassList(DefaultIcon);
            Button.Add(ButtonIcon);
            var label = new Label("Overlays") { pickingMode = PickingMode.Ignore };
            label.AddToClassList("label");
            label.AddToClassList("overlays-button__label");
            Button.Add(label);
            Group.Add(Button);

            var host = root?.Q("hud-bottom-left") ?? root;
            host?.Add(Group);

            SetOpen(false);
            RebuildColumn();
            if (_service != null)
            {
                _service.ActiveChanged += Sync;
                _service.OverlaysChanged += RebuildColumn;
            }

            Sync();
        }

        public VisualElement Group { get; }

        public VisualElement Stack { get; }

        /// <summary>The Overlays button.</summary>
        public Button Button { get; }

        public VisualElement ButtonIcon { get; }

        public VisualElement Column { get; }

        public VisualElement Legend { get; }

        public Label LegendTitle { get; private set; }

        public VisualElement LegendTitleIcon { get; private set; }

        public VisualElement LegendBody { get; private set; }

        public Button CollapseButton { get; private set; }

        public Button CloseButton { get; private set; }

        public bool IsOpen { get; private set; }

        public bool IsLegendShown => Legend.style.display != DisplayStyle.None;

        public bool IsLegendCollapsed => Legend.ClassListContains("overlay-legend--collapsed");

        /// <summary>The column's button for an overlay (null when unknown).</summary>
        public Button ButtonOf(string id) => _buttons.TryGetValue(id, out var b) ? b : null;

        /// <summary>Whether the column shows the overlay's button (registered and available).</summary>
        public bool Shows(string id) => _buttons.TryGetValue(id, out var b) && b.style.display != DisplayStyle.None;

        /// <summary>The legend rows shown now (one per band).</summary>
        public IEnumerable<VisualElement> LegendRows => LegendBody.Children();

        public void Toggle() => SetOpen(!IsOpen);

        public void Open() => SetOpen(true);

        public void Close() => SetOpen(false);

        /// <summary>Collapses the legend to its title bar, or expands it again.</summary>
        public void ToggleLegend()
        {
            var collapsed = !IsLegendCollapsed;
            Legend.EnableInClassList("overlay-legend--collapsed", collapsed);
            CollapseButton.tooltip = collapsed ? "Expand" : "Collapse";
            CollapseButton.text = collapsed ? "+" : "–";
        }

        /// <summary>Every frame: while the column is open, buttons follow the overlays' availability.</summary>
        public void Tick(float realDeltaTime)
        {
            if (!IsOpen)
            {
                return;
            }

            _sinceAvailability += realDeltaTime;
            if (_sinceAvailability >= AvailabilitySeconds)
            {
                _sinceAvailability = 0f;
                UpdateAvailability();
            }
        }

        public void Dispose()
        {
            if (_service != null)
            {
                _service.ActiveChanged -= Sync;
                _service.OverlaysChanged -= RebuildColumn;
            }

            Group.RemoveFromHierarchy();
        }

        private void SetOpen(bool open)
        {
            IsOpen = open;
            Column.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            if (open)
            {
                UpdateAvailability();
            }
        }

        private void RebuildColumn()
        {
            Column.Clear();
            _buttons.Clear();
            if (_service == null)
            {
                return;
            }

            foreach (var overlay in _service.Overlays)
            {
                var id = overlay.Id;
                var button = new Button(() => _service.SetActive(id)) { name = "overlay-button-" + id, text = string.Empty };
                button.AddToClassList("mogul-button");
                button.AddToClassList("overlay-button");
                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("hud-icon");
                icon.AddToClassList(overlay.IconClass);
                button.Add(icon);
                var label = new Label(overlay.Title) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("label");
                label.AddToClassList("overlay-button__label");
                button.Add(label);
                Column.Add(button);
                _buttons[id] = button;
            }

            UpdateAvailability();
            Sync();
        }

        private void UpdateAvailability()
        {
            if (_service == null)
            {
                return;
            }

            foreach (var overlay in _service.Overlays)
            {
                if (_buttons.TryGetValue(overlay.Id, out var button))
                {
                    var display = overlay.IsAvailable ? DisplayStyle.Flex : DisplayStyle.None;
                    if (button.style.display != display)
                    {
                        button.style.display = display;
                    }
                }
            }
        }

        /// <summary>Marks the active overlay's button, sets the Overlays button's icon and fills the legend.</summary>
        private void Sync()
        {
            var active = _service?.Active;
            foreach (var pair in _buttons)
            {
                pair.Value.EnableInClassList("overlay-button--active", active != null && pair.Key == active.Id);
            }

            var icon = active != null ? active.IconClass : DefaultIcon;
            if (icon != _buttonIcon)
            {
                ButtonIcon.RemoveFromClassList(_buttonIcon);
                ButtonIcon.AddToClassList(icon);
                _buttonIcon = icon;
            }

            Button.EnableInClassList("overlays-button--selected", active != null);
            Legend.style.display = active != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (active == null)
            {
                _legendFor = null;
                return;
            }

            if (_legendFor == active.Id)
            {
                return;
            }

            _legendFor = active.Id;
            if (LegendTitleIcon.userData is string old)
            {
                LegendTitleIcon.RemoveFromClassList(old);
            }

            LegendTitleIcon.AddToClassList(active.IconClass);
            LegendTitleIcon.userData = active.IconClass;
            LegendTitle.text = active.Title;
            LegendBody.Clear();
            foreach (var band in active.Legend)
            {
                LegendBody.Add(Row(band));
            }
        }

        private VisualElement BuildLegend()
        {
            var legend = new VisualElement { name = LegendName };
            legend.AddToClassList("panel");
            legend.AddToClassList("overlay-legend");
            var bar = new VisualElement { name = "overlay-legend-title-bar" };
            bar.AddToClassList("panel__title-bar");
            bar.AddToClassList("overlay-legend__title-bar");
            LegendTitleIcon = new VisualElement { pickingMode = PickingMode.Ignore };
            LegendTitleIcon.AddToClassList("hud-icon");
            bar.Add(LegendTitleIcon);
            LegendTitle = new Label { name = "overlay-legend-title", pickingMode = PickingMode.Ignore };
            LegendTitle.AddToClassList("h3");
            LegendTitle.AddToClassList("panel__title");
            LegendTitle.AddToClassList("overlay-legend__title");
            bar.Add(LegendTitle);
            CollapseButton = new Button(ToggleLegend) { name = "overlay-legend-collapse", text = "–", tooltip = "Collapse" };
            CollapseButton.AddToClassList("overlay-legend__control");
            bar.Add(CollapseButton);
            CloseButton = new Button(() => _service?.SetActive(null)) { name = "overlay-legend-close", text = string.Empty, tooltip = "Turn the overlay off" };
            CloseButton.AddToClassList("overlay-legend__control");
            var x = new VisualElement { pickingMode = PickingMode.Ignore };
            x.AddToClassList("hud-icon");
            x.AddToClassList("hud-icon--dismiss");
            CloseButton.Add(x);
            bar.Add(CloseButton);
            legend.Add(bar);
            LegendBody = new VisualElement { name = "overlay-legend-body", pickingMode = PickingMode.Ignore };
            LegendBody.AddToClassList("panel__body");
            LegendBody.AddToClassList("overlay-legend__body");
            legend.Add(LegendBody);
            return legend;
        }

        /// <summary>One legend row: a swatch in the band's token with its icon on top, and "Label numbers".</summary>
        public static VisualElement Row(OverlayBand band)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("overlay-legend__row");
            var swatch = new VisualElement { name = "overlay-swatch", pickingMode = PickingMode.Ignore };
            swatch.AddToClassList("overlay-swatch");
            var fill = new VisualElement { name = "overlay-swatch-fill", pickingMode = PickingMode.Ignore };
            fill.AddToClassList("overlay-swatch__fill");
            fill.AddToClassList(Mogul.UI.Game.OverlayStyle.SwatchClass(band.ColourToken));
            fill.style.opacity = band.SwatchOpacity;
            swatch.Add(fill);
            swatch.Add(Mark(band.IconClass));
            row.Add(swatch);
            var label = new Label(band.Text) { name = "overlay-legend-label", pickingMode = PickingMode.Ignore };
            label.AddToClassList("body");
            label.AddToClassList("overlay-legend__row-label");
            row.Add(label);
            return row;
        }

        /// <summary>A band icon: a HUD icon, or a piste shape or level bars drawn with boxes.</summary>
        public static VisualElement Mark(string iconClass)
        {
            var mark = new VisualElement { name = "overlay-band-icon", pickingMode = PickingMode.Ignore };
            if (iconClass == null || !iconClass.StartsWith("overlay-mark", System.StringComparison.Ordinal))
            {
                mark.AddToClassList("hud-icon");
                if (iconClass != null)
                {
                    mark.AddToClassList(iconClass);
                }

                return mark;
            }

            mark.AddToClassList("overlay-mark");
            mark.AddToClassList(iconClass);
            if (iconClass.StartsWith("overlay-mark--level-", System.StringComparison.Ordinal))
            {
                int.TryParse(iconClass.Substring("overlay-mark--level-".Length), out var level);
                if (level == 0)
                {
                    var empty = new VisualElement { pickingMode = PickingMode.Ignore };
                    empty.AddToClassList("overlay-mark__bar");
                    empty.AddToClassList("overlay-mark__bar--empty");
                    mark.Add(empty);
                }

                for (var i = 1; i <= level; i++)
                {
                    var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                    bar.AddToClassList("overlay-mark__bar");
                    bar.style.height = 3 + 3 * i;
                    mark.Add(bar);
                }

                return mark;
            }

            var shapes = iconClass == OverlayLegends.MarkDoubleDiamond ? 2 : 1;
            for (var i = 0; i < shapes; i++)
            {
                var shape = new VisualElement { pickingMode = PickingMode.Ignore };
                shape.AddToClassList("overlay-mark__shape");
                mark.Add(shape);
            }

            return mark;
        }
    }
}
