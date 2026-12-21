using System;
using System.Collections.Generic;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Session;
using UnityEngine;
using UnityEngine.UIElements;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The Resort settings panel (game-hud-resort-menu design §9): a modal over a scrim with the resort name field,
    /// the reason an invalid name cannot be applied, a live "Save file: &lt;slug&gt;.mgl" preview that uses the same
    /// <see cref="ResortSlug.MakeUnique"/> call as Apply, and Apply / Cancel. Enter applies, Escape cancels.
    /// The Open to public switch (game-play-open-to-public design §8) acts at once: Apply and Cancel only concern the name.
    /// While the resort is open but not ready, a hint says that no guests will come yet.
    /// </summary>
    public sealed class ResortSettingsPanel
    {
        public const string EmptyMessage = "Enter a name";
        public const string OpenText = "Open";
        public const string ClosedText = "Closed";
        public static readonly string TooLongMessage = $"Use at most {ResortName.MaxLength} characters";

        private readonly Func<GameSession> _session;
        private readonly Func<IReadOnlyCollection<string>> _takenSlugs;

        /// <param name="root">The HUD document root.</param>
        /// <param name="session">The running game.</param>
        /// <param name="takenSlugs">The slugs of the saved resorts (the save catalog).</param>
        public ResortSettingsPanel(VisualElement root, Func<GameSession> session, Func<IReadOnlyCollection<string>> takenSlugs)
        {
            _session = session;
            _takenSlugs = takenSlugs;
            Container = root.Q("resort-settings-instance");
            Scrim = root.Q("resort-settings-scrim");
            Panel = root.Q("resort-settings-panel");
            NameField = root.Q<TextField>("resort-name");
            Issue = root.Q<Label>("resort-name-issue");
            SaveFile = root.Q<Label>("resort-save-file");
            ApplyButton = root.Q<Button>("resort-settings-apply");
            CancelButton = root.Q<Button>("resort-settings-cancel");
            OpenRow = root.Q("resort-open-row");
            OpenSwitch = root.Q<Toggle>("resort-open-switch");
            OpenState = root.Q<Label>("resort-open-state");
            NotReadyHint = root.Q<Label>("resort-not-ready");
            DifficultyPreset = root.Q<Label>("resort-difficulty-preset");
            DifficultyValues = root.Q("resort-difficulty-values");
            var track = OpenSwitch.Q(className: Toggle.checkmarkUssClassName);
            var knob = new VisualElement { pickingMode = PickingMode.Ignore };
            knob.AddToClassList("resort-open-switch__knob");
            track?.Add(knob);
            OpenSwitch.RegisterValueChangedCallback(evt => SetOpen(evt.newValue));
            // The whole row is the hit target: a tap beside the switch flips it too.
            OpenRow.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.target != OpenSwitch && !OpenSwitch.Contains(evt.target as VisualElement))
                {
                    OpenSwitch.value = !OpenSwitch.value;
                }
            });
            // Network rebuilds (a lift or slope finished) can change readiness while the panel is open.
            Panel.schedule.Execute(() =>
            {
                if (IsOpen)
                {
                    RefreshOpen();
                }
            }).Every(500);

            NameField.maxLength = 60;
            NameField.RegisterValueChangedCallback(_ => Refresh());
            NameField.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            Panel.RegisterCallback<NavigationCancelEvent>(OnCancel);
            Panel.RegisterCallback<NavigationSubmitEvent>(OnSubmit);
            ApplyButton.clicked += Apply;
            CancelButton.clicked += Cancel;
            Scrim.RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
        }

        public VisualElement Container { get; }

        public VisualElement Scrim { get; }

        public VisualElement Panel { get; }

        public TextField NameField { get; }

        public Label Issue { get; }

        public Label SaveFile { get; }

        public Button ApplyButton { get; }

        public Button CancelButton { get; }

        /// <summary>The Open to public row; the whole row is the 44 px hit target.</summary>
        public VisualElement OpenRow { get; }

        /// <summary>The switch-style toggle that opens or closes the resort at once.</summary>
        public Toggle OpenSwitch { get; }

        /// <summary>"Open" or "Closed" next to the switch.</summary>
        public Label OpenState { get; }

        /// <summary>The hint shown while the resort is open but not ready.</summary>
        public Label NotReadyHint { get; }

        /// <summary>The game's difficulty preset as text ("Easy", "Normal", "Hard" or "Custom"); read-only.</summary>
        public Label DifficultyPreset { get; }

        /// <summary>The five difficulty values, one read-only fact row each (key and value labels, no controls).</summary>
        public VisualElement DifficultyValues { get; }

        public bool IsOpen { get; private set; }

        public event Action Closed;

        /// <summary>The name of a difficulty value as the panel lists it.</summary>
        public static string SettingText(Mogul.Simulation.Setup.DifficultySetting setting) => setting switch
        {
            Mogul.Simulation.Setup.DifficultySetting.StartingMoney => "Starting money",
            Mogul.Simulation.Setup.DifficultySetting.ConstructionPrices => "Construction prices",
            Mogul.Simulation.Setup.DifficultySetting.VisitorDemand => "Visitor demand",
            Mogul.Simulation.Setup.DifficultySetting.WeatherHarshness => "Weather",
            _ => "Breakdown rate",
        };

        /// <summary>
        /// A value's level as text: Easy / Normal / Hard (Mild / Normal / Harsh for the weather), with its multiplier
        /// for the numeric values, for example "Hard · × 1.25" or "Harsh".
        /// </summary>
        public static string ValueText(Mogul.Simulation.Setup.DifficultyValues values, Mogul.Simulation.Setup.DifficultySetting setting)
        {
            var level = values.LevelOf(setting);
            if (setting == Mogul.Simulation.Setup.DifficultySetting.WeatherHarshness)
            {
                return level switch
                {
                    Mogul.Simulation.Setup.DifficultyLevel.Easy => "Mild",
                    Mogul.Simulation.Setup.DifficultyLevel.Hard => "Harsh",
                    _ => "Normal",
                };
            }

            var factor = setting switch
            {
                Mogul.Simulation.Setup.DifficultySetting.StartingMoney => values.StartingMoney,
                Mogul.Simulation.Setup.DifficultySetting.ConstructionPrices => values.ConstructionPrices,
                Mogul.Simulation.Setup.DifficultySetting.VisitorDemand => values.VisitorDemand,
                _ => values.BreakdownRate,
            };
            return level + " · \u00d7 " + factor.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Fills the read-only difficulty rows from the session's setup (fixed for the game).</summary>
        public void RefreshDifficulty()
        {
            var session = _session();
            if (session == null || DifficultyPreset == null || DifficultyValues == null)
            {
                return;
            }

            var values = session.Difficulty;
            DifficultyPreset.text = values.Preset.ToString();
            DifficultyValues.Clear();
            foreach (var setting in Mogul.Simulation.Setup.DifficultyValues.Settings)
            {
                var row = new VisualElement { name = "resort-difficulty-" + setting, pickingMode = PickingMode.Ignore };
                row.AddToClassList("resort-difficulty__row");
                var key = new Label(SettingText(setting)) { pickingMode = PickingMode.Ignore };
                key.AddToClassList("label");
                key.AddToClassList("resort-difficulty__key");
                var value = new Label(ValueText(values, setting)) { name = "resort-difficulty-value-" + setting, pickingMode = PickingMode.Ignore };
                value.AddToClassList("body");
                value.AddToClassList("resort-difficulty__value");
                row.Add(key);
                row.Add(value);
                DifficultyValues.Add(row);
            }
        }

        /// <summary>The issue with the entered name, if any.</summary>
        public ResortNameIssue CurrentIssue => ResortName.Validate(NameField.value);

        /// <summary>The slug Apply would give the entered name (with any uniqueness suffix).</summary>
        public string PreviewSlug
        {
            get
            {
                var session = _session();
                var own = session?.Resort.Slug;
                return ResortSlug.MakeUnique(ResortSlug.From(ResortName.Normalise(NameField.value)), _takenSlugs(), own);
            }
        }

        public void Open()
        {
            var session = _session();
            if (IsOpen || session == null)
            {
                return;
            }

            IsOpen = true;
            NameField.SetValueWithoutNotify(session.Resort.Name);
            Refresh();
            RefreshOpen();
            RefreshDifficulty();
            Container.RemoveFromClassList("hud--hidden");
            Container.style.display = DisplayStyle.Flex;
            NameField.Focus();
            NameField.SelectAll();
            // Focus lands once the panel has a layout; select again then, so typing replaces the name.
            NameField.schedule.Execute(() =>
            {
                if (IsOpen)
                {
                    NameField.Focus();
                    NameField.SelectAll();
                }
            });
        }

        /// <summary>Renames the resort when the name is valid, then closes; an invalid name keeps the panel open.</summary>
        public void Apply()
        {
            var session = _session();
            if (!IsOpen || session == null || CurrentIssue != ResortNameIssue.Ok)
            {
                return;
            }

            session.Rename(NameField.value, _takenSlugs());
            Close();
        }

        public void Cancel() => Close();

        private void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            NameField.Blur();
            Container.style.display = DisplayStyle.None;
            Closed?.Invoke();
        }

        private void Refresh()
        {
            var issue = CurrentIssue;
            Issue.text = issue switch
            {
                ResortNameIssue.Empty => EmptyMessage,
                ResortNameIssue.TooLong => TooLongMessage,
                _ => string.Empty,
            };
            Issue.EnableInClassList("hud--hidden", issue == ResortNameIssue.Ok);
            ApplyButton.SetEnabled(issue == ResortNameIssue.Ok);
            SaveFile.text = $"Save file: {PreviewSlug}.mgl";
        }

        private void SetOpen(bool open)
        {
            _session()?.SetOpenToPublic(open);
            RefreshOpen();
        }

        /// <summary>The switch, its text and the not-ready hint from the session.</summary>
        public void RefreshOpen()
        {
            var session = _session();
            if (session == null)
            {
                return;
            }

            var open = session.OpenToPublic;
            OpenSwitch.SetValueWithoutNotify(open);
            OpenState.text = open ? OpenText : ClosedText;
            NotReadyHint.EnableInClassList("hud--hidden", !open || session.IsReadyForGuests);
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter || evt.character == '\n')
            {
                evt.StopPropagation();
                Apply();
            }
            else if (evt.keyCode == KeyCode.Escape)
            {
                evt.StopPropagation();
                Cancel();
            }
        }

        private void OnSubmit(NavigationSubmitEvent evt)
        {
            if (evt.target == ApplyButton || evt.target == CancelButton || evt.target == OpenSwitch)
            {
                return; // the button's own click
            }

            evt.StopPropagation();
            Apply();
        }

        private void OnCancel(NavigationCancelEvent evt)
        {
            evt.StopPropagation();
            Cancel();
        }
    }
}
