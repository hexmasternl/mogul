using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Setup;
using UnityEngine.UIElements;

namespace Mogul.UI.Game
{
    /// <summary>
    /// The scenario's win and lose screen (game-scenarios "Win and lose screen"; game-play-new-game-setup 4.4): a modal
    /// over a scrim with "Scenario won" or "Scenario lost", the reason, every goal with its final value and met or not, and
    /// the date. A win offers Keep playing, Try again and Main menu; a loss Try again and Main menu. The game is paused
    /// while it shows (the session paused it); there is no close button and Escape does nothing, so a lost game cannot be
    /// played on. Every button is at least 48 px high (the message panel's buttons).
    /// </summary>
    public sealed class ScenarioOutcomePanel
    {
        public const string InstanceName = "scenario-outcome-instance";
        public const string WonTitle = "Scenario won";
        public const string LostTitle = "Scenario lost";

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public ScenarioOutcomePanel(VisualElement root)
        {
            Container = root.Q(InstanceName);
            Panel = Container.Q("scenario-outcome-panel");
            Title = Container.Q<Label>("scenario-outcome-title");
            Reason = Container.Q<Label>("scenario-outcome-reason");
            Date = Container.Q<Label>("scenario-outcome-date");
            Goals = Container.Q("scenario-outcome-goals");
            KeepPlayingButton = Container.Q<Button>("scenario-outcome-keep-playing");
            TryAgainButton = Container.Q<Button>("scenario-outcome-try-again");
            MainMenuButton = Container.Q<Button>("scenario-outcome-main-menu");
            KeepPlayingButton.clicked += () => KeepPlaying?.Invoke();
            TryAgainButton.clicked += () => TryAgain?.Invoke();
            MainMenuButton.clicked += () => MainMenu?.Invoke();
            Panel.RegisterCallback<NavigationCancelEvent>(e => e.StopPropagation()); // a decision is needed: no Escape
            Container.style.display = DisplayStyle.None;
        }

        public VisualElement Container { get; }

        public VisualElement Panel { get; }

        public Label Title { get; }

        public Label Reason { get; }

        /// <summary>"30 April 2028".</summary>
        public Label Date { get; }

        public VisualElement Goals { get; }

        public Button KeepPlayingButton { get; }

        public Button TryAgainButton { get; }

        public Button MainMenuButton { get; }

        public bool IsOpen { get; private set; }

        /// <summary>The goal lines shown: "Reputation at least 50" and "54 / 50 · met".</summary>
        public IReadOnlyList<(string Goal, string Value)> GoalLines => _lines;

        private readonly List<(string, string)> _lines = new List<(string, string)>();

        public event Action KeepPlaying;

        public event Action TryAgain;

        public event Action MainMenu;

        /// <summary>Shows the outcome of <paramref name="scenario"/> decided on <paramref name="date"/>.</summary>
        public void Show(ScenarioSystem scenario, DateTime date)
        {
            var won = scenario.Outcome == ScenarioOutcome.Won;
            Title.text = won ? WonTitle : LostTitle;
            Reason.text = scenario.State.Name + ": " + scenario.ReasonText;
            Date.text = (scenario.DecidedOn ?? date).ToString("d MMMM yyyy", Invariant);
            Goals.Clear();
            _lines.Clear();
            for (var i = 0; i < scenario.Goals.Count; i++)
            {
                var goal = scenario.Goals[i];
                var value = scenario.ValueOf(i);
                var met = goal.IsMet(value);
                var text = goal.ProgressText(value) + (met ? " · met" : " · not met");
                _lines.Add((goal.Description, text));
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("scenario-outcome__goal");
                var name = new Label(goal.Description) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("body");
                name.AddToClassList("scenario-outcome__goal-name");
                var valueLabel = new Label(text) { pickingMode = PickingMode.Ignore };
                valueLabel.AddToClassList("body");
                valueLabel.AddToClassList("scenario-outcome__goal-value");
                valueLabel.EnableInClassList("scenario-outcome__goal-value--met", met);
                row.Add(name);
                row.Add(valueLabel);
                Goals.Add(row);
            }

            KeepPlayingButton.style.display = won ? DisplayStyle.Flex : DisplayStyle.None;
            // The primary (brand) action: Keep playing on a win, Try again on a loss.
            TryAgainButton.EnableInClassList("message-panel__primary", !won);
            Container.style.display = DisplayStyle.Flex;
            IsOpen = true;
            (won ? KeepPlayingButton : TryAgainButton).Focus();
        }

        public void Close()
        {
            IsOpen = false;
            Container.style.display = DisplayStyle.None;
        }
    }
}
