using Mogul.Presentation.Terrain;
using Mogul.Simulation.Session;
using UnityEngine;

namespace Mogul.Presentation.Session
{
    /// <summary>
    /// The only bridge between Unity's frames and the simulation (engine.md §6): creates the game session on the
    /// loaded base map and, every frame, advances it by the game time that passed in whole fixed steps.
    /// Presenters read <see cref="Session"/> and draw between steps with <see cref="Alpha"/>.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    public sealed class SimulationRunner : MonoBehaviour
    {
        [SerializeField] private BaseMapLoader _loader;

        [Tooltip("Debug multiplier on top of the player's game speed (Session.Speed); 1 for normal play, 0 stops the simulation for tools.")]
        [SerializeField] private float _gameSpeed = 1f;

        [Tooltip("Resort value and reputation numbers mapped onto the session at start-up; code defaults when empty.")]
        [SerializeField] private ResortValueSettingsAsset _resortValueSettings;

        [Tooltip("Visitor simulation numbers mapped onto the session at start-up; code defaults when empty.")]
        [SerializeField] private VisitorSettingsAsset _visitorSettings;

        /// <summary>The runner in the loaded game scene, if any (reset when play mode starts; no domain reload).</summary>
        public static SimulationRunner Current { get; private set; }

        public GameSession Session { get; private set; }

        /// <summary>
        /// The debug multiplier on the player's speed (game-hud-time-controls design §2): the runner advances by
        /// real time × <c>Session.Speed.Factor</c> × this. Profilers and dev tools set it; the player never does.
        /// </summary>
        public float GameSpeed
        {
            get => _gameSpeed;
            set => _gameSpeed = Mathf.Max(0f, value);
        }

        /// <summary>Progress towards the next simulation step, 0..1, for smooth drawing.</summary>
        public float Alpha => Session?.Clock.Alpha ?? 0f;

        public BaseMapLoader Loader
        {
            get => _loader;
            set => _loader = value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            CurrentGame.Reset();
            Mogul.Simulation.Progression.ExpansionLinks.Reset();
            Mogul.Simulation.Setup.GameSetupChoice.Reset();
        }

        private void Awake()
        {
            Current = this;
            EnsureSession();
            if (GetComponent<Mogul.Presentation.Visitors.VisitorRenderSource>() == null)
            {
                gameObject.AddComponent<Mogul.Presentation.Visitors.VisitorRenderSource>(); // draws the visitors (game-play-visitor-spawning 7.2)
            }
        }

        /// <summary>Creates the session once the base map is loaded (safe to call more than once).</summary>
        public GameSession EnsureSession()
        {
            if (Session != null)
            {
                return Session;
            }

            if (_loader == null)
            {
                _loader = FindFirstObjectByType<BaseMapLoader>();
            }

            if (_loader == null)
            {
                return null;
            }

            _loader.Load();
            if (!_loader.IsLoaded)
            {
                return null;
            }

            // The New game screen's mode and difficulty (game-play-new-game-setup design §1); a load replaces it with the save's.
            Session = GameSession.FromMap(_loader.Heights, _loader.Map.BuildCover(), profile: _loader.Profile,
                setup: Mogul.Simulation.Setup.GameSetupChoice.Take());
            if (_resortValueSettings != null)
            {
                Session.ResortValueTuning = _resortValueSettings.ToTuning();
            }

            if (_visitorSettings != null)
            {
                Session.VisitorTuning = _visitorSettings.ToTuning();
            }

            Session.Visitors.ReviewTemplates = ReviewTemplatesAsset.Load(); // the designer's review sentences (game-play-guest-reviews)
            if (_loader.Map.Settings != null)
            {
                Session.Regions = new Mogul.Simulation.Terrain.Generation.MapRegions(_loader.Map.Settings.Settings);
            }

            CurrentGame.Publish(Session);
            return Session;
        }

        private void Update()
        {
            if (EnsureSession() == null)
            {
                return;
            }

            // Every due step runs; Time.maximumDeltaTime (1/3 s) caps a hitch: about 67 steps at Fastest (factor 20).
            Session.Advance(Time.deltaTime * Session.Speed.Factor * _gameSpeed);
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }

            if (Session != null && CurrentGame.Session == Session)
            {
                CurrentGame.Publish(null);
            }
        }
    }
}
