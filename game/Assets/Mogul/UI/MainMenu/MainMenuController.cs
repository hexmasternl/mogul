using System.Collections.Generic;
using Mogul.Simulation.Saving;
using Mogul.UI.Saving;
using Mogul.UI.Settings;
using Mogul.UI.Shell;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.MainMenu
{
    /// <summary>
    /// The title screen: MOGUL title and the actions New game, Continue, Settings and Quit, centred on a panel
    /// over the layered, slowly moving background, with the game version in the bottom-right corner.
    /// Continue is disabled with a reason until a save exists; Quit is absent where apps do not quit.
    /// Up/Down move focus between enabled actions; Enter activates; Escape closes settings.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [DefaultExecutionOrder(-1000)] // attach the shared panel before UIDocument enables
    public sealed class MainMenuController : MonoBehaviour
    {
        public const string ContinueCaptionNoSave = "No saved games yet";
        public const string ContinueCaptionWithSave = "Pick up where you left off";

        [SerializeField] private VisualTreeAsset settingsPanelAsset;

        private UIDocument _document;
        private AppRoot _app;
        private VisualElement _actions;
        private Button _settingsButton;
        private bool _leaving;

        public VisualElement Root => _document != null ? _document.rootVisualElement : null;
        public SettingsPanel SettingsPanel { get; private set; }
        public MainMenuBackground Background { get; private set; }

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
            _app = AppRoot.Instance;
            _app.Ui.Attach(_document);
        }

        private void Start()
        {
            var root = _document.rootVisualElement;
            _app.Ui.Register(_document);

            _actions = root.Q("actions");
            var newGame = root.Q<Button>("new-game");
            var continueButton = root.Q<Button>("continue");
            _settingsButton = root.Q<Button>("settings");
            var quit = root.Q<Button>("quit");

            newGame.clicked += StartNewGame;
            continueButton.clicked += ContinueGame;
            Message = new MessagePanel(root.Q("message-panel-instance"));

            _app.SaveCatalog.Refresh(); // the saves are checked each time the main menu is shown
            var hasSave = _app.SaveCatalog.HasAnySave;
            continueButton.SetEnabled(hasSave);
            // Continue keeps a caption either way, so it stays the same height as the other actions.
            root.Q<Label>("continue-caption").text = hasSave ? ContinueCaptionWithSave : ContinueCaptionNoSave;

            _settingsButton.clicked += OpenSettings;
            ShowLoadError();

            if (_app.Platform.SupportsQuit)
            {
                quit.clicked += _app.Platform.Quit;
            }
            else
            {
                quit.RemoveFromHierarchy();
            }

            var version = root.Q<Label>("version");
            version.text = VersionText.Format(Application.version);
            version.focusable = false;
            version.pickingMode = PickingMode.Ignore;

            Background = new MainMenuBackground(root, _app.Theme.Current, new InputSystemMousePointer());
            _app.Theme.Changed += Background.SetTheme;

            SettingsPanel = new SettingsPanel(root.Q("overlay"), settingsPanelAsset, _app.Settings, _app.Platform);
            SettingsPanel.Closed += OnSettingsClosed;

            _actions.RegisterCallback<NavigationMoveEvent>(OnNavigationMove);
            root.RegisterCallback<NavigationCancelEvent>(OnNavigationCancel);
            root.RegisterCallback<PointerDownEvent>(KeepFocusOnEmptyClick, TrickleDown.TrickleDown);

            newGame.Focus();
        }

        private void Update()
        {
            Background?.Tick(Time.unscaledDeltaTime);
        }

        private void OnDestroy()
        {
            if (_app != null && _app.Theme != null && Background != null)
            {
                _app.Theme.Changed -= Background.SetTheme;
            }

            if (_app != null && _app.Ui != null)
            {
                _app.Ui.Unregister(_document);
            }

            SettingsPanel?.Close();
        }

        private void StartNewGame()
        {
            if (_leaving)
            {
                return;
            }

            _leaving = true;
            SaveHub.PendingLoad = null;
            _app.Navigator.LoadGame();
        }

        /// <summary>The "This save could not be loaded" panel, and any other message on the main menu.</summary>
        public MessagePanel Message { get; private set; }

        /// <summary>Continue (game-save-game design §9): the Game scene loads the most recent save.</summary>
        private void ContinueGame()
        {
            var latest = _app.SaveCatalog.Latest;
            if (_leaving || latest == null)
            {
                return;
            }

            _leaving = true;
            SaveHub.PendingLoad = latest.Path;
            _app.Navigator.LoadGame();
        }

        /// <summary>After a failed Continue the Game scene came back here: say why (the files were not changed).</summary>
        private void ShowLoadError()
        {
            var reason = SaveHub.LastLoadError;
            if (string.IsNullOrEmpty(reason))
            {
                return;
            }

            SaveHub.LastLoadError = null;
            Message.Show(SavedTexts.LoadFailedTitle, SavedTexts.LoadFailed(reason), SavedTexts.Ok, null);
        }

        private void OpenSettings()
        {
            SetActionsFocusable(false);
            SettingsPanel.Open();
        }

        private void OnSettingsClosed()
        {
            SetActionsFocusable(true);
            _settingsButton.Focus();
        }

        private void OnNavigationCancel(NavigationCancelEvent evt)
        {
            if (SettingsPanel.IsOpen)
            {
                evt.StopPropagation();
                SettingsPanel.Close();
            }
        }

        /// <summary>
        /// A click or tap on the scene or on the panel's empty space changes nothing, focus included:
        /// only controls take focus. (UI Toolkit would otherwise drop focus on any click.)
        /// </summary>
        private void KeepFocusOnEmptyClick(PointerDownEvent evt)
        {
            for (var e = evt.target as VisualElement; e != null; e = e.parent)
            {
                if (e.canGrabFocus)
                {
                    return;
                }
            }

            _document.rootVisualElement.focusController?.IgnoreEvent(evt);
        }

        private void OnNavigationMove(NavigationMoveEvent evt)
        {
            var step = evt.direction switch
            {
                NavigationMoveEvent.Direction.Down => 1,
                NavigationMoveEvent.Direction.Up => -1,
                _ => 0,
            };
            if (step == 0)
            {
                return;
            }

            var enabled = EnabledActions();
            if (enabled.Count == 0)
            {
                return;
            }

            var current = enabled.IndexOf(evt.target as Button);
            var next = current < 0 ? 0 : Mathf.Clamp(current + step, 0, enabled.Count - 1);
            enabled[next].Focus();
            evt.StopPropagation();
            _document.rootVisualElement.focusController?.IgnoreEvent(evt);
        }

        private List<Button> EnabledActions()
        {
            var list = new List<Button>();
            foreach (var child in _actions.Children())
            {
                if (child is Button button && button.enabledInHierarchy && button.focusable)
                {
                    list.Add(button);
                }
            }

            return list;
        }

        private void SetActionsFocusable(bool focusable)
        {
            foreach (var child in _actions.Children())
            {
                child.focusable = focusable;
            }
        }
    }
}
