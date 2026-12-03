using Mogul.Simulation.Viewing;
using Mogul.UI.Build;
using Mogul.UI.Hud;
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
            CameraControlsPanel = CameraControlsPanel.Attach(_document.rootVisualElement);
            PointerQuery = new HudPointerQuery(_document.rootVisualElement);
            PointerOverUi.Current = PointerQuery;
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
