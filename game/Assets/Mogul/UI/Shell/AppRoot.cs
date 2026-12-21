using Mogul.UI.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Shell
{
    /// <summary>What <see cref="AppRoot"/> is built from. Tests replace the directory and platform.</summary>
    public sealed class AppRootOptions
    {
        public string SettingsDirectory { get; set; }
        public IPlatformInfo Platform { get; set; }
        public ISaveCatalog SaveCatalog { get; set; }
        public IDisplayModeApplier DisplayModeApplier { get; set; }

        /// <summary>The store's achievement service; the local-only platform when null.</summary>
        public Mogul.Simulation.Achievements.IAchievementPlatform AchievementPlatform { get; set; }

        public static AppRootOptions Default() => new()
        {
            SettingsDirectory = Application.persistentDataPath,
            Platform = new DefaultPlatformInfo(),
            SaveCatalog = new FileSaveCatalog(),
            DisplayModeApplier = new ScreenDisplayModeApplier(),
        };
    }

    /// <summary>
    /// App-wide services that live for the whole run: settings, theme, UI panel, scene navigation.
    /// Spawned before the first scene loads, so settings apply before any scene's first frame,
    /// whether play starts in MainMenu or Game. Ready for play mode without domain reload:
    /// services are instance fields, and the only static (<see cref="Instance"/>) is reset on start.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class AppRoot : MonoBehaviour
    {
        public static AppRoot Instance { get; private set; }

        public SettingsService Settings { get; private set; }
        public ThemeService Theme { get; private set; }
        public UiService Ui { get; private set; }
        public SceneNavigator Navigator { get; private set; }
        public IPlatformInfo Platform { get; private set; }
        public ISaveCatalog SaveCatalog { get; private set; }

        /// <summary>The local player's achievements (achievements.json next to settings.json), shared by the menu and every game.</summary>
        public Mogul.Simulation.Achievements.AchievementProfile Achievements { get; private set; }

        private IDisplayModeApplier _displayMode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoBoot()
        {
            if (Instance == null)
            {
                Boot(AppRootOptions.Default());
            }
        }

        /// <summary>Creates the app root, replacing any existing one.</summary>
        public static AppRoot Boot(AppRootOptions options)
        {
            if (Instance != null)
            {
                var old = Instance;
                Instance = null;
                DestroyImmediate(old.gameObject);
            }

            var go = new GameObject(nameof(AppRoot));
            DontDestroyOnLoad(go);
            var root = go.AddComponent<AppRoot>();
            root.Initialize(options);
            Instance = root;
            return root;
        }

        private void Initialize(AppRootOptions options)
        {
            var defaults = AppRootOptions.Default();
            Platform = options.Platform ?? defaults.Platform;
            SaveCatalog = options.SaveCatalog ?? defaults.SaveCatalog;
            _displayMode = options.DisplayModeApplier ?? defaults.DisplayModeApplier;

            Settings = new SettingsService(new SettingsStore(options.SettingsDirectory ?? defaults.SettingsDirectory));
            Achievements = new Mogul.Simulation.Achievements.AchievementProfile(
                new Mogul.Simulation.Achievements.AchievementStore(options.SettingsDirectory ?? defaults.SettingsDirectory),
                platform: options.AchievementPlatform ?? new Mogul.Simulation.Achievements.LocalAchievementPlatform());
            Theme = new ThemeService(Settings.Current.Theme);
            Ui = new UiService(Resources.Load<PanelSettings>(UiService.PanelSettingsResource), Theme);
            Navigator = new SceneNavigator();

            Debug.Log($"Mogul {Application.version} starting ({Settings.Current})");
            Apply(Settings.Current);
            Settings.Changed += Apply;
        }

        private void Apply(GameSettings settings)
        {
            Theme.Apply(settings.Theme);
            Ui.ApplyUiScale(settings.UiScaleFactor);
            if (Platform.SupportsDisplayMode)
            {
                _displayMode.Apply(settings.DisplayMode);
            }
        }

        private void OnDestroy()
        {
            if (Settings != null)
            {
                Settings.Changed -= Apply;
            }

            Ui?.Dispose();
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
