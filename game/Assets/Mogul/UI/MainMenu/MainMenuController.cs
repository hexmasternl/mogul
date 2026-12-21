using System.Collections.Generic;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Terrain;
using Mogul.UI.Saving;
using Mogul.UI.Settings;
using Mogul.UI.Shell;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.MainMenu
{
    /// <summary>
    /// The title screen: MOGUL title and the actions New game, Continue, Achievements, Settings and Quit, centred on a panel
    /// over the layered, slowly moving background, with the game version in the bottom-right corner.
    /// Continue is disabled with a reason until a save exists; Quit is absent where apps do not quit.
    /// New game opens the New game screen (<see cref="NewGamePanel"/>); its Start hands the chosen map to the Game scene
    /// through <see cref="MapChoice.Pending"/>. The map cards come from an <see cref="IMapCardSource"/> on this object
    /// (the scene's <c>MapCardSource</c>, which holds the map catalogue).
    /// Up/Down move focus between enabled actions; Enter activates; Escape closes settings, the Achievements panel or
    /// the New game screen.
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
        private Button _achievementsButton;
        private Button _newGameButton;
        private VisualElement _mainMenu;
        private bool _leaving;

        public VisualElement Root => _document != null ? _document.rootVisualElement : null;
        public SettingsPanel SettingsPanel { get; private set; }
        public MainMenuBackground Background { get; private set; }

        /// <summary>The Achievements panel (game-play-achievements design §9).</summary>
        public AchievementsPanel Achievements { get; private set; }

        /// <summary>The New game screen (game-play-map-selection design §8).</summary>
        public NewGamePanel NewGame { get; private set; }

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
            _achievementsButton = root.Q<Button>("achievements");
            _mainMenu = root.Q("main-menu");
            var quit = root.Q<Button>("quit");

            _newGameButton = newGame;
            newGame.clicked += OpenNewGame;
            NewGame = new NewGamePanel(root, GetComponent<IMapCardSource>(), () => _app.SaveCatalog.Slugs);
            NewGame.Closed += OnNewGameClosed;
            NewGame.StartRequested += StartNewGame;
            continueButton.clicked += ContinueGame;
            Message = new MessagePanel(root.Q("message-panel-instance"));

            _app.SaveCatalog.Refresh(); // the saves are checked each time the main menu is shown
            var hasSave = _app.SaveCatalog.HasAnySave;
            continueButton.SetEnabled(hasSave);
            // Continue keeps a caption either way, so it stays the same height as the other actions.
            root.Q<Label>("continue-caption").text = hasSave ? ContinueCaptionWithSave : ContinueCaptionNoSave;

            _settingsButton.clicked += OpenSettings;
            Achievements = new AchievementsPanel(root, _app.Achievements);
            Achievements.Closed += OnAchievementsClosed;
            _achievementsButton.clicked += OpenAchievements;
            ShowAchievementsCount();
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
            if (Achievements != null)
            {
                Achievements.Closed -= OnAchievementsClosed; // the menu is gone; only stop following the profile
                Achievements.Close();
            }

            if (NewGame != null)
            {
                NewGame.Closed -= OnNewGameClosed;
                NewGame.StartRequested -= StartNewGame;
                NewGame.Close();
            }
        }

        /// <summary>New game opens the New game screen over the menu (spec map-selection); nothing starts yet.</summary>
        private void OpenNewGame()
        {
            if (_leaving)
            {
                return;
            }

            SetActionsFocusable(false);
            _mainMenu.style.display = DisplayStyle.None;
            NewGame.Open();
        }

        private void OnNewGameClosed()
        {
            _mainMenu.style.display = DisplayStyle.Flex;
            SetActionsFocusable(true);
            _newGameButton.Focus();
        }

        /// <summary>Start on the New game screen: the Game scene starts a new game on the chosen map.</summary>
        private void StartNewGame(NewGameSetup setup)
        {
            if (_leaving)
            {
                return;
            }

            _leaving = true;
            SaveHub.PendingLoad = null;
            MapChoice.Pending = setup?.MapId;
            Mogul.Simulation.Setup.GameSetupChoice.Pending = setup?.Game; // null: Career, Normal
            Mogul.Simulation.Setup.GameSetupChoice.PendingResortName = setup?.ResortName; // null: "New Resort"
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
            MapChoice.Pending = null; // the save's header names its map
            Mogul.Simulation.Setup.GameSetupChoice.Pending = null; // and the save holds its setup
            Mogul.Simulation.Setup.GameSetupChoice.PendingResortName = null; // and its resort name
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

        /// <summary>The Achievements caption shows the unlocked count ("7 / 24 unlocked"), like the panel's title bar.</summary>
        private void ShowAchievementsCount() =>
            Root.Q<Label>("achievements-caption").text = AchievementsPanel.CountText(_app.Achievements.UnlockedCount, _app.Achievements.Catalogue.Count);

        /// <summary>The panel covers the menu: the menu panel is hidden and its actions leave the focus order until Back.</summary>
        private void OpenAchievements()
        {
            SetActionsFocusable(false);
            _mainMenu.style.display = DisplayStyle.None;
            Achievements.Open();
        }

        private void OnAchievementsClosed()
        {
            _mainMenu.style.display = DisplayStyle.Flex;
            SetActionsFocusable(true);
            ShowAchievementsCount();
            _achievementsButton.Focus();
        }

        private void OnNavigationCancel(NavigationCancelEvent evt)
        {
            if (NewGame != null && NewGame.IsOpen)
            {
                evt.StopPropagation();
                NewGame.Back(); // a later step goes back to the mode step; the mode step closes
                return;
            }

            if (Achievements != null && Achievements.IsOpen)
            {
                evt.StopPropagation();
                Achievements.Close();
                return;
            }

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
