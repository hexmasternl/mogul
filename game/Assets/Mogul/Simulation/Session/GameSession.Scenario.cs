using System;
using System.Collections.Generic;
using Mogul.Simulation.Milestones;
using Mogul.Simulation.Setup;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// A scenario game (game-play-new-game-setup design §4; spec game-scenarios): the <see cref="ScenarioSystem"/> runs
    /// inside the milestone evaluation (after builds and nightly), the game pauses when the scenario ends, and a lost
    /// scenario cannot be unpaused.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>The scenario's win/lose check in a scenario game; null in Career and Sandbox.</summary>
        public ScenarioSystem Scenario { get; private set; }

        /// <summary>The scenario's catalogue entry in a scenario game (null when the catalogue no longer has it).</summary>
        public ScenarioEntry ScenarioEntry { get; private set; }

        /// <summary>Raised when the scenario is won or lost (the game is already paused); the UI shows the outcome panel.</summary>
        public event Action<ScenarioSystem> ScenarioEnded;

        /// <summary>
        /// Makes <paramref name="setup"/> this game's setup after a scenario's start save was restored (game-scenarios
        /// "Scenario start"): the start save brings the resort and its ledger, the player's choice brings the mode,
        /// difficulty and a fresh scenario state. The balance is not touched.
        /// </summary>
        public void UseScenarioStart(GameSetup setup)
        {
            UseSetup(setup);
            ApplySandbox();
            Scenario?.Evaluate();
        }

        /// <summary>Creates the scenario check for the current setup (none outside a scenario).</summary>
        private void UseScenario(IReadOnlyList<ScenarioGoal> goals = null)
        {
            var state = Setup.Scenario;
            if (state == null)
            {
                Scenario = null;
                ScenarioEntry = null;
                return;
            }

            ScenarioEntry = ScenarioCatalogue.Shipped.Find(state.ScenarioId);
            if (string.IsNullOrEmpty(state.Name) && ScenarioEntry != null)
            {
                state.Name = ScenarioEntry.Name;
            }

            Scenario = new ScenarioSystem(state, goals ?? (IReadOnlyList<ScenarioGoal>)ScenarioEntry?.Goals ?? Array.Empty<ScenarioGoal>(),
                MilestoneContext.Of(this), () => Calendar.LocalDateTime, () => Bank != null && Bank.InAdministration);
            Scenario.Ended += OnScenarioEnded;
        }

        /// <summary>Test hook: replaces the scenario's goals (the shipped catalogue's otherwise).</summary>
        public void UseScenarioGoals(IReadOnlyList<ScenarioGoal> goals) => UseScenario(goals);

        private void OnScenarioEnded(ScenarioSystem scenario)
        {
            Speed.Select(GameSpeed.Paused); // design §4: the game pauses on the outcome
            ScenarioEnded?.Invoke(scenario);
        }

        /// <summary>After a load: a lost scenario raises <see cref="ScenarioEnded"/> again (paused), so the lose screen reopens.</summary>
        private void ReopenLostScenario()
        {
            if (Scenario != null && Scenario.Outcome == ScenarioOutcome.Lost)
            {
                Speed.Select(GameSpeed.Paused);
                ScenarioEnded?.Invoke(Scenario);
            }
        }

        /// <summary>A lost scenario cannot be unpaused (game-scenarios "Lost saves reopen on the outcome").</summary>
        private void KeepLostScenarioPaused(GameSpeed speed)
        {
            if (speed != GameSpeed.Paused && Scenario != null && Scenario.Outcome == ScenarioOutcome.Lost)
            {
                Speed.Select(GameSpeed.Paused);
            }
        }

        /// <summary>The scenario evaluation after a build (with the milestones; nothing while a save is restored).</summary>
        private void EvaluateScenarioAfterBuild()
        {
            if (!_milestones.Suspended)
            {
                Scenario?.Evaluate();
            }
        }
    }
}
