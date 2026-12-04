using Mogul.Simulation.Resort;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Views;
using Mogul.UI.Build;
using Mogul.UI.Hud;
using Mogul.UI.Saving;
using Mogul.UI.Shell;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>
    /// The Game scene's UI: the HUD (status pills, notification drawer, Main menu button bottom left), the Build
    /// menu, the on-screen camera controls and, in development builds, the debug panels. It also tells the camera
    /// which screen points are over the HUD.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [DefaultExecutionOrder(-1000)] // attach the shared panel before UIDocument enables
    public sealed class GameSceneController : MonoBehaviour
    {
        private UIDocument _document;
        private AppRoot _app;
        private bool _leaving;
        private GameSession _game;

        /// <summary>Keeps one top popup open at a time: Resort menu, notification drawer, build row.</summary>
        public HudPopups Popups { get; private set; }

        /// <summary>The Resort pill and its drop-down menu (game-hud-resort-menu).</summary>
        public ResortMenuController ResortMenu { get; private set; }

        /// <summary>The Resort settings panel, opened from the Resort menu.</summary>
        public ResortSettingsPanel ResortSettings { get; private set; }

        /// <summary>The running game (published by the simulation runner); null until the base map is loaded.</summary>
        public GameSession Game => _game;

        public VisualElement Root => _document != null ? _document.rootVisualElement : null;

        /// <summary>The in-game HUD: status pills, notification drawer and bottom bar (game-player-hud).</summary>
        public HudController Hud { get; private set; }

        /// <summary>This game's HUD data: the placeholder sources until the simulation exists (game-player-hud design §7).</summary>
        public HudSession Session { get; private set; }

        /// <summary>The Build button and its row of categories; tools register with <see cref="HudSession.Tools"/>.</summary>
        public BuildMenuController BuildMenu { get; private set; }

        /// <summary>The on-screen camera controls (navigation design §10).</summary>
        public CameraControlsPanel CameraControlsPanel { get; private set; }

        /// <summary>The HUD's answer to "is this screen point over the UI?" for camera input.</summary>
        public HudPointerQuery PointerQuery { get; private set; }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>The development snow controls (absent from release builds).</summary>
        public SnowDebugPanel SnowDebug { get; private set; }

        /// <summary>The development camera read-out (absent from release builds).</summary>
        public CameraDebugPanel CameraDebug { get; private set; }

        /// <summary>The development HUD controls: sample notifications and balance nudges (absent from release builds).</summary>
        public HudDebugPanel HudDebug { get; private set; }
#endif

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
            _app = AppRoot.Instance;
            _app.Ui.Attach(_document);
        }

        private void Start()
        {
            _app.Ui.Register(_document);
            Session = new HudSession();
            Hud = new HudController(_document.rootVisualElement);
            Hud.Bind(Session);
            _document.rootVisualElement.Q<Button>("main-menu").clicked += ReturnToMainMenu;
            BuildMenu = new BuildMenuController(_document.rootVisualElement, Session.Tools);
            BuildToolRegistry.Publish(Session.Tools);
            Popups = new HudPopups();
            Hud.Drawer.Popups = Popups;
            BuildMenu.Popups = Popups;
            ResortMenu = new ResortMenuController(_document.rootVisualElement, Popups);
            ResortSettings = new ResortSettingsPanel(_document.rootVisualElement, () => _game, () => _app.SaveCatalog.Slugs);
            ResortMenu.AddEntry(new ResortMenuEntry(ResortMenuController.SettingsId, "Settings", "hud-icon--settings", ResortSettings.Open));
            CameraControlsPanel = CameraControlsPanel.Attach(_document.rootVisualElement);
            PointerQuery = new HudPointerQuery(_document.rootVisualElement);
            PointerOverUi.Current = PointerQuery;
            CurrentGame.Changed += UseGame;
            UseGame(CurrentGame.Session);
            SaveHub.Completed += OnSaved;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var stack = DebugStack(_document.rootVisualElement.Q("safe-area"));
            CameraDebug = CameraDebugPanel.Attach(stack);
            SnowDebug = SnowDebugPanel.Attach(stack);
            HudDebug = HudDebugPanel.Attach(stack, Session, () => Time.timeSinceLevelLoadAsDouble);
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>The bottom-right row the development panels sit in, each a toggle with its panel above it.</summary>
        private static VisualElement DebugStack(VisualElement host)
        {
            var stack = new VisualElement { name = "debug-stack", pickingMode = PickingMode.Ignore };
            stack.style.position = Position.Absolute;
            stack.style.right = 24;
            stack.style.bottom = 24;
            stack.style.flexDirection = FlexDirection.Row;
            stack.style.alignItems = Align.FlexEnd;
            host.Add(stack);
            return stack;
        }
#endif

        private void Update()
        {
            Hud?.Tick(Time.unscaledTimeAsDouble);
        }

        private void OnDestroy()
        {
            CurrentGame.Changed -= UseGame;
            SaveHub.Completed -= OnSaved;
            if (Session != null && BuildToolRegistry.Current == Session.Tools)
            {
                BuildToolRegistry.Publish(null);
            }

            if (PointerQuery != null && PointerOverUi.Current == PointerQuery)
            {
                PointerOverUi.Current = null;
            }

            if (_app != null && _app.Ui != null)
            {
                _app.Ui.Unregister(_document);
            }
        }

        /// <summary>A new game starts as "New Resort", with its slug made unique among the saved resorts (resort-identity spec).</summary>
        private void UseGame(GameSession game)
        {
            if (game == null || game == _game)
            {
                return;
            }

            _game = game;
            game.SetResort(ResortIdentity.NewGame(_app.SaveCatalog.Slugs));
        }

        /// <summary>Save results as notifications (game-save-game design §6): "Game saved" for a manual save, a Warning for a failure; other saves are silent.</summary>
        private void OnSaved(SaveResult result)
        {
            if (Session == null)
            {
                return;
            }

            var gameTime = _game != null ? _game.Clock.SimulatedSeconds : 0d;
            if (!result.Succeeded)
            {
                Session.PlaceholderNotifications.Raise(NotificationSeverity.Warning, SavedTexts.FailedTitle, SavedTexts.Failed(result.Error), gameTime);
            }
            else if (result.Reason == SaveReason.Manual)
            {
                Session.PlaceholderNotifications.Raise(NotificationSeverity.Info, SavedTexts.SavedTitle, SavedTexts.Saved(result.Path), gameTime);
            }
        }

        private void ReturnToMainMenu()
        {
            if (_leaving)
            {
                return;
            }

            _leaving = true;
            _app.Navigator.LoadMainMenu();
        }
    }
}
