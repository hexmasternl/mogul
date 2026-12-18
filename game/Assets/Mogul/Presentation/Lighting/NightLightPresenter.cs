using Mogul.Simulation.Lighting;
using Mogul.Simulation.Time;
using UnityEngine;

namespace Mogul.Presentation.Lighting
{
    /// <summary>
    /// Drives the night lights (game-play-building-night-lights design D4): every frame, right after the
    /// <see cref="DaylightPresenter"/>, it sets three numbers as shader globals: the sun elevation, the interpolated
    /// game time in hours since noon, and "lights driven". The tuning values and colour are pushed when the settings
    /// change. It never touches a building, so its cost does not grow with the village; nothing is saved.
    /// </summary>
    [DefaultExecutionOrder(-299)]
    public sealed class NightLightPresenter : MonoBehaviour, INightLightDebug
    {
        [SerializeField] private DaylightPresenter _daylight;
        [SerializeField] private NightLightSettings _settings;

        private NightLightSettings _fallback;
        private NightLightSettings _pushed;
        private int _pushedVersion = -1;

        public DaylightPresenter Daylight
        {
            get => _daylight;
            set => _daylight = value;
        }

        public NightLightSettings Settings
        {
            get => _settings;
            set => _settings = value;
        }

        /// <summary>The sun elevation (degrees) the lights were last driven with.</summary>
        public float SunElevationDeg { get; private set; }

        /// <summary>The game time (hours since noon) the lights were last driven with.</summary>
        public float HoursSinceNoon { get; private set; }

        private NightLightSettings ActiveSettings
        {
            get
            {
                if (_settings != null)
                {
                    return _settings;
                }

                if (_fallback == null)
                {
                    _fallback = ScriptableObject.CreateInstance<NightLightSettings>();
                    _fallback.hideFlags = HideFlags.HideAndDontSave;
                }

                return _fallback;
            }
        }

        /// <summary>The debug override (design D7): Auto follows the sun and clock; not saved.</summary>
        public NightLightOverride Override { get; set; }

        public void CycleOverride() => Override = NightLightDebug.Next(Override);

        private void OnEnable() => NightLightDebug.Current = this;

        private void OnDisable()
        {
            NightLightGlobals.Clear();
            if (ReferenceEquals(NightLightDebug.Current, this))
            {
                NightLightDebug.Current = null;
            }
        }

        private void OnDestroy()
        {
            if (_fallback != null)
            {
                Destroy(_fallback);
            }
        }

        private void Update()
        {
            if (_daylight == null)
            {
                _daylight = GetComponent<DaylightPresenter>();
                if (_daylight == null)
                {
                    return;
                }
            }

            var local = GameCalendar.LocalDateTimeAt(_daylight.GameSeconds);
            Apply((float)_daylight.SunAngles.ElevationDeg, NightLightRules.HoursSinceNoon(local));
        }

        /// <summary>Sets the globals for a sun elevation and a time (hours since noon); pushes changed settings.</summary>
        public void Apply(float sunElevationDeg, float hoursSinceNoon)
        {
            var settings = ActiveSettings;
            if (settings != _pushed || settings.Version != _pushedVersion)
            {
                NightLightGlobals.PushTuning(settings.Tuning, settings.LightColour, settings.Intensity, settings.ImpostorIntensity);
                NightLightGlobals.PushLook(settings);
                _pushed = settings;
                _pushedVersion = settings.Version;
            }

            if (Override == NightLightOverride.On)
            {
                sunElevationDeg = NightLightDebug.OnSunElevationDeg;
                hoursSinceNoon = NightLightDebug.OnHoursSinceNoon;
            }
            else if (Override == NightLightOverride.Off)
            {
                sunElevationDeg = NightLightDebug.OffSunElevationDeg;
            }

            SunElevationDeg = sunElevationDeg;
            HoursSinceNoon = hoursSinceNoon;
            Shader.SetGlobalVector(NightLightGlobals.Sun, NightLightGlobals.SunVector(sunElevationDeg, hoursSinceNoon));
        }
    }
}
