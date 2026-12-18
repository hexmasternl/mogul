using Mogul.Simulation.Weather;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The weather pill (spec game-hud, game-play-weather design §7): a button with the sky icon, the village
    /// temperature in whole °C, the mid-mountain wind in whole km/h, then the snow depth at the Top and in the Valley
    /// in whole cm, each with its visible label. A click or tap toggles the weather panel; hovering does nothing.
    /// </summary>
    public sealed class WeatherPillController
    {
        public const string OpenClass = "weather-pill--open";

        private static readonly System.Func<float, string> FormatTemperature = HudFormat.Temperature;
        private static readonly System.Func<float, string> FormatSnow = HudFormat.SnowDepth;
        private static readonly System.Func<float, string> FormatWind = HudFormat.Wind;

        private readonly VisualElement _skyIcon;
        private string _skyClass;

        public WeatherPillController(VisualElement pill)
        {
            Root = pill;
            Temperature = HudLabel.Reserving(pill.Q<Label>("weather-temperature"), HudFormat.TemperatureTemplate);
            var wind = pill.Q<Label>("weather-wind");
            Wind = wind != null ? HudLabel.Reserving(wind, HudFormat.WindTemplate) : null;
            SnowTop = HudLabel.Reserving(pill.Q<Label>("weather-snow-top"), HudFormat.SnowDepthTemplate);
            SnowValley = HudLabel.Reserving(pill.Q<Label>("weather-snow-valley"), HudFormat.SnowDepthTemplate);
            _skyIcon = pill.Q("weather-sky");
            if (pill is Button button)
            {
                button.clicked += () => Clicked?.Invoke();
            }
        }

        public VisualElement Root { get; }

        public HudLabel Temperature { get; }

        public HudLabel Wind { get; }

        public HudLabel SnowTop { get; }

        public HudLabel SnowValley { get; }

        /// <summary>
        /// Compact: the wind is hidden on the pill because the top row has no room for it (a narrow window at a large UI
        /// scale; design risk "wider pill"). The wind stays in the weather panel the pill opens.
        /// </summary>
        public bool Compact { get; private set; }

        /// <summary>The width the wind takes on the pill (icon to label), measured before it was hidden.</summary>
        public float WindWidth { get; private set; }

        public void SetCompact(bool compact)
        {
            if (compact == Compact || Wind == null)
            {
                return;
            }

            var icon = Root.Q("weather-wind-icon");
            if (compact)
            {
                var label = Wind.Label.worldBound;
                var start = icon != null ? icon.worldBound.xMin : label.xMin;
                WindWidth = float.IsNaN(label.xMax) ? 0f : label.xMax - start + 8f;
            }

            Compact = compact;
            var display = compact ? DisplayStyle.None : DisplayStyle.Flex;
            Wind.Label.style.display = display;
            if (icon != null)
            {
                icon.style.display = display;
            }
        }

        /// <summary>The sky shown by the icon.</summary>
        public SkyCondition Sky { get; private set; } = SkyCondition.Sun;

        /// <summary>Raised by a click or tap on the pill.</summary>
        public event System.Action Clicked;

        public void Show(float temperatureC, float snowTopCm, float snowValleyCm) => Show(temperatureC, snowTopCm, snowValleyCm, Sky, 0f);

        public void Show(float temperatureC, float snowTopCm, float snowValleyCm, SkyCondition sky, float windKmh)
        {
            // Keys are the rounded figures, so 114.2 → 114.4 cm writes nothing.
            Temperature.Show(HudFormat.Round(temperatureC), temperatureC, FormatTemperature);
            Wind?.Show(System.Math.Max(0L, HudFormat.Round(windKmh)), windKmh, FormatWind);
            SnowTop.Show(System.Math.Max(0L, HudFormat.Round(snowTopCm)), snowTopCm, FormatSnow);
            SnowValley.Show(System.Math.Max(0L, HudFormat.Round(snowValleyCm)), snowValleyCm, FormatSnow);
            ShowSky(sky);
        }

        private void ShowSky(SkyCondition sky)
        {
            var cls = SkyIconClass(sky);
            if (_skyIcon == null || cls == _skyClass)
            {
                Sky = sky;
                return;
            }

            if (_skyClass != null)
            {
                _skyIcon.RemoveFromClassList(_skyClass);
            }
            else
            {
                _skyIcon.RemoveFromClassList("hud-icon--sun");
            }

            _skyIcon.AddToClassList(cls);
            _skyClass = cls;
            Sky = sky;
        }

        /// <summary>The icon class of a sky condition.</summary>
        public static string SkyIconClass(SkyCondition sky) => sky switch
        {
            SkyCondition.PartlyCloudy => "hud-icon--sky-partly",
            SkyCondition.Cloudy => "hud-icon--sky-cloudy",
            SkyCondition.Fog => "hud-icon--sky-fog",
            SkyCondition.Snow => "hud-icon--sky-snow",
            SkyCondition.Rain => "hud-icon--sky-rain",
            _ => "hud-icon--sun",
        };

        /// <summary>The text label of a sky condition (icons always come with one in the panel).</summary>
        public static string SkyName(SkyCondition sky) => sky switch
        {
            SkyCondition.PartlyCloudy => "Partly cloudy",
            SkyCondition.Cloudy => "Cloudy",
            SkyCondition.Fog => "Fog",
            SkyCondition.Snow => "Snow",
            SkyCondition.Rain => "Rain",
            _ => "Sunny",
        };
    }
}
