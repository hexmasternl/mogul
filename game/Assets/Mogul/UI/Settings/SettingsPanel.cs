using System;
using System.Collections.Generic;
using Mogul.UI.Shell;
using UnityEngine.UIElements;

namespace Mogul.UI.Settings
{
    /// <summary>
    /// The settings panel shown over a screen. Every option is a row of tappable segments;
    /// choosing one applies and saves it at once (no Apply step). Close or Escape closes it.
    /// </summary>
    public sealed class SettingsPanel
    {
        public const string SegmentClass = "segment";
        public const string SelectedClass = "segment--selected";

        private readonly VisualElement _host;
        private readonly VisualTreeAsset _asset;
        private readonly SettingsService _settings;
        private readonly IPlatformInfo _platform;
        private readonly List<(Button Button, Func<GameSettings, bool> IsSelected)> _segments = new();
        private TemplateContainer _tree;

        public SettingsPanel(VisualElement host, VisualTreeAsset asset, SettingsService settings, IPlatformInfo platform)
        {
            _host = host;
            _asset = asset;
            _settings = settings;
            _platform = platform;
        }

        public event Action Closed;

        public bool IsOpen => Root != null;

        /// <summary>The panel element while open; null when closed.</summary>
        public VisualElement Root { get; private set; }

        public void Open()
        {
            if (IsOpen)
            {
                return;
            }

            _tree = _asset.Instantiate();
            _tree.pickingMode = PickingMode.Ignore;
            _tree.style.maxWidth = Length.Percent(100);
            _tree.style.maxHeight = Length.Percent(100);
            Root = _tree.Q<VisualElement>("settings-panel");
            _host.Add(_tree);
            _host.pickingMode = PickingMode.Position; // the panel blocks the screen behind it

            _segments.Clear();
            AddSegments(Root.Q("theme-options"), "theme",
                ("Day", s => s.Theme == Theme.Day, s => s.WithTheme(Theme.Day)),
                ("Night", s => s.Theme == Theme.Night, s => s.WithTheme(Theme.Night)));

            var displayModeSetting = Root.Q("display-mode-setting");
            if (_platform.SupportsDisplayMode)
            {
                AddSegments(Root.Q("display-mode-options"), "display-mode",
                    ("Fullscreen", s => s.DisplayMode == DisplayMode.Fullscreen, s => s.WithDisplayMode(DisplayMode.Fullscreen)),
                    ("Windowed", s => s.DisplayMode == DisplayMode.Windowed, s => s.WithDisplayMode(DisplayMode.Windowed)));
            }
            else
            {
                displayModeSetting.RemoveFromHierarchy();
            }

            var scaleOptions = new List<(string, Func<GameSettings, bool>, Func<GameSettings, GameSettings>)>();
            foreach (var scale in GameSettings.AllowedUiScales)
            {
                var value = scale;
                scaleOptions.Add(($"{value}%", s => s.UiScale == value, s => s.WithUiScale(value)));
            }

            AddSegments(Root.Q("ui-scale-options"), "ui-scale", scaleOptions.ToArray());

            Root.Q<Button>("close").clicked += Close;
            Root.RegisterCallback<NavigationCancelEvent>(OnCancel);

            _settings.Changed += OnSettingsChanged;
            Refresh(_settings.Current);

            FocusSelected();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            _settings.Changed -= OnSettingsChanged;
            _tree.RemoveFromHierarchy();
            _tree = null;
            Root = null;
            _segments.Clear();
            _host.pickingMode = PickingMode.Ignore;
            Closed?.Invoke();
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            evt.StopPropagation();
            Close();
        }

        private void AddSegments(VisualElement container, string prefix,
            params (string Label, Func<GameSettings, bool> IsSelected, Func<GameSettings, GameSettings> Apply)[] options)
        {
            foreach (var option in options)
            {
                var apply = option.Apply;
                var button = new Button(() => _settings.Set(apply(_settings.Current)))
                {
                    text = option.Label,
                    name = $"{prefix}-{option.Label.TrimEnd('%').ToLowerInvariant()}",
                };
                button.AddToClassList("mogul-button");
                button.AddToClassList(SegmentClass);
                container.Add(button);
                _segments.Add((button, option.IsSelected));
            }
        }

        private void OnSettingsChanged(GameSettings settings) => Refresh(settings);

        private void Refresh(GameSettings settings)
        {
            foreach (var (button, isSelected) in _segments)
            {
                button.EnableInClassList(SelectedClass, isSelected(settings));
            }
        }

        private void FocusSelected()
        {
            foreach (var (button, isSelected) in _segments)
            {
                if (isSelected(_settings.Current))
                {
                    button.Focus();
                    return;
                }
            }
        }
    }
}
