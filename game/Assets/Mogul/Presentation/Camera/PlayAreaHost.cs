using Mogul.Simulation.Viewing;
using UnityEngine;

namespace Mogul.Presentation.Viewing
{
    /// <summary>
    /// Creates the running game's <see cref="PlayArea"/> from the play-area settings when a game starts, so a new game
    /// reveals only the start area, and puts it in <see cref="PlayArea.Current"/> (navigation design §11).
    /// </summary>
    [DefaultExecutionOrder(-400)] // before the camera rig takes its start view
    public sealed class PlayAreaHost : MonoBehaviour
    {
        [SerializeField] private PlayAreaSettingsAsset _settings;

        public PlayAreaSettingsAsset Settings
        {
            get => _settings;
            set => _settings = value;
        }

        public PlayArea Area { get; private set; }

        private void Awake()
        {
            if (_settings == null)
            {
                Debug.LogError("PlayAreaHost: no play-area settings assigned.", this);
                return;
            }

            Area = new PlayArea(_settings.ToDefinition());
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
