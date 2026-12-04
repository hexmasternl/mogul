using Mogul.Simulation.Saving;
using UnityEngine;

namespace Mogul.Presentation.Saving
{
    /// <summary>
    /// The autosave (game-save-game design §7): every <see cref="AutosaveSeconds"/> of unscaled real time in the Game
    /// scene, restarted by each successful save. While a build tool shows a preview (<see cref="SaveHub.PreviewActive"/>)
    /// a due autosave waits, and runs as soon as the preview is confirmed or cancelled.
    /// </summary>
    public sealed partial class SaveService
    {
        private float _autosaveSeconds = DefaultAutosaveSeconds;
        private float _autosaveLeft = DefaultAutosaveSeconds;

        /// <summary>The interval (s); tests shorten it.</summary>
        public float AutosaveSeconds
        {
            get => _autosaveSeconds;
            set
            {
                _autosaveSeconds = Mathf.Max(0.01f, value);
                RestartAutosave();
            }
        }

        /// <summary>Seconds until the next autosave falls due (0 when due and waiting).</summary>
        public float AutosaveLeft => Mathf.Max(0f, _autosaveLeft);

        /// <summary>True when an autosave is due but waits for a preview to end.</summary>
        public bool AutosaveWaiting => _autosaveLeft <= 0f && SaveHub.PreviewActive;

        private void RestartAutosave() => _autosaveLeft = _autosaveSeconds;

        private void TickAutosave(float unscaledSeconds)
        {
            if (Session == null)
            {
                return;
            }

            _autosaveLeft -= unscaledSeconds;
            if (_autosaveLeft > 0f || IsSaving || SaveHub.PreviewActive)
            {
                return;
            }

            RestartAutosave(); // a failed autosave tries again after a full interval, not every frame
            Save(SaveReason.Autosave);
        }
    }
}
