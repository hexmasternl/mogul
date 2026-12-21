using Mogul.Simulation.Viewing;
using UnityEngine;

namespace Mogul.Presentation.Viewing
{
    /// <summary>
    /// Hands the play-area settings to the running game (game-play-area-unlocks design §1): the session owns the
    /// <see cref="PlayArea"/> (so it is saved and bought areas stay revealed); this adapter creates it from the settings
    /// asset, gives the session the unlock settings, and publishes it as <see cref="PlayArea.Current"/> for the camera and
    /// the debug panel. Without a session in the scene it makes a play area of its own.
    /// </summary>
    [DefaultExecutionOrder(-390)] // after the simulation runner made the session, before the camera rig takes its start view
    public sealed class PlayAreaHost : MonoBehaviour
    {
        [SerializeField] private PlayAreaSettingsAsset _settings;
        [SerializeField] private Mogul.Presentation.Progression.AreaUnlockSettingsAsset _unlockSettings;

        public PlayAreaSettingsAsset Settings
        {
            get => _settings;
            set => _settings = value;
        }

        public Mogul.Presentation.Progression.AreaUnlockSettingsAsset UnlockSettings
        {
            get => _unlockSettings;
            set => _unlockSettings = value;
        }

        public PlayArea Area { get; private set; }

        private void Awake()
        {
            var runner = Mogul.Presentation.Session.SimulationRunner.Current != null
                ? Mogul.Presentation.Session.SimulationRunner.Current
                : FindFirstObjectByType<Mogul.Presentation.Session.SimulationRunner>();

            // The areas of the map being played (game-play-map-selection 2.2): its catalogue entry's, else the assigned ones.
            var loader = runner != null && runner.Loader != null ? runner.Loader : FindFirstObjectByType<Mogul.Presentation.Terrain.BaseMapLoader>();
            if (loader != null && loader.PlayAreas != null)
            {
                _settings = loader.PlayAreas;
            }

            if (_settings == null)
            {
                Debug.LogError("PlayAreaHost: no play-area settings assigned.", this);
                return;
            }

            var definition = _settings.ToDefinition();
            var session = runner != null ? runner.EnsureSession() : null;
            if (session != null)
            {
                if (_unlockSettings != null)
                {
                    var unlocks = _unlockSettings.ToSettings();
                    unlocks.Validate(definition);
                    session.UnlockSettings = unlocks;
                }

                Area = session.UsePlayArea(definition);
                if (GetComponent<Mogul.Presentation.Progression.AreaUnlockPresenter>() == null)
                {
                    gameObject.AddComponent<Mogul.Presentation.Progression.AreaUnlockPresenter>(); // outline, Show on map, fly-over
                }

                if (GetComponent<Mogul.Presentation.Overlays.MapOverlayPresenter>() == null)
                {
                    gameObject.AddComponent<Mogul.Presentation.Overlays.MapOverlayPresenter>(); // the terrain-tint map overlays (game-ui-map-overlays)
                }
            }
            else
            {
                Area = new PlayArea(definition);
            }

            PlayArea.Current = Area;
        }

        private void OnDestroy()
        {
            if (Area != null && PlayArea.Current == Area)
            {
                PlayArea.Current = null;
            }
        }
    }
}
