using Mogul.Simulation.Viewing;
using Mogul.UI.Build;
using Mogul.UI.Shell;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>
    /// The Game scene's UI: the Main menu button, the Build menu, the on-screen camera controls and, in development
    /// builds, the debug panels. It also tells the camera which screen points are over the HUD.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [DefaultExecutionOrder(-1000)] // attach the shared panel before UIDocument enables
    public sealed class GameSceneController : MonoBehaviour
    {
        private UIDocument _document;
        private AppRoot _app;
        private bool _leaving;

        public VisualElement Root => _document != null ? _document.rootVisualElement : null;

        /// <summary>The Build button and menu; tools register with it (tow lifts design §8).</summary>
        public BuildMenu BuildMenu { get; private set; }

        /// <summary>The on-screen camera controls (navigation design §10).</summary>
        public CameraControlsPanel CameraControlsPanel { get; private set; }

        /// <summary>The HUD's answer to "is this screen point over the UI?" for camera input.</summary>
        public HudPointerQuery PointerQuery { get; private set; }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>The development snow controls (absent from release builds).</summary>
        public SnowDebugPanel SnowDebug { get; private set; }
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
            _document.rootVisualElement.Q<Button>("main-menu").clicked += ReturnToMainMenu;
            BuildMenu = new BuildMenu(_document.rootVisualElement);
            BuildMenu.Publish(BuildMenu);
            CameraControlsPanel = CameraControlsPanel.Attach(_document.rootVisualElement);
            PointerQuery = new HudPointerQuery(_document.rootVisualElement);
            PointerOverUi.Current = PointerQuery;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            SnowDebug = SnowDebugPanel.Attach(_document.rootVisualElement.Q("safe-area"));
#endif
        }

        private void OnDestroy()
        {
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
