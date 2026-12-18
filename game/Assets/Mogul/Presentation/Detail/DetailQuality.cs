using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Detail
{
    /// <summary>
    /// The quality switch of the detail shaders (game-art-detail-foundation 3.2, design D4): on the Low quality tier the
    /// global keyword <see cref="LowKeyword"/> makes Mogul/PaletteDetail and Mogul/SnowLitDetail skip the detail normal
    /// and smoothness samples; palette, detail tint and AO stay. The same model and material assets serve every tier.
    /// Follows the active quality level from the first scene load on.
    /// </summary>
    public static class DetailQuality
    {
        public const string LowKeyword = "_MOGUL_DETAIL_LOW";

        /// <summary>The quality levels (by name, ProjectSettings/QualitySettings) that drop the detail normal map.</summary>
        public static readonly string[] LowLevels = { "Low" };

        private static GlobalKeyword? _keyword;

        private static GlobalKeyword Keyword => _keyword ??= GlobalKeyword.Create(LowKeyword);

        /// <summary>True when the global keyword is on.</summary>
        public static bool IsLowActive => Shader.IsKeywordEnabled(Keyword);

        /// <summary>True for a quality level whose name is one of <see cref="LowLevels"/>.</summary>
        public static bool IsLowLevel(int level)
        {
            var names = QualitySettings.names;
            return level >= 0 && level < names.Length && System.Array.IndexOf(LowLevels, names[level]) >= 0;
        }

        /// <summary>Sets the keyword for the active quality level.</summary>
        public static void Apply() => Shader.SetKeyword(Keyword, IsLowLevel(QualitySettings.GetQualityLevel()));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialise()
        {
            QualitySettings.activeQualityLevelChanged -= OnQualityChanged;
            QualitySettings.activeQualityLevelChanged += OnQualityChanged;
            Apply();
        }

        private static void OnQualityChanged(int previous, int current) => Apply();
    }
}
