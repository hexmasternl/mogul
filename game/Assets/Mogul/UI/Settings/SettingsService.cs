using System;
using UnityEngine;

namespace Mogul.UI.Settings
{
    /// <summary>
    /// Holds the current settings. Every change is saved right away and announced through
    /// <see cref="Changed"/>, so listeners (theme, UI scale, display mode) apply it at once.
    /// </summary>
    public sealed class SettingsService
    {
        private readonly SettingsStore _store;

        public SettingsService(SettingsStore store)
        {
            _store = store;
            Current = store.Load();
        }

        public event Action<GameSettings> Changed;

        public GameSettings Current { get; private set; }

        public void Set(GameSettings settings)
        {
            if (settings.Equals(Current))
            {
                return;
            }

            Current = settings;
            try
            {
                _store.Save(settings);
            }
            catch (Exception e)
            {
                // Saving must never block the change itself; the setting still applies this session.
                Debug.LogWarning($"Mogul: could not save settings to {_store.FilePath}: {e.Message}");
            }

            Changed?.Invoke(settings);
        }
    }
}
