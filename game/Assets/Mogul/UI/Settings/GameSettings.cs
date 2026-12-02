using System;
using System.Collections.Generic;

namespace Mogul.UI.Settings
{
    public enum Theme
    {
        Day,
        Night,
    }

    public enum DisplayMode
    {
        Fullscreen,
        Windowed,
    }

    /// <summary>
    /// The player's preferences. Immutable; use the <c>With…</c> methods to change a value.
    /// Plain C# with no Unity calls, so it is covered by fast edit-mode tests.
    /// </summary>
    public sealed class GameSettings : IEquatable<GameSettings>
    {
        public static readonly IReadOnlyList<int> AllowedUiScales = new[] { 85, 100, 115, 130 };

        public const Theme DefaultTheme = Theme.Day;
        public const DisplayMode DefaultDisplayMode = DisplayMode.Fullscreen;
        public const int DefaultUiScale = 100;

        public static GameSettings Default { get; } = new(DefaultTheme, DefaultDisplayMode, DefaultUiScale);

        public GameSettings(Theme theme, DisplayMode displayMode, int uiScale)
        {
            if (!IsAllowedUiScale(uiScale))
            {
                throw new ArgumentOutOfRangeException(nameof(uiScale), uiScale, "UI scale must be one of 85, 100, 115, 130");
            }

            Theme = theme;
            DisplayMode = displayMode;
            UiScale = uiScale;
        }

        public Theme Theme { get; }
        public DisplayMode DisplayMode { get; }

        /// <summary>UI scale in percent: 85, 100, 115 or 130.</summary>
        public int UiScale { get; }

        public float UiScaleFactor => UiScale / 100f;

        public static bool IsAllowedUiScale(int value)
        {
            foreach (var allowed in AllowedUiScales)
            {
                if (allowed == value)
                {
                    return true;
                }
            }

            return false;
        }

        public GameSettings WithTheme(Theme theme) => new(theme, DisplayMode, UiScale);
        public GameSettings WithDisplayMode(DisplayMode mode) => new(Theme, mode, UiScale);
        public GameSettings WithUiScale(int uiScale) => new(Theme, DisplayMode, uiScale);

        public bool Equals(GameSettings other) =>
            other is not null && Theme == other.Theme && DisplayMode == other.DisplayMode && UiScale == other.UiScale;

        public override bool Equals(object obj) => Equals(obj as GameSettings);
        public override int GetHashCode() => HashCode.Combine(Theme, DisplayMode, UiScale);
        public override string ToString() => $"Theme={Theme}, DisplayMode={DisplayMode}, UiScale={UiScale}%";
    }
}
