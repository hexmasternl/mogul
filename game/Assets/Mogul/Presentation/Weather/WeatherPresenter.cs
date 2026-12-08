using Mogul.Presentation.Lighting;
using Mogul.Presentation.Session;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using Mogul.Simulation.Weather;
using UnityEngine;

namespace Mogul.Presentation.Weather
{
    /// <summary>
    /// How the weather looks (game-play-weather design §8): rain near the camera, the overcast multiplier on the
    /// daylight cycle, distance fog from visibility, and a wind zone plus a global wind strength for the trees. Values
    /// come from the running game's weather at the focus height and are blended between the current and the next hour
    /// by the minutes into the hour, so nothing steps. Snow and sleet use the existing falling snow.
    /// </summary>
    public sealed class WeatherPresenter : MonoBehaviour
    {
        /// <summary>Rain drops per second at 4 mm/h; emission scales linearly with the rate.</summary>
        public const float DropsPerSecondAtHeavy = 3000f;

        public const float HeavyRainMmPerHour = 4f;

        /// <summary>Drops live at most this long, so rain is gone within 5 s after it stops.</summary>
        public const float DropLifetime = 1.2f;

        /// <summary>Below this visibility the fog starts (m); Good visibility adds no fog.</summary>
        public const float FogFromVisibility = 4000f;

        public static readonly int WindStrengthId = Shader.PropertyToID("_MogulWindStrength");

        private ParticleSystem _rain;
        private ParticleSystem.EmissionModule _emission;
        private WindZone _wind;
        private DaylightPresenter _daylight;
        private bool _sceneFog;
        private FogMode _sceneFogMode;
        private float _sceneFogDensity;

        public static WeatherPresenter Current { get; private set; }

        /// <summary>A session to read instead of the runner's (tests).</summary>
        public GameSession Session { get; set; }

        /// <summary>The height the weather is read at; the village until the camera's focus height is mapped to altitude.</summary>
        public float? FocusAltitude { get; set; }

        public float RainMmPerHour { get; private set; }
        public float CloudCover { get; private set; }
        public float VisibilityM { get; private set; } = 20000f;
        public float WindKmh { get; private set; }
        public float FogDensity { get; private set; }
        public ParticleSystem Rain => _rain;
        public WindZone Wind => _wind;

        /// <summary>Fog density for a visibility: none from 4 km up, about 95% fogged at the visibility distance below.</summary>
        public static float DensityFor(float visibilityM) => visibilityM >= FogFromVisibility ? 0f : 3f / Mathf.Max(20f, visibilityM);

        private void Awake()
        {
            Current = this;
            _sceneFog = RenderSettings.fog;
            _sceneFogMode = RenderSettings.fogMode;
            _sceneFogDensity = RenderSettings.fogDensity;
            _rain = CreateRain();
            _emission = _rain.emission;
            var wind = new GameObject("Weather wind");
            wind.transform.SetParent(transform, false);
            _wind = wind.AddComponent<WindZone>();
            _wind.mode = WindZoneMode.Directional;
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }

            RenderSettings.fog = _sceneFog;
            RenderSettings.fogMode = _sceneFogMode;
            RenderSettings.fogDensity = _sceneFogDensity;
            Shader.SetGlobalFloat(WindStrengthId, 0f);
            var daylight = FindAnyObjectByType<DaylightPresenter>();
            if (daylight != null)
            {
                daylight.Overcast = 0f;
            }
        }

        private void Update()
        {
            var session = Session ?? (SimulationRunner.Current != null ? SimulationRunner.Current.Session : null);
            if (session == null)
            {
                return;
            }

            var altitude = FocusAltitude ?? session.WeatherHeights.Village;
            var seconds = session.Calendar.GameSeconds;
            var local = GameCalendar.LocalDateTimeAt(seconds);
            var t = (local.Minute * 60f + local.Second) / 3600f;
            var now = session.Weather.At(local, altitude);
            var next = session.Weather.At(local.AddHours(1), altitude);
            Show(Mathf.Lerp(RainOf(now), RainOf(next), t), Mathf.Lerp(now.CloudCover, next.CloudCover, t),
                Mathf.Lerp(now.VisibilityM, next.VisibilityM, t), Mathf.Lerp(now.WindKmh, next.WindKmh, t), now.WindDirectionDeg);
        }

        private static float RainOf(in WeatherSample s) => s.Type == PrecipitationType.Rain ? s.PrecipitationMm : 0f;

        /// <summary>Applies weather values to the scene (also for tests).</summary>
        public void Show(float rainMmPerHour, float cloudCover, float visibilityM, float windKmh, float windFromDeg)
        {
            RainMmPerHour = rainMmPerHour;
            CloudCover = cloudCover;
            VisibilityM = visibilityM;
            WindKmh = windKmh;

            _emission.rateOverTime = DropsPerSecondAtHeavy * rainMmPerHour / HeavyRainMmPerHour;
            if (rainMmPerHour > 0f && !_rain.isPlaying)
            {
                _rain.Play();
            }

            var follow = Camera.main;
            if (follow != null)
            {
                _rain.transform.position = follow.transform.position + Vector3.up * 8f;
            }

            if (_daylight == null)
            {
                _daylight = FindAnyObjectByType<DaylightPresenter>();
            }

            if (_daylight != null)
            {
                _daylight.Overcast = cloudCover;
            }

            FogDensity = DensityFor(visibilityM);
            if (FogDensity > 0f)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Exponential;
                RenderSettings.fogDensity = _sceneFog && _sceneFogMode == FogMode.Exponential ? Mathf.Max(_sceneFogDensity, FogDensity) : FogDensity;
            }
            else
            {
                RenderSettings.fog = _sceneFog;
                RenderSettings.fogMode = _sceneFogMode;
                RenderSettings.fogDensity = _sceneFogDensity;
            }

            // The wind blows from windFromDeg; a 50 km/h wind is a full sway.
            _wind.transform.rotation = Quaternion.Euler(0f, windFromDeg + 180f, 0f);
            _wind.windMain = windKmh / 25f;
            _wind.windTurbulence = windKmh / 50f;
            Shader.SetGlobalFloat(WindStrengthId, Mathf.Clamp01(windKmh / 50f));
        }

        private ParticleSystem CreateRain()
        {
            var go = new GameObject("Falling rain");
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(DropLifetime * 0.7f, DropLifetime);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.035f);
            main.startColor = new Color(0.8f, 0.85f, 0.95f, 0.6f);
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = Mathf.CeilToInt(DropsPerSecondAtHeavy * DropLifetime * 1.25f);
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(50f, 4f, 50f);
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            velocity.y = new ParticleSystem.MinMaxCurve(-9f, -7f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 2f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader != null)
            {
                renderer.sharedMaterial = new Material(shader) { name = "Raindrop" };
            }

            return system;
        }
    }
}
