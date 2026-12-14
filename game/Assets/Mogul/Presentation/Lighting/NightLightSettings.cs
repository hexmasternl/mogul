using Mogul.Simulation.Lighting;
using UnityEngine;

namespace Mogul.Presentation.Lighting
{
    /// <summary>
    /// The night-light tuning values (game-play-building-night-lights design D4), tunable without code: the switch-on
    /// band, the fade, the accommodation shares, the venue closing times, and the colour and strength of lit glazing.
    /// The defaults are the rule constants of <see cref="NightLightRules"/>; the presenter pushes them as shader globals.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Night light settings", fileName = "NightLightSettings")]
    public sealed class NightLightSettings : ScriptableObject
    {
        public const string AssetPath = "Assets/Mogul/Content/Settings/NightLightSettings.asset";

        /// <summary>The design system's `gold` (f5b942), the warm interior light.</summary>
        public static readonly Color Gold = new Color(0xf5 / 255f, 0xb9 / 255f, 0x42 / 255f, 1f);

        public const float DefaultIntensity = 2.5f;

        [Tooltip("Switch-on band, fade, shares and closing times (clock hours).")]
        public NightLightTuning Tuning = NightLightTuning.Default;

        [Tooltip("Colour of lit glazing (design token gold).")]
        public Color LightColour = Gold;

        [Tooltip("Emission strength of a fully lit window, tuned against the night ambient level.")]
        [Min(0f)] public float Intensity = DefaultIntensity;

        [Tooltip("Emission strength of a fully lit impostor window mask.")]
        [Min(0f)] public float ImpostorIntensity = DefaultIntensity;

        /// <summary>Bumped by OnValidate so the presenter re-pushes the globals after an inspector edit.</summary>
        public int Version { get; private set; }

        private void OnValidate() => Version++;
    }
}
