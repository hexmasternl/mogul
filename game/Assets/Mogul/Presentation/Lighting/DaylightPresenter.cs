using Mogul.Presentation.Session;
using Mogul.Simulation.Time;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Presentation.Lighting
{
    /// <summary>
    /// Lights the scene from the game calendar (game-hud-time-of-day design §6). Every frame, after the
    /// <see cref="SimulationRunner"/>, it interpolates the game time between steps with the clock's alpha (so the light
    /// never steps, also during the night fast-forward), computes the sun position and sets the sun light's rotation,
    /// intensity, colour and shadows, the trilight ambient, the fog colour and the gradient sky. It works on a runtime
    /// copy of the sky material, so the asset is never changed.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class DaylightPresenter : MonoBehaviour
    {
        private static readonly int ZenithId = Shader.PropertyToID("_ZenithColour");
        private static readonly int HorizonId = Shader.PropertyToID("_HorizonColour");
        private static readonly int GroundId = Shader.PropertyToID("_GroundColour");
        private static readonly int SunColourId = Shader.PropertyToID("_SunColour");
        private static readonly int SunGlowId = Shader.PropertyToID("_SunGlow");

        [SerializeField] private SimulationRunner _runner;
        [SerializeField] private Light _sun;
        [SerializeField] private DaylightSettings _settings;

        private Material _skyOriginal;
        private Material _sky;
        private DaylightSettings _fallback;

        private bool _hasSceneLighting;
        private AmbientMode _sceneAmbientMode;
        private Color _sceneAmbientSky, _sceneAmbientEquator, _sceneAmbientGround, _sceneFog;

        public SimulationRunner Runner
        {
            get => _runner;
            set => _runner = value;
        }

        public Light Sun
        {
            get => _sun;
            set => _sun = value;
        }

        public DaylightSettings Settings
        {
            get => _settings;
            set => _settings = value;
        }

        /// <summary>
        /// When set, the light shows this game time instead of the running calendar (tests and screenshot setups that
        /// need a fixed sun).
        /// </summary>
        public double? PinnedGameSeconds { get; set; }

        /// <summary>The (interpolated) game time the light shows now.</summary>
        public double GameSeconds { get; private set; }

        /// <summary>The sun's angles for <see cref="GameSeconds"/>.</summary>
        public SunAngles SunAngles { get; private set; }

        private DaylightSettings ActiveSettings
        {
            get
            {
                if (_settings != null)
                {
                    return _settings;
                }

                if (_fallback == null)
                {
                    _fallback = ScriptableObject.CreateInstance<DaylightSettings>();
                    _fallback.hideFlags = HideFlags.HideAndDontSave;
                }

                return _fallback;
            }
        }

        private void OnEnable()
        {
            _sceneAmbientMode = RenderSettings.ambientMode;
            _sceneAmbientSky = RenderSettings.ambientSkyColor;
            _sceneAmbientEquator = RenderSettings.ambientEquatorColor;
            _sceneAmbientGround = RenderSettings.ambientGroundColor;
            _sceneFog = RenderSettings.fogColor;
            _hasSceneLighting = true;

            if (_sun == null)
            {
                _sun = RenderSettings.sun;
            }

            if (RenderSettings.skybox != null && RenderSettings.skybox != _sky)
            {
                _skyOriginal = RenderSettings.skybox;
                _sky = new Material(_skyOriginal) { name = _skyOriginal.name + " (daylight)", hideFlags = HideFlags.DontSave };
                RenderSettings.skybox = _sky;
            }
        }

        private void OnDisable()
        {
            // While a scene unloads another one may already be active: never write this scene's lighting into it.
            var ownSceneActive = gameObject.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (_hasSceneLighting && ownSceneActive)
            {
                // Leave the lighting as the scene set it, so nothing of the time of day outlives the presenter.
                RenderSettings.ambientMode = _sceneAmbientMode;
                RenderSettings.ambientSkyColor = _sceneAmbientSky;
                RenderSettings.ambientEquatorColor = _sceneAmbientEquator;
                RenderSettings.ambientGroundColor = _sceneAmbientGround;
                RenderSettings.fogColor = _sceneFog;
                _hasSceneLighting = false;
            }

            _hasSceneLighting = false;
            if (_sky != null && RenderSettings.skybox == _sky)
            {
                RenderSettings.skybox = _skyOriginal;
            }

            if (_sky != null)
            {
                Destroy(_sky);
                _sky = null;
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
            if (gameObject.scene != UnityEngine.SceneManagement.SceneManager.GetActiveScene())
            {
                return; // RenderSettings belong to the active scene; while switching scenes, leave the next one alone
            }

            if (PinnedGameSeconds.HasValue)
            {
                Apply(PinnedGameSeconds.Value);
                return;
            }

            if (_runner == null)
            {
                _runner = SimulationRunner.Current;
            }

            var session = _runner != null ? _runner.Session : null;
            if (session == null)
            {
                return;
            }

            Apply(GameCalendar.Interpolate(session.Calendar.GameSeconds, session.Clock.StepSeconds, session.Clock.Alpha));
        }

        /// <summary>Lights the scene for game time <paramref name="gameSeconds"/>.</summary>
        public void Apply(double gameSeconds)
        {
            GameSeconds = gameSeconds;
            SunAngles = SunPosition.At(gameSeconds);
            var settings = ActiveSettings;
            var elevation = (float)SunAngles.ElevationDeg;

            if (_sun != null)
            {
                _sun.transform.rotation = Quaternion.LookRotation(-DirectionToSun(SunAngles));
                var intensity = settings.IntensityAt(elevation);
                _sun.intensity = intensity;
                _sun.color = settings.SunColourAt(elevation);
                _sun.shadows = intensity > 0f ? LightShadows.Soft : LightShadows.None;
                _sun.shadowStrength = settings.ShadowStrength;
            }

            var palette = settings.PaletteAt(elevation);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = palette.AmbientSky;
            RenderSettings.ambientEquatorColor = palette.AmbientEquator;
            RenderSettings.ambientGroundColor = palette.AmbientGround;
            RenderSettings.fogColor = palette.Fog;

            if (_sky != null)
            {
                _sky.SetColor(ZenithId, palette.SkyZenith);
                _sky.SetColor(HorizonId, palette.SkyHorizon);
                _sky.SetColor(GroundId, palette.SkyGround);
                _sky.SetColor(SunColourId, settings.SunColourAt(elevation));
                _sky.SetFloat(SunGlowId, palette.SunGlow);
            }
        }

        /// <summary>Unit vector towards the sun in world space (+X east, +Y up, +Z north).</summary>
        public static Vector3 DirectionToSun(SunAngles sun)
        {
            var el = (float)sun.ElevationDeg * Mathf.Deg2Rad;
            var az = (float)sun.AzimuthDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
        }
    }
}
