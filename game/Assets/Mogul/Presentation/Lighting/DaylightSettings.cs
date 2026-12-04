using UnityEngine;

namespace Mogul.Presentation.Lighting
{
    /// <summary>
    /// The day/night lighting palettes (game-hud-time-of-day design §6), tunable without code: how strong and how warm
    /// the sun is by elevation, and the night, twilight and day colours of the trilight ambient, the fog and the
    /// gradient sky. The night palette is a dim blue that keeps terrain, lifts and buildings readable.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Daylight settings", fileName = "DaylightSettings")]
    public sealed class DaylightSettings : ScriptableObject
    {
        public const string AssetPath = "Assets/Mogul/Content/Settings/DaylightSettings.asset";

        [System.Serializable]
        public struct Palette
        {
            public Color AmbientSky;
            public Color AmbientEquator;
            public Color AmbientGround;
            public Color Fog;
            public Color SkyZenith;
            public Color SkyHorizon;
            public Color SkyGround;
            [Range(0f, 1f)] public float SunGlow;

            public static Palette Lerp(in Palette a, in Palette b, float t) => new Palette
            {
                AmbientSky = Color.Lerp(a.AmbientSky, b.AmbientSky, t),
                AmbientEquator = Color.Lerp(a.AmbientEquator, b.AmbientEquator, t),
                AmbientGround = Color.Lerp(a.AmbientGround, b.AmbientGround, t),
                Fog = Color.Lerp(a.Fog, b.Fog, t),
                SkyZenith = Color.Lerp(a.SkyZenith, b.SkyZenith, t),
                SkyHorizon = Color.Lerp(a.SkyHorizon, b.SkyHorizon, t),
                SkyGround = Color.Lerp(a.SkyGround, b.SkyGround, t),
                SunGlow = Mathf.Lerp(a.SunGlow, b.SunGlow, t),
            };
        }

        [Header("Sun light")]
        [Tooltip("Sun intensity when the sun is well up (the old fixed afternoon value).")]
        public float MaxIntensity = 1.6f;

        [Tooltip("Elevation (°) below which the sun gives no direct light: sunset, the centre 0.833° below the horizon.")]
        public float LightOnElevation = -0.833f;

        [Tooltip("Elevation (°) at which the sun reaches full intensity (smoothstep from the light-on elevation).")]
        public float FullIntensityElevation = 10f;

        public Color DaySunColour = new Color(1f, 0.94f, 0.84f);
        public Color GoldenHourSunColour = new Color(1f, 0.68f, 0.40f);

        [Tooltip("Below this elevation (°) the sun is fully golden.")]
        public float GoldenHourElevation = 10f;

        [Tooltip("Above this elevation (°) the sun has its day colour.")]
        public float DayColourElevation = 20f;

        [Range(0f, 1f)] public float ShadowStrength = 0.85f;

        [Header("Ambient, fog and sky")]
        [Tooltip("At or below this elevation (°) the scene is at its night level (civil dusk).")]
        public float NightElevation = -6f;

        [Tooltip("The twilight palette applies with the sun on the horizon.")]
        public float TwilightElevation = 0f;

        [Tooltip("At or above this elevation (°) the scene is at its day level.")]
        public float DayElevation = 6f;

        public Palette Night = new Palette
        {
            AmbientSky = new Color(0.20f, 0.25f, 0.40f),
            AmbientEquator = new Color(0.15f, 0.19f, 0.30f),
            AmbientGround = new Color(0.10f, 0.11f, 0.16f),
            Fog = new Color(0.09f, 0.12f, 0.21f),
            SkyZenith = new Color(0.03f, 0.05f, 0.12f),
            SkyHorizon = new Color(0.09f, 0.12f, 0.21f),
            SkyGround = new Color(0.08f, 0.10f, 0.16f),
            SunGlow = 0f,
        };

        public Palette Twilight = new Palette
        {
            AmbientSky = new Color(0.42f, 0.44f, 0.60f),
            AmbientEquator = new Color(0.48f, 0.40f, 0.44f),
            AmbientGround = new Color(0.26f, 0.25f, 0.30f),
            Fog = new Color(0.62f, 0.54f, 0.60f),
            SkyZenith = new Color(0.20f, 0.27f, 0.48f),
            SkyHorizon = new Color(0.93f, 0.66f, 0.50f),
            SkyGround = new Color(0.45f, 0.42f, 0.48f),
            SunGlow = 0.5f,
        };

        public Palette Day = new Palette
        {
            AmbientSky = new Color(0.62f, 0.72f, 0.85f),
            AmbientEquator = new Color(0.58f, 0.62f, 0.68f),
            AmbientGround = new Color(0.42f, 0.42f, 0.44f),
            Fog = new Color32(0x9c, 0xc8, 0xee, 0xff),
            SkyZenith = new Color32(0x4a, 0x8a, 0xcc, 0xff),
            SkyHorizon = new Color32(0x9c, 0xc8, 0xee, 0xff),
            SkyGround = new Color32(0xc6, 0xd8, 0xea, 0xff),
            SunGlow = 0.25f,
        };

        /// <summary>Sun intensity at <paramref name="elevation"/> (°): zero below the light-on elevation, smoothstep to full.</summary>
        public float IntensityAt(float elevation)
        {
            var t = Mathf.InverseLerp(LightOnElevation, FullIntensityElevation, elevation);
            return elevation <= LightOnElevation ? 0f : MaxIntensity * t * t * (3f - 2f * t);
        }

        /// <summary>Sun colour at <paramref name="elevation"/> (°): golden low down, the day colour higher up.</summary>
        public Color SunColourAt(float elevation) =>
            Color.Lerp(GoldenHourSunColour, DaySunColour, Mathf.InverseLerp(GoldenHourElevation, DayColourElevation, elevation));

        /// <summary>The ambient, fog and sky palette at <paramref name="elevation"/> (°): night, twilight or day, or a blend.</summary>
        public Palette PaletteAt(float elevation)
        {
            if (elevation <= TwilightElevation)
            {
                return Palette.Lerp(Night, Twilight, Mathf.InverseLerp(NightElevation, TwilightElevation, elevation));
            }

            return Palette.Lerp(Twilight, Day, Mathf.InverseLerp(TwilightElevation, DayElevation, elevation));
        }
    }
}
