using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Setup
{
    /// <summary>How a game is played (new-game-setup "Mode is the first step").</summary>
    public enum GameMode
    {
        /// <summary>Today's game: a sandbox with goals. The default.</summary>
        Career,

        /// <summary>A finite challenge from the scenario catalogue, won or lost against goals and a deadline.</summary>
        Scenario,

        /// <summary>Unlimited money, everything available and unlocked, no debt.</summary>
        Sandbox,
    }

    /// <summary>The result of a scenario (game-scenarios); latched once decided.</summary>
    public enum ScenarioOutcome
    {
        Running,
        Won,
        Lost,
    }

    /// <summary>
    /// A scenario game's own state (game-play-new-game-setup design §4): the scenario id, its deadline, the last goal
    /// values and the outcome. A placeholder the scenario tasks (section 4) fill in; saved in the setup section.
    /// </summary>
    public sealed class ScenarioState
    {
        public ScenarioState(string scenarioId)
        {
            ScenarioId = scenarioId ?? throw new ArgumentNullException(nameof(scenarioId));
        }

        /// <summary>The catalogue id of the scenario.</summary>
        public string ScenarioId { get; }

        /// <summary>The scenario's display name (also written to the save header); empty when unknown.</summary>
        public string Name { get; set; } = "";

        /// <summary>The last day the goals can be met (local date); null when there is none or it was cleared (Keep playing).</summary>
        public DateTime? Deadline { get; set; }

        /// <summary>The goal values of the last evaluation, in the scenario's goal order.</summary>
        public List<double> LastGoalValues { get; } = new List<double>();

        /// <summary>Running until the scenario is won or lost; latched.</summary>
        public ScenarioOutcome Outcome { get; set; } = ScenarioOutcome.Running;
    }

    /// <summary>
    /// How a game was set up (game-play-new-game-setup design §1): its mode, its difficulty and, in a scenario, the
    /// scenario's state. Created by the New game screen, handed to the Game scene through <see cref="GameSetupChoice"/>
    /// and given to the <c>GameSession</c> at creation; systems read it from the session, nothing reads a global. A game
    /// without setup data (a save from before setups, a session made without one) is <see cref="CareerNormal"/>.
    /// </summary>
    public sealed class GameSetup
    {
        public GameSetup(GameMode mode, DifficultyValues difficulty, ScenarioState scenario = null)
        {
            Mode = mode;
            Difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
            Scenario = scenario;
            if (mode == GameMode.Scenario && scenario == null)
            {
                throw new ArgumentException("A scenario game needs its scenario state.", nameof(scenario));
            }
        }

        public GameMode Mode { get; }

        /// <summary>The game's difficulty; fixed for the whole game.</summary>
        public DifficultyValues Difficulty { get; }

        /// <summary>The scenario's state in a <see cref="GameMode.Scenario"/> game; null otherwise.</summary>
        public ScenarioState Scenario { get; }

        public bool IsSandbox => Mode == GameMode.Sandbox;

        /// <summary>A Career game on Normal difficulty: today's game, the default.</summary>
        public static GameSetup CareerNormal => new GameSetup(GameMode.Career, DifficultyValues.Normal);

        public override string ToString() => Scenario == null ? $"{Mode}, {Difficulty.Preset}" : $"{Mode} {Scenario.ScenarioId}, {Difficulty.Preset}";
    }
}
