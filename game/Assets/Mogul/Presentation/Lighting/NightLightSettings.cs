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

        /// <summary>The warm end of lit windows, about 2,700 K, a shade deeper than `gold` (game-art-detail-night-look D3).</summary>
        public static readonly Color Warm = new Color(0xf5 / 255f, 0xa8 / 255f, 0x48 / 255f, 1f);

        /// <summary>The neutral end of lit windows, about 3,500 K.</summary>
        public static readonly Color Neutral = new Color(0xf5 / 255f, 0xcc / 255f, 0x8e / 255f, 1f);

        public const float DefaultIntensity = 2.5f;
        public const float DefaultEntranceIntensity = 3f;
        public const float DefaultPoolStrength = 0.9f;
        public const float DefaultPoolFadeStart = 40f;
        public const float DefaultPoolFadeEnd = 54f;

        [Tooltip("Switch-on band, fade, shares and closing times (clock hours).")]
        public NightLightTuning Tuning = NightLightTuning.Default;

        [Tooltip("Colour of lit glazing (design token gold).")]
        public Color LightColour = Gold;

        [Tooltip("Emission strength of a fully lit window, tuned against the night ambient level.")]
        [Min(0f)] public float Intensity = DefaultIntensity;

        [Tooltip("Emission strength of a fully lit impostor window mask.")]
        [Min(0f)] public float ImpostorIntensity = DefaultIntensity;

        [Tooltip("Warm end of the window colours (about 2,700 K).")]
        public Color WarmColour = Warm;

        [Tooltip("Neutral end of the window colours (about 3,500 K).")]
        public Color NeutralColour = Neutral;

        [Tooltip("Interior sheet behind lit windows: 4 x 2 cells, rooms in the top row, busy cells below.")]
        public Texture2D InteriorAtlas;

        [Tooltip("Emission strength of entrance and facade lights and neon.")]
        [Min(0f)] public float EntranceIntensity = DefaultEntranceIntensity;

        [Tooltip("Emission strength of a light pool's centre.")]
        [Min(0f)] public float PoolStrength = DefaultPoolStrength;

        [Tooltip("Light pools start fading at this camera distance (m; the closest game camera is 40 m) ...")]
        [Min(0f)] public float PoolFadeStart = DefaultPoolFadeStart;

        [Tooltip("... and are gone here, before the apartments switch from LOD0 to LOD1.")]
        [Min(0f)] public float PoolFadeEnd = DefaultPoolFadeEnd;

        /// <summary>Bumped by OnValidate so the presenter re-pushes the globals after an inspector edit.</summary>
        public int Version { get; private set; }

        private void OnValidate() => Version++;
    }
}
