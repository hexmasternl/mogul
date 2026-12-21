using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Setup;
using Mogul.Simulation.Weather;

namespace Mogul.Simulation.Saving
{
    /// <summary>
    /// The game's setup (format 49, game-play-new-game-setup design §6): the mode, the difficulty preset, the level of each
    /// of the five values and the numbers they resolved to (so tuning the difficulty table later doesn't change a running
    /// game), and in a scenario its state. Older saves migrate to Career, Normal.
    /// </summary>
    public sealed class SetupSnapshot
    {
        public string Mode = nameof(GameMode.Career);

        public string Preset = nameof(DifficultyPreset.Normal);

        /// <summary>The five levels in <see cref="DifficultyValues.Settings"/> order.</summary>
        public List<string> Levels = new List<string>();

        public double StartingMoney = 1.0;

        public double ConstructionPrices = 1.0;

        public double VisitorDemand = 1.0;

        public float WeatherPrecipitationFactor = 1f;

        public float WeatherTemperatureOffset;

        public float WeatherWindFactor = 1f;

        public double BreakdownRate = 1.0;

        /// <summary>The scenario's state in a scenario game; null otherwise.</summary>
        public ScenarioSnapshot Scenario;

        /// <summary>The snapshot of <paramref name="setup"/>.</summary>
        public static SetupSnapshot Capture(GameSetup setup)
        {
            var d = setup.Difficulty;
            var s = new SetupSnapshot
            {
                Mode = setup.Mode.ToString(),
                Preset = d.Preset.ToString(),
                StartingMoney = d.StartingMoney,
                ConstructionPrices = d.ConstructionPrices,
                VisitorDemand = d.VisitorDemand,
                WeatherPrecipitationFactor = d.Weather.PrecipitationFactor,
                WeatherTemperatureOffset = d.Weather.TemperatureOffset,
                WeatherWindFactor = d.Weather.WindFactor,
                BreakdownRate = d.BreakdownRate,
            };
            foreach (var level in d.Levels)
            {
                s.Levels.Add(level.ToString());
            }

            if (setup.Scenario != null)
            {
                var sc = setup.Scenario;
                s.Scenario = new ScenarioSnapshot
                {
                    Id = sc.ScenarioId,
                    Name = sc.Name ?? "",
                    Deadline = sc.Deadline?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    LastGoalValues = new List<double>(sc.LastGoalValues),
                    Outcome = sc.Outcome.ToString(),
                };
            }

            return s;
        }

        /// <summary>The setup this snapshot holds; Career, Normal for a missing snapshot. Unknown names read as the default.</summary>
        public static GameSetup Restore(SetupSnapshot s)
        {
            if (s == null)
            {
                return GameSetup.CareerNormal;
            }

            var levels = new DifficultyLevel[DifficultyValues.Settings.Count];
            for (var i = 0; i < levels.Length; i++)
            {
                levels[i] = s.Levels != null && i < s.Levels.Count ? Parse(s.Levels[i], DifficultyLevel.Normal) : DifficultyLevel.Normal;
            }

            var difficulty = new DifficultyValues(Parse(s.Preset, DifficultyPreset.Normal), levels, s.StartingMoney, s.ConstructionPrices,
                s.VisitorDemand, new WeatherHarshness(s.WeatherPrecipitationFactor, s.WeatherTemperatureOffset, s.WeatherWindFactor), s.BreakdownRate);
            var mode = Parse(s.Mode, GameMode.Career);
            ScenarioState scenario = null;
            if (s.Scenario != null && !string.IsNullOrEmpty(s.Scenario.Id))
            {
                scenario = new ScenarioState(s.Scenario.Id)
                {
                    Name = s.Scenario.Name ?? "",
                    Deadline = DateTime.TryParseExact(s.Scenario.Deadline, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var deadline)
                        ? deadline
                        : (DateTime?)null,
                    Outcome = Parse(s.Scenario.Outcome, ScenarioOutcome.Running),
                };
                if (s.Scenario.LastGoalValues != null)
                {
                    scenario.LastGoalValues.AddRange(s.Scenario.LastGoalValues);
                }
            }

            if (mode == GameMode.Scenario && scenario == null)
            {
                mode = GameMode.Career; // a scenario save without its state cannot be judged: play on as Career
            }

            return new GameSetup(mode, difficulty, mode == GameMode.Scenario ? scenario : null);
        }

        private static T Parse<T>(string text, T fallback) where T : struct =>
            !string.IsNullOrEmpty(text) && Enum.TryParse(text, false, out T value) && Enum.IsDefined(typeof(T), value) ? value : fallback;
    }

    /// <summary>A scenario game's state in the save (game-play-new-game-setup design §4, §6).</summary>
    public sealed class ScenarioSnapshot
    {
        public string Id = "";

        public string Name = "";

        /// <summary>The deadline as yyyy-MM-dd; null when there is none (cleared by Keep playing).</summary>
        public string Deadline;

        public List<double> LastGoalValues = new List<double>();

        public string Outcome = nameof(ScenarioOutcome.Running);
    }
}
