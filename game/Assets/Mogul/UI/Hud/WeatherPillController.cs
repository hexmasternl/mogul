using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The weather pill (spec game-hud): the village temperature in whole °C, then the snow depth at the Top and in
    /// the Valley in whole cm, each with its visible label.
    /// </summary>
    public sealed class WeatherPillController
    {
        private static readonly System.Func<float, string> FormatTemperature = HudFormat.Temperature;
        private static readonly System.Func<float, string> FormatSnow = HudFormat.SnowDepth;

        public WeatherPillController(VisualElement pill)
        {
            Root = pill;
            Temperature = new HudLabel(pill.Q<Label>("weather-temperature"));
            SnowTop = new HudLabel(pill.Q<Label>("weather-snow-top"));
            SnowValley = new HudLabel(pill.Q<Label>("weather-snow-valley"));
        }

        public VisualElement Root { get; }

        public HudLabel Temperature { get; }

        public HudLabel SnowTop { get; }

        public HudLabel SnowValley { get; }

        public void Show(float temperatureC, float snowTopCm, float snowValleyCm)
        {
            // Keys are the rounded figures, so 114.2 → 114.4 cm writes nothing.
            Temperature.Show(HudFormat.Round(temperatureC), temperatureC, FormatTemperature);
            SnowTop.Show(System.Math.Max(0L, HudFormat.Round(snowTopCm)), snowTopCm, FormatSnow);
            SnowValley.Show(System.Math.Max(0L, HudFormat.Round(snowValleyCm)), snowValleyCm, FormatSnow);
        }
    }
}
