using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Mogul.UI.Settings
{
    /// <summary>
    /// Maps <see cref="GameSettings"/> to and from the versioned JSON file:
    /// <c>{ "version": 1, "theme": "day", "displayMode": "fullscreen", "uiScale": 100 }</c>.
    /// Parsing never throws: each field is validated on its own and falls back to its default.
    /// </summary>
    public static class GameSettingsJson
    {
        public const int CurrentVersion = 1;

        public static string Serialize(GameSettings settings)
        {
            var json = new JObject
            {
                ["version"] = CurrentVersion,
                ["theme"] = settings.Theme == Theme.Night ? "night" : "day",
                ["displayMode"] = settings.DisplayMode == DisplayMode.Windowed ? "windowed" : "fullscreen",
                ["uiScale"] = settings.UiScale,
            };
            return json.ToString(Formatting.Indented) + "\n";
        }

        public static GameSettings Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return GameSettings.Default;
            }

            JObject json;
            try
            {
                json = JObject.Parse(text);
            }
            catch (JsonException)
            {
                return GameSettings.Default;
            }

            return new GameSettings(ReadTheme(json), ReadDisplayMode(json), ReadUiScale(json));
        }

        private static Theme ReadTheme(JObject json) =>
            ReadString(json, "theme") switch
            {
                "day" => Theme.Day,
                "night" => Theme.Night,
                _ => GameSettings.DefaultTheme,
            };

        private static DisplayMode ReadDisplayMode(JObject json) =>
            ReadString(json, "displayMode") switch
            {
                "fullscreen" => DisplayMode.Fullscreen,
                "windowed" => DisplayMode.Windowed,
                _ => GameSettings.DefaultDisplayMode,
            };

        private static int ReadUiScale(JObject json)
        {
            var token = json["uiScale"];
            if (token is { Type: JTokenType.Integer })
            {
                var value = token.Value<long>();
                if (value is >= int.MinValue and <= int.MaxValue && GameSettings.IsAllowedUiScale((int)value))
                {
                    return (int)value;
                }
            }

            return GameSettings.DefaultUiScale;
        }

        private static string ReadString(JObject json, string name)
        {
            var token = json[name];
            return token is { Type: JTokenType.String }
                ? token.Value<string>()?.Trim().ToLowerInvariant()
                : null;
        }
    }
}
