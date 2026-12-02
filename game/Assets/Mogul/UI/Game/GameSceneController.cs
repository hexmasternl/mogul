using Mogul.UI.Build;
using Mogul.UI.Shell;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>
    /// The Game scene's UI. For now only the on-screen Main menu button; the camera rig, terrain and
    /// simulation runner arrive in later changes.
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
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            SnowDebug = SnowDebugPanel.Attach(_document.rootVisualElement.Q("safe-area"));
#endif
        }

        private void OnDestroy()
        {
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
