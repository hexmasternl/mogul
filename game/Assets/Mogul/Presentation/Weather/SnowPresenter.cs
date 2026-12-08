using Mogul.Simulation.Snow;
using Mogul.Simulation.Weather;
using UnityEngine;

namespace Mogul.Presentation.Weather
{
    /// <summary>
    /// Shows snowfall (design §11): advances the snow accumulator by placeholder game time (1 game hour per
    /// 6 real seconds), pushes the new-snow depth to the shaders and drives the falling-snow particles around
    /// the camera. The clock change replaces the placeholder time; the weather service replaces the source.
    /// </summary>
    public sealed class SnowPresenter : MonoBehaviour, ISnowControls
    {
        /// <summary>Placeholder time scale until the simulation clock exists.</summary>
        public const float RealSecondsPerGameHour = 6f;

        /// <summary>Particles per second at 4 cm/h; emission scales linearly with the rate.</summary>
        public const float ParticlesPerSecondAtHeavy = 4000f;

        public const float HeavyRateCmPerHour = 4f;
        public const float MaxLifetime = 4f;

        /// <summary>The box the snow falls in, centred on the camera (m).</summary>
        public static readonly Vector3 Volume = new Vector3(60f, 40f, 60f);

        [SerializeField] private Material _flakeMaterial;
        [SerializeField] private Camera _camera;

        private ParticleSystem _particles;
        private ParticleSystem.EmissionModule _emission;

        /// <summary>The presenter in the loaded Game scene, if any.</summary>
        public static SnowPresenter Current { get; private set; }

        /// <summary>
        /// The village snowfall of the running game's weather (game-play-weather design §5), overridden by the Debug
        /// controls until "Weather" is chosen again.
        /// </summary>
        public WeatherSnowfallSource Source { get; } = new WeatherSnowfallSource(WeatherRate);

        public SnowAccumulator Accumulator { get; private set; }

        private float _shownRate = -1f;

        private static float WeatherRate()
        {
            var session = Mogul.Presentation.Session.SimulationRunner.Current != null ? Mogul.Presentation.Session.SimulationRunner.Current.Session : null;
            return session != null ? session.WeatherAt(session.WeatherHeights.Village).SnowCm : 0f;
        }

        /// <summary>Hands the snowfall back to the weather.</summary>
        public void UseWeather()
        {
            Source.UseWeather();
            UpdateEmission();
        }

        public float RateCmPerHour => Source.RateCmPerHour;

        public float NewSnowCm => Accumulator.NewSnowCm;

        public int ParticleCount => _particles != null ? _particles.particleCount : 0;

        public ParticleSystem Particles => _particles;

        /// <summary>Starts (rate &gt; 0) or stops (0) the snowfall. Snow already on the ground stays.</summary>
        public void SetRate(float centimetresPerHour)
        {
            Source.SetOverride(centimetresPerHour);
            UpdateEmission();
        }

        /// <summary>Back to the standing cover of a new game, and no snowfall.</summary>
        public void ResetSnow()
        {
            SetRate(0f);
            Accumulator.Reset();
            SnowGlobals.SetNewSnow(0f);
            if (_particles != null)
            {
                _particles.Clear();
            }
        }

        private void Awake()
        {
            Current = this;
            SnowControls.Current = this;
            if (GetComponent<WeatherPresenter>() == null)
            {
                gameObject.AddComponent<WeatherPresenter>(); // rain, overcast, fog and wind next to the snow (game-play-weather design §8)
            }

            Accumulator = new SnowAccumulator(Source);
            SnowGlobals.SetNewSnow(0f);
            _particles = CreateParticles();
            _emission = _particles.emission;
            UpdateEmission();
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }

            if (ReferenceEquals(SnowControls.Current, this))
            {
                SnowControls.Current = null;
            }

            SnowGlobals.SetNewSnow(0f);
        }

        private void Update()
        {
            Accumulator.Advance(Time.deltaTime / RealSecondsPerGameHour);
            SnowGlobals.SetNewSnow(Accumulator.NewSnowCm);
            if (!Mathf.Approximately(_shownRate, Source.RateCmPerHour))
            {
                UpdateEmission(); // the weather's rate changes by the hour
            }

            var follow = _camera != null ? _camera : Camera.main;
            if (follow != null)
            {
                _particles.transform.position = follow.transform.position + Vector3.up * (Volume.y * 0.25f);
            }
        }

        private void UpdateEmission()
        {
            if (_particles == null)
            {
                return;
            }

            _shownRate = Source.RateCmPerHour;
            _emission.rateOverTime = ParticlesPerSecondAtHeavy * _shownRate / HeavyRateCmPerHour;
            if (_shownRate > 0f && !_particles.isPlaying)
            {
                _particles.Play();
            }
        }

        private ParticleSystem CreateParticles()
        {
            var go = new GameObject("Falling snow");
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(MaxLifetime * 0.75f, MaxLifetime);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.startColor = new Color(1f, 1f, 1f, 0.9f);
            main.gravityModifier = 0f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; // it always surrounds the camera
            main.maxParticles = Mathf.CeilToInt(ParticlesPerSecondAtHeavy * MaxLifetime * 1.25f);

            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = Volume;

            // Flakes drift down at about 1.2 m/s with a little sideways wander.
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.4f);
            velocity.y = new ParticleSystem.MinMaxCurve(-1.5f, -0.9f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);

            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.4f;

            // Fade in and out, so flakes never pop.
            var colour = system.colorOverLifetime;
            colour.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            colour.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = _flakeMaterial != null ? _flakeMaterial : FallbackMaterial();
            return system;
        }

        private static Material FallbackMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            return shader != null ? new Material(shader) { name = "Snowflake (fallback)" } : null;
        }
    }
}
