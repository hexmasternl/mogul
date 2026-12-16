#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Mogul.Simulation.Snow;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>
    /// Development-only snow controls (design §14): a bottom-right "Snow (debug)" toggle that opens Light snow
    /// (1 cm/h), Heavy snow (4 cm/h), Stop and Reset. Every control is a ≥44×44 button that works with a click
    /// or a tap. Built in code and compiled only into the editor and development builds. When the player HUD's
    /// Debug panel lands, these buttons move into it as a section.
    /// </summary>
    public sealed class SnowDebugPanel
    {
        public const float LightRate = 1f;
        public const float HeavyRate = 4f;

        public const string ToggleName = "snow-debug-toggle";
        public const string PanelName = "snow-debug-panel";
        public const string LightName = "snow-light";
        public const string HeavyName = "snow-heavy";
        public const string StopName = "snow-stop";
        public const string ResetName = "snow-reset";
        public const string WeatherName = "snow-weather";
        public const string StatusName = "snow-status";
        public const string ApartmentCycleName = "snow-apartment-cycle";
        public const string NightLightCycleName = "night-light-cycle";

        private readonly VisualElement _panel;
        private readonly Label _status;

        private SnowDebugPanel(VisualElement host)
        {
            Root = new VisualElement { name = "snow-debug", pickingMode = PickingMode.Ignore };
            Root.style.alignItems = Align.FlexEnd;

            _panel = new VisualElement { name = PanelName };
            _panel.AddToClassList("panel");
            _panel.style.marginBottom = 8;
            _panel.style.display = DisplayStyle.None;

            var title = new VisualElement();
            title.AddToClassList("panel__title-bar");
            var titleLabel = new Label("Snow (debug)");
            titleLabel.AddToClassList("label");
            titleLabel.AddToClassList("panel__title");
            title.Add(titleLabel);
            _panel.Add(title);

            var body = new VisualElement();
            body.AddToClassList("panel__body");
            _status = new Label { name = StatusName };
            _status.AddToClassList("caption");
            _status.style.marginBottom = 8;
            body.Add(_status);

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.flexWrap = Wrap.Wrap;
            row.Add(Action(LightName, "Light snow", () => SnowControls.Current?.SetRate(LightRate)));
            row.Add(Action(HeavyName, "Heavy snow", () => SnowControls.Current?.SetRate(HeavyRate)));
            row.Add(Action(StopName, "Stop", () => SnowControls.Current?.SetRate(0f)));
            row.Add(Action(WeatherName, "Weather", () => SnowControls.Current?.UseWeather()));
            row.Add(Action(ResetName, "Reset", () => SnowControls.Current?.ResetSnow()));
            row.Add(Action(ApartmentCycleName, "Apartment snow: cycle", () =>
            {
                BuildingSnowDebug.Current?.CycleOverride();
                UpdateStatus();
            }));
            // Night lights (game-play-building-night-lights design D7), next to the building snow override.
            row.Add(Action(NightLightCycleName, "Night lights: cycle", () =>
            {
                Mogul.Simulation.Lighting.NightLightDebug.Current?.CycleOverride();
                UpdateStatus();
            }));
            body.Add(row);
            _panel.Add(body);

            Toggle = Action(ToggleName, "Snow (debug)", () => IsOpen = !IsOpen);
            Toggle.style.marginRight = 0;

            Root.Add(_panel);
            Root.Add(Toggle);
            host.Add(Root);

            UpdateStatus();
            Root.schedule.Execute(UpdateStatus).Every(250);
        }

        public VisualElement Root { get; }

        public Button Toggle { get; }

        public bool IsOpen
        {
            get => _panel.style.display == DisplayStyle.Flex;
            set
            {
                _panel.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
                UpdateStatus();
            }
        }

        /// <summary>Adds the controls to the HUD's debug stack (bottom right, inside its safe area).</summary>
        public static SnowDebugPanel Attach(VisualElement host) => new SnowDebugPanel(host);

        private static Button Action(string name, string text, System.Action clicked)
        {
            var button = new Button(clicked) { name = name, text = text };
            button.AddToClassList("mogul-button");
            // 48, not 44: layout snaps to physical pixels at the panel scale, which can shave a fraction off.
            button.style.minWidth = 48;
            button.style.minHeight = 48;
            button.style.flexShrink = 0;
            button.style.marginRight = 8;
            button.style.marginTop = 4;
            return button;
        }

        private void UpdateStatus()
        {
            var controls = SnowControls.Current;
            _status.text = controls == null
                ? "No snow in this scene"
                : controls.RateCmPerHour > 0f
                    ? $"Snowing {controls.RateCmPerHour:0.#} cm/h · {controls.NewSnowCm:0.0} cm new"
                    : $"Not snowing · {controls.NewSnowCm:0.0} cm new";
            var buildings = BuildingSnowDebug.Current;
            if (buildings != null)
            {
                _status.text += buildings.Override is { } level
                    ? $"\nApartments: {level} (override)"
                    : $"\nApartments: {buildings.DepthLevel}";
            }

            if (Mogul.Simulation.Lighting.NightLightDebug.Current is { } lights)
            {
                _status.text += $"\nNight lights: {lights.Override}";
            }
        }
    }
}
#endif
