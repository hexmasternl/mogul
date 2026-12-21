using System;
using System.Collections.Generic;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Setup;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.MainMenu
{
    /// <summary>The steps of the New game screen (game-play-new-game-setup design §3).</summary>
    public enum NewGameStep
    {
        /// <summary>The Career, Scenario and Sandbox cards; Next goes on.</summary>
        Mode,

        /// <summary>Career or Sandbox: the map cards, the resort name and (Career only) the difficulty; Start begins.</summary>
        Setup,

        /// <summary>Scenario: the scenario cards and the resort name; Start begins the selected scenario.</summary>
        Scenario,
    }

    /// <summary>
    /// The New game screen of the main menu (game-play-map-selection design §8, game-play-new-game-setup design §3; specs
    /// map-selection, new-game-setup): a panel over the menu with the dusk title bar "New game", a body that scrolls down
    /// and a bottom bar with Back and Next or Start. It is a small step flow:
    /// <list type="bullet">
    /// <item><see cref="NewGameStep.Mode"/>: the Career, Scenario and Sandbox cards, Career selected; Next goes to the
    /// mode's step, Back closes the screen.</item>
    /// <item><see cref="NewGameStep.Setup"/> (Career, Sandbox): the map cards, the resort name and, for Career only, the
    /// difficulty (Easy / Normal / Hard / Custom); Back returns to the mode step, Start raises <see cref="StartRequested"/>.</item>
    /// <item><see cref="NewGameStep.Scenario"/>: the scenario list (filled by the scenario code through
    /// <see cref="ScenarioStepShown"/>, <see cref="ScenarioList"/> and <see cref="SetScenario"/>) and the resort name.</item>
    /// </list>
    /// Start is enabled only with a valid, unused resort name (resort-identity rules). Keyboard extras: arrows move the
    /// selection of the step's cards, Enter is Next or Start (unless Back has focus), Escape steps back.
    /// </summary>
    public sealed class NewGamePanel
    {
        public const string InstanceName = "new-game-instance";
        public const string Title = "New game";
        public const string HiddenClass = "new-game--hidden";
        public const string ModeCardClass = "mode-card";
        public const string ModeSelectedClass = "mode-card--selected";
        public const string SegmentSelectedClass = "segment--selected";
        public const string NameUsedMessage = "This name is already used by a saved resort";
        public const string NoScenariosText = "No scenarios yet.";

        private readonly Func<IReadOnlyCollection<string>> _takenSlugs;
        private readonly List<ModeCard> _modes = new List<ModeCard>();
        private readonly Dictionary<DifficultyPreset, Button> _presetButtons = new Dictionary<DifficultyPreset, Button>();
        private readonly List<DifficultyRow> _rows = new List<DifficultyRow>();
        private readonly DifficultyLevel[] _levels = { DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Normal };
        private int _lastKeyFrame = -1;
        private GameSetup _scenarioSetup;
        private string _scenarioMapId;

        /// <param name="root">The main menu document root (holds the panel instance).</param>
        /// <param name="maps">The map cards and the default map.</param>
        /// <param name="takenSlugs">The slugs of the saved resorts (the save catalog); none when null.</param>
        public NewGamePanel(VisualElement root, IMapCardSource maps, Func<IReadOnlyCollection<string>> takenSlugs = null)
        {
            Container = root.Q(InstanceName) ?? throw new ArgumentException("The root has no " + InstanceName + ".", nameof(root));
            _takenSlugs = takenSlugs ?? (() => Array.Empty<string>());
            Frame = Container.Q("new-game-frame");
            Panel = Container.Q("new-game-panel");
            Body = Container.Q<ScrollView>("new-game-body");
            Body.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            Sections = Container.Q("new-game-sections");
            ModeSection = Container.Q("new-game-mode-section");
            MapSection = Container.Q("new-game-map-section");
            ScenarioSection = Container.Q("new-game-scenario-section");
            NameSection = Container.Q("new-game-name-section");
            DifficultySection = Container.Q("new-game-difficulty-section");
            ScenarioList = Container.Q("new-game-scenarios");
            ScenarioEmptyNote = Container.Q<Label>("new-game-scenarios-empty");
            NameField = Container.Q<TextField>("new-game-name");
            NameIssue = Container.Q<Label>("new-game-name-issue");
            SaveFile = Container.Q<Label>("new-game-save-file");
            BackButton = Container.Q<Button>("new-game-back");
            NextButton = Container.Q<Button>("new-game-next");
            StartButton = Container.Q<Button>("new-game-start");
            maps ??= new FixedMapCardSource(null, null);
            Maps = new MapCardList(Container.Q<ScrollView>("new-game-maps"), maps.Cards, maps.DefaultId);

            BuildModeCards(Container.Q("new-game-modes"));
            BuildDifficulty(Container.Q("new-game-difficulty-presets"), Container.Q("new-game-difficulty-values"));
            NameField.RegisterValueChangedCallback(_ => RefreshName());

            BackButton.clicked += Back;
            NextButton.clicked += Next;
            StartButton.clicked += StartGame;
            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Panel.RegisterCallback<NavigationMoveEvent>(OnMove, TrickleDown.TrickleDown);
            Panel.RegisterCallback<NavigationSubmitEvent>(OnSubmit, TrickleDown.TrickleDown);
            Panel.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Container.style.display = DisplayStyle.None;
            Scenarios = new ScenarioCards(this); // fills the scenario step from the scenario catalogue (4.3)
            ShowStep(NewGameStep.Mode);
        }

        /// <summary>The scenario step's cards.</summary>
        public ScenarioCards Scenarios { get; }

        public VisualElement Container { get; }

        public VisualElement Frame { get; }

        public VisualElement Panel { get; }

        /// <summary>The body: scrolls down when the step's sections are taller than the panel.</summary>
        public ScrollView Body { get; }

        /// <summary>The body's sections, top to bottom: mode, maps, scenarios, resort name, difficulty (the step shows some).</summary>
        public VisualElement Sections { get; }

        public VisualElement ModeSection { get; }

        public VisualElement MapSection { get; }

        public VisualElement ScenarioSection { get; }

        public VisualElement NameSection { get; }

        public VisualElement DifficultySection { get; }

        /// <summary>The map cards and the selection.</summary>
        public MapCardList Maps { get; }

        /// <summary>The Career, Scenario and Sandbox cards, in that order.</summary>
        public IReadOnlyList<ModeCard> Modes => _modes;

        public GameMode SelectedMode { get; private set; } = GameMode.Career;

        public NewGameStep Step { get; private set; } = NewGameStep.Mode;

        public Button BackButton { get; }

        /// <summary>Next: shown on the mode step only.</summary>
        public Button NextButton { get; }

        /// <summary>Start: shown on the setup and scenario steps.</summary>
        public Button StartButton { get; }

        public TextField NameField { get; }

        /// <summary>Why the name cannot be used, as text; empty (and hidden) when it can.</summary>
        public Label NameIssue { get; }

        /// <summary>"Save file: alpenrose.mgl".</summary>
        public Label SaveFile { get; }

        /// <summary>The scenario step's card container, for the scenario code (game-play-new-game-setup 4.3) to fill.</summary>
        public VisualElement ScenarioList { get; }

        /// <summary>"No scenarios yet.": shown while <see cref="ScenarioList"/> has no cards.</summary>
        public Label ScenarioEmptyNote { get; }

        /// <summary>The difficulty preset buttons (Easy, Normal, Hard, Custom).</summary>
        public IReadOnlyDictionary<DifficultyPreset, Button> PresetButtons => _presetButtons;

        /// <summary>The five value rows, in <see cref="DifficultyValues.Settings"/> order.</summary>
        public IReadOnlyList<DifficultyRow> DifficultyRows => _rows;

        public DifficultyPreset Preset { get; private set; } = DifficultyPreset.Normal;

        /// <summary>The chosen difficulty; Normal is <see cref="DifficultyValues.Normal"/> exactly.</summary>
        public DifficultyValues Difficulty => Preset switch
        {
            DifficultyPreset.Normal => DifficultyValues.Normal,
            DifficultyPreset.Custom => DifficultyValues.Custom(_levels),
            _ => DifficultyValues.FromPreset(Preset),
        };

        public bool IsOpen { get; private set; }

        /// <summary>The name issue as text; empty when the name is valid and its slug is free.</summary>
        public string NameIssueText
        {
            get
            {
                switch (ResortName.Validate(NameField.value))
                {
                    case ResortNameIssue.Empty:
                        return Mogul.UI.Hud.ResortSettingsPanel.EmptyMessage;
                    case ResortNameIssue.TooLong:
                        return Mogul.UI.Hud.ResortSettingsPanel.TooLongMessage;
                }

                return IsTaken(Slug) ? NameUsedMessage : string.Empty;
            }
        }

        /// <summary>The slug of the entered name (the first save's file name without .mgl).</summary>
        public string Slug => ResortSlug.From(ResortName.Normalise(NameField.value));

        /// <summary>True when Start can begin a game: a valid, unused name and (scenario step) a chosen scenario.</summary>
        public bool CanStart => Step != NewGameStep.Mode && NameIssueText.Length == 0 && (Step != NewGameStep.Scenario || _scenarioSetup != null);

        public event Action Opened;

        /// <summary>Raised by Back or Escape on the mode step: the main menu shows itself again.</summary>
        public event Action Closed;

        /// <summary>Raised when another step shows.</summary>
        public event Action<NewGameStep> StepChanged;

        /// <summary>
        /// Raised each time the scenario step shows: the scenario code fills <see cref="ScenarioList"/> (its cards) and
        /// calls <see cref="SetScenario"/> for the selected card.
        /// </summary>
        public event Action ScenarioStepShown;

        /// <summary>Raised by Start or Enter with what the new game starts with.</summary>
        public event Action<NewGameSetup> StartRequested;

        /// <summary>
        /// The mode, difficulty and (scenario) state Start begins the game with (game-play-new-game-setup design §1): Career
        /// with the chosen difficulty, Sandbox on Normal, or the selected scenario's setup.
        /// </summary>
        public GameSetup Game => SelectedMode switch
        {
            GameMode.Sandbox => new GameSetup(GameMode.Sandbox, DifficultyValues.Normal),
            GameMode.Scenario => _scenarioSetup,
            _ => new GameSetup(GameMode.Career, Difficulty),
        };

        /// <summary>What Start would begin now.</summary>
        public NewGameSetup Setup => new NewGameSetup(
            SelectedMode == GameMode.Scenario ? _scenarioMapId : Maps.SelectedId, Game, ResortName.Normalise(NameField.value));

        /// <summary>
        /// The scenario step's choice (game-play-new-game-setup 4.3): the scenario's setup (mode Scenario, its difficulty
        /// and state) and its map id; null clears it (Start is disabled until a scenario is chosen).
        /// </summary>
        public void SetScenario(GameSetup setup, string mapId)
        {
            if (setup != null && setup.Mode != GameMode.Scenario)
            {
                throw new ArgumentException("A scenario choice needs a Scenario setup.", nameof(setup));
            }

            _scenarioSetup = setup;
            _scenarioMapId = setup != null ? mapId : null;
            RefreshName();
        }

        /// <summary>Opens the screen on the mode step with Career selected, the base map, Normal and a suggested name.</summary>
        public void Open()
        {
            if (IsOpen)
            {
                return;
            }

            IsOpen = true;
            SelectMode(GameMode.Career);
            Maps.SelectDefault();
            SelectPreset(DifficultyPreset.Normal);
            NameField.SetValueWithoutNotify(SuggestedName(_takenSlugs()));
            SetScenario(null, null);
            Container.style.display = DisplayStyle.Flex;
            ShowStep(NewGameStep.Mode);
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        /// <summary>Types <paramref name="name"/> into the resort name field (what the player's typing does).</summary>
        public void SetName(string name)
        {
            NameField.value = name ?? string.Empty;
            RefreshName();
        }

        /// <summary>Selects a mode card (mode step).</summary>
        public void SelectMode(GameMode mode)
        {
            SelectedMode = mode;
            foreach (var card in _modes)
            {
                card.SetSelected(card.Mode == mode);
            }
        }

        /// <summary>Next on the mode step: the setup step (Career, Sandbox) or the scenario step.</summary>
        public void Next()
        {
            if (!IsOpen || Step != NewGameStep.Mode)
            {
                return;
            }

            ShowStep(SelectedMode == GameMode.Scenario ? NewGameStep.Scenario : NewGameStep.Setup);
        }

        /// <summary>Back: the mode step from a later step (the mode stays chosen); closes the screen on the mode step.</summary>
        public void Back()
        {
            if (!IsOpen)
            {
                return;
            }

            if (Step == NewGameStep.Mode)
            {
                Close();
            }
            else
            {
                ShowStep(NewGameStep.Mode);
            }
        }

        /// <summary>Start: asks the main menu to begin a game with <see cref="Setup"/>, when <see cref="CanStart"/>.</summary>
        public void StartGame()
        {
            if (IsOpen && CanStart)
            {
                StartRequested?.Invoke(Setup);
            }
        }

        /// <summary>Enter: Next on the mode step, Start on the others.</summary>
        public void Confirm()
        {
            if (Step == NewGameStep.Mode)
            {
                Next();
            }
            else
            {
                StartGame();
            }
        }

        /// <summary>Picks a difficulty preset; Easy, Normal and Hard set all five values, Custom keeps the values shown.</summary>
        public void SelectPreset(DifficultyPreset preset)
        {
            Preset = preset;
            if (preset != DifficultyPreset.Custom)
            {
                var level = preset switch
                {
                    DifficultyPreset.Easy => DifficultyLevel.Easy,
                    DifficultyPreset.Hard => DifficultyLevel.Hard,
                    _ => DifficultyLevel.Normal,
                };
                for (var i = 0; i < _levels.Length; i++)
                {
                    _levels[i] = level;
                }
            }

            RefreshDifficulty();
        }

        /// <summary>Sets one value's level; switches to Custom.</summary>
        public void SetLevel(DifficultySetting setting, DifficultyLevel level)
        {
            Preset = DifficultyPreset.Custom;
            _levels[(int)setting] = level;
            RefreshDifficulty();
        }

        /// <summary>Shows <paramref name="values"/>' preset and levels (a preset, or Custom with its five levels).</summary>
        public void SetDifficulty(DifficultyValues values)
        {
            if (values == null)
            {
                return;
            }

            for (var i = 0; i < _levels.Length; i++)
            {
                _levels[i] = values.Levels[i];
            }

            Preset = values.Preset;
            RefreshDifficulty();
        }

        /// <summary>
        /// The name a new game gets today ("New Resort", resort-identity spec), or "New Resort 2", "New Resort 3", … when
        /// its slug is already used by a saved resort, so the suggestion can always be started.
        /// </summary>
        public static string SuggestedName(IReadOnlyCollection<string> takenSlugs)
        {
            var name = ResortName.Default;
            for (var n = 2; IsTaken(takenSlugs, ResortSlug.From(name)) && n < 1000; n++)
            {
                name = ResortName.Default + " " + n;
            }

            return name;
        }

        private bool IsTaken(string slug) => IsTaken(_takenSlugs(), slug);

        private static bool IsTaken(IReadOnlyCollection<string> taken, string slug)
        {
            if (taken == null)
            {
                return false;
            }

            foreach (var s in taken)
            {
                if (string.Equals(s, slug, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private void ShowStep(NewGameStep step)
        {
            Step = step;
            var setup = step == NewGameStep.Setup;
            Show(ModeSection, step == NewGameStep.Mode);
            Show(MapSection, setup);
            Show(ScenarioSection, step == NewGameStep.Scenario);
            Show(NameSection, step != NewGameStep.Mode);
            Show(DifficultySection, setup && SelectedMode == GameMode.Career);
            Show(NextButton, step == NewGameStep.Mode);
            Show(StartButton, step != NewGameStep.Mode);
            Body.scrollOffset = Vector2.zero;
            if (step == NewGameStep.Scenario)
            {
                ScenarioStepShown?.Invoke();
                Show(ScenarioEmptyNote, ScenarioList.childCount == 0);
            }

            RefreshName();
            FocusSelected();
            Panel.schedule.Execute(() =>
            {
                // Once laid out (a just-shown element may not take focus yet): focus and show the selected card.
                if (IsOpen && Step == step)
                {
                    FocusSelected();
                    if (step == NewGameStep.Setup)
                    {
                        Maps.ScrollToSelected();
                    }
                }
            });
            StepChanged?.Invoke(step);
        }

        private static void Show(VisualElement element, bool shown)
        {
            element.EnableInClassList(HiddenClass, !shown);
            element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void RefreshName()
        {
            var issue = NameIssueText;
            NameIssue.text = issue;
            Show(NameIssue, issue.Length > 0);
            Show(NameIssue.parent, issue.Length > 0); // the row with the cross icon
            SaveFile.text = issue.Length > 0 ? string.Empty : $"Save file: {Slug}.mgl";
            Show(SaveFile, issue.Length == 0);
            StartButton.SetEnabled(CanStart);
        }

        private void FocusSelected()
        {
            if (!IsOpen)
            {
                return;
            }

            if (Step == NewGameStep.Mode)
            {
                _modes[(int)SelectedMode].Root.Focus();
            }
            else if (Step == NewGameStep.Setup && Maps.Selected != null)
            {
                Maps.Selected.Root.Focus();
            }
            else if (StartButton.enabledSelf)
            {
                StartButton.Focus();
            }
            else
            {
                NameField.Focus();
            }
        }

        private void BuildModeCards(VisualElement parent)
        {
            AddMode(parent, GameMode.Career, "Career", "Grow a resort from an empty valley, at the difficulty you choose.");
            AddMode(parent, GameMode.Scenario, "Scenario", "Meet a set of goals before a deadline to win.");
            AddMode(parent, GameMode.Sandbox, "Sandbox", "Build freely: unlimited money and everything unlocked.");
            SelectMode(GameMode.Career);
        }

        private void AddMode(VisualElement parent, GameMode mode, string name, string description)
        {
            var card = new ModeCard(mode, name, description);
            card.Root.clicked += () => SelectMode(mode);
            _modes.Add(card);
            parent.Add(card.Root);
        }

        private void BuildDifficulty(VisualElement presets, VisualElement values)
        {
            foreach (DifficultyPreset preset in Enum.GetValues(typeof(DifficultyPreset)))
            {
                var p = preset;
                var button = new Button(() => SelectPreset(p)) { name = "new-game-difficulty-" + p.ToString().ToLowerInvariant(), text = p.ToString(), tooltip = string.Empty };
                button.AddToClassList("mogul-button");
                button.AddToClassList("segment");
                _presetButtons[p] = button;
                presets.Add(button);
            }

            foreach (var setting in DifficultyValues.Settings)
            {
                var row = new DifficultyRow(setting, (s, l) => SetLevel(s, l));
                _rows.Add(row);
                values.Add(row.Root);
            }

            RefreshDifficulty();
        }

        private void RefreshDifficulty()
        {
            foreach (var pair in _presetButtons)
            {
                pair.Value.EnableInClassList(SegmentSelectedClass, pair.Key == Preset);
            }

            var values = Difficulty;
            foreach (var row in _rows)
            {
                row.Show(values, Preset == DifficultyPreset.Custom);
            }
        }

        private bool IsRepeat()
        {
            // One Enter or Escape press can arrive as both a key event and a navigation event: act once per frame.
            if (_lastKeyFrame == Time.frameCount && Application.isPlaying)
            {
                return true;
            }

            _lastKeyFrame = Time.frameCount;
            return false;
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            evt.StopPropagation();
            if (!IsRepeat())
            {
                Back();
            }
        }

        /// <summary>Arrow keys step the selection of the step's cards (focus follows it), unless the name field has focus.</summary>
        private void OnMove(NavigationMoveEvent evt)
        {
            if (Step == NewGameStep.Scenario || IsInNameField(evt.target))
            {
                return; // the scenario cards handle their own keys; the name field keeps its caret keys
            }

            var step = evt.direction switch
            {
                NavigationMoveEvent.Direction.Right => 1,
                NavigationMoveEvent.Direction.Down => 1,
                NavigationMoveEvent.Direction.Left => -1,
                NavigationMoveEvent.Direction.Up => -1,
                _ => 0,
            };
            if (step == 0)
            {
                return;
            }

            evt.StopPropagation();
            Panel.focusController?.IgnoreEvent(evt);
            if (Step == NewGameStep.Mode)
            {
                SelectMode((GameMode)Mathf.Clamp((int)SelectedMode + step, 0, _modes.Count - 1));
            }
            else
            {
                Maps.Move(step);
            }

            FocusSelected();
        }

        private bool IsInNameField(IEventHandler target)
        {
            for (var e = target as VisualElement; e != null; e = e.parent)
            {
                if (e == NameField)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsOwnClick(IEventHandler target) =>
            target is Button button && (button == BackButton || button == NextButton || button == StartButton
                                        || _presetButtons.ContainsValue(button) || button.ClassListContains(DifficultyRow.SegmentClass));

        /// <summary>Enter is Next or Start, unless a button has focus (then it is that button's own click).</summary>
        private void OnSubmit(NavigationSubmitEvent evt)
        {
            if (IsOwnClick(evt.target))
            {
                return;
            }

            evt.StopPropagation();
            Panel.focusController?.IgnoreEvent(evt);
            if (!IsRepeat())
            {
                Confirm();
            }
        }

        private void OnKey(KeyDownEvent evt)
        {
            switch (evt.keyCode)
            {
                case KeyCode.Escape:
                    evt.StopPropagation();
                    if (!IsRepeat())
                    {
                        Back();
                    }

                    break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    if (!IsOwnClick(evt.target))
                    {
                        evt.StopPropagation();
                        if (!IsRepeat())
                        {
                            Confirm();
                        }
                    }

                    break;
            }
        }

        /// <summary>One mode's card: a button (the whole card is the hit target) with the name, a check badge and a line of text.</summary>
        public sealed class ModeCard
        {
            internal ModeCard(GameMode mode, string name, string description)
            {
                Mode = mode;
                Root = new Button { name = "mode-card-" + mode.ToString().ToLowerInvariant(), tooltip = string.Empty };
                Root.AddToClassList("mogul-button");
                Root.AddToClassList(ModeCardClass);

                var header = new VisualElement { pickingMode = PickingMode.Ignore };
                header.AddToClassList("mode-card__header");
                Root.Add(header);
                Name = new Label(name) { name = "mode-card-name", pickingMode = PickingMode.Ignore };
                Name.AddToClassList("h3");
                Name.AddToClassList("mode-card__name");
                header.Add(Name);

                Check = new VisualElement { name = "mode-card-check", pickingMode = PickingMode.Ignore };
                Check.AddToClassList("map-card__check");
                Check.AddToClassList("mode-card__check");
                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("map-card__check-icon");
                Check.Add(icon);
                header.Add(Check);

                Description = new Label(description) { name = "mode-card-description", pickingMode = PickingMode.Ignore };
                Description.AddToClassList("body");
                Description.AddToClassList("mode-card__description");
                Root.Add(Description);
            }

            public GameMode Mode { get; }

            public Button Root { get; }

            public Label Name { get; }

            public Label Description { get; }

            /// <summary>The check badge: shown on the selected card only, so the selection is never colour alone.</summary>
            public VisualElement Check { get; }

            public bool IsSelected { get; private set; }

            internal void SetSelected(bool selected)
            {
                IsSelected = selected;
                Root.EnableInClassList(ModeSelectedClass, selected);
                Check.style.visibility = selected ? Visibility.Visible : Visibility.Hidden;
            }
        }

        /// <summary>
        /// One difficulty value: its name, its chosen level and multiplier as text ("Hard · × 1.25") and, in Custom, the
        /// three levels as segment buttons.
        /// </summary>
        public sealed class DifficultyRow
        {
            public const string SegmentClass = "difficulty-row__segment";

            private readonly Button[] _segments = new Button[3];

            internal DifficultyRow(DifficultySetting setting, Action<DifficultySetting, DifficultyLevel> pick)
            {
                Setting = setting;
                Root = new VisualElement { name = "new-game-difficulty-row-" + setting };
                Root.AddToClassList("difficulty-row");

                var text = new VisualElement { pickingMode = PickingMode.Ignore };
                text.AddToClassList("difficulty-row__text");
                Root.Add(text);
                Key = new Label(Mogul.UI.Hud.ResortSettingsPanel.SettingText(setting)) { pickingMode = PickingMode.Ignore };
                Key.AddToClassList("label");
                Key.AddToClassList("difficulty-row__key");
                text.Add(Key);
                Value = new Label { name = "new-game-difficulty-value-" + setting, pickingMode = PickingMode.Ignore };
                Value.AddToClassList("body");
                Value.AddToClassList("difficulty-row__value");
                text.Add(Value);

                Levels = new VisualElement { name = "new-game-difficulty-levels-" + setting };
                Levels.AddToClassList("segmented");
                Levels.AddToClassList("difficulty-row__levels");
                Root.Add(Levels);
                for (var i = 0; i < 3; i++)
                {
                    var level = (DifficultyLevel)i;
                    var button = new Button(() => pick(setting, level))
                    {
                        name = "new-game-difficulty-" + setting + "-" + level,
                        text = LevelName(setting, level),
                        tooltip = string.Empty,
                    };
                    button.AddToClassList("mogul-button");
                    button.AddToClassList("segment");
                    button.AddToClassList(SegmentClass);
                    _segments[i] = button;
                    Levels.Add(button);
                }
            }

            public DifficultySetting Setting { get; }

            public VisualElement Root { get; }

            public Label Key { get; }

            /// <summary>The chosen level as text, with the multiplier for the numeric values.</summary>
            public Label Value { get; }

            /// <summary>The three level buttons; shown in Custom only.</summary>
            public VisualElement Levels { get; }

            public Button SegmentOf(DifficultyLevel level) => _segments[(int)level];

            /// <summary>Easy / Normal / Hard, or Mild / Normal / Harsh for the weather.</summary>
            public static string LevelName(DifficultySetting setting, DifficultyLevel level)
            {
                if (setting == DifficultySetting.WeatherHarshness)
                {
                    return level switch
                    {
                        DifficultyLevel.Easy => "Mild",
                        DifficultyLevel.Hard => "Harsh",
                        _ => "Normal",
                    };
                }

                return level.ToString();
            }

            internal void Show(DifficultyValues values, bool custom)
            {
                Value.text = Mogul.UI.Hud.ResortSettingsPanel.ValueText(values, Setting);
                Levels.style.display = custom ? DisplayStyle.Flex : DisplayStyle.None;
                var chosen = values.LevelOf(Setting);
                for (var i = 0; i < _segments.Length; i++)
                {
                    _segments[i].EnableInClassList(SegmentSelectedClass, (int)chosen == i);
                }
            }
        }
    }
}
