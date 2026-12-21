using System;
using System.Collections.Generic;
using Mogul.Simulation.Weather;

namespace Mogul.Simulation.Setup
{
    /// <summary>The three levels of every difficulty value (game-difficulty "Five difficulty values").</summary>
    public enum DifficultyLevel
    {
        Easy,
        Normal,
        Hard,
    }

    /// <summary>The difficulty choice on the New game screen: a preset that sets all five values, or a Custom mix.</summary>
    public enum DifficultyPreset
    {
        Easy,
        Normal,
        Hard,
        Custom,
    }

    /// <summary>The five difficulty values (game-difficulty "Five difficulty values"), in the order the UI lists them.</summary>
    public enum DifficultySetting
    {
        StartingMoney,
        ConstructionPrices,
        VisitorDemand,
        WeatherHarshness,
        BreakdownRate,
    }

    /// <summary>
    /// A game's difficulty (game-play-new-game-setup design §2): the chosen preset, the level of each of the five values
    /// and the numbers those levels resolved to when the game started. The save keeps both, so tuning the difficulty
    /// table later doesn't change running games. Fixed for the whole game (game-difficulty "Difficulty is fixed for the
    /// game"); an immutable value.
    /// </summary>
    public sealed class DifficultyValues
    {
        /// <summary>The five settings in display order.</summary>
        public static readonly IReadOnlyList<DifficultySetting> Settings = (DifficultySetting[])Enum.GetValues(typeof(DifficultySetting));

        private readonly DifficultyLevel[] _levels;

        public DifficultyValues(DifficultyPreset preset, IReadOnlyList<DifficultyLevel> levels, double startingMoney, double constructionPrices,
            double visitorDemand, WeatherHarshness weather, double breakdownRate)
        {
            if (levels == null || levels.Count != Settings.Count)
            {
                throw new ArgumentException($"A difficulty needs {Settings.Count} levels.", nameof(levels));
            }

            Preset = preset;
            _levels = new DifficultyLevel[levels.Count];
            for (var i = 0; i < levels.Count; i++)
            {
                _levels[i] = levels[i];
            }

            StartingMoney = startingMoney;
            ConstructionPrices = constructionPrices;
            VisitorDemand = visitorDemand;
            Weather = weather;
            BreakdownRate = breakdownRate;
        }

        /// <summary>The preset the player chose (Custom for a mix, even one that matches a preset).</summary>
        public DifficultyPreset Preset { get; }

        /// <summary>The multiplier on the balance file's starting balance.</summary>
        public double StartingMoney { get; }

        /// <summary>The multiplier on every construction price.</summary>
        public double ConstructionPrices { get; }

        /// <summary>The multiplier on the stay guests and day visitors generated each day.</summary>
        public double VisitorDemand { get; }

        /// <summary>The weather on top of the map's climate preset.</summary>
        public WeatherHarshness Weather { get; }

        /// <summary>The multiplier on every lift's random breakdown chance.</summary>
        public double BreakdownRate { get; }

        /// <summary>The level of <paramref name="setting"/>.</summary>
        public DifficultyLevel LevelOf(DifficultySetting setting) => _levels[(int)setting];

        /// <summary>The five levels in <see cref="Settings"/> order.</summary>
        public IReadOnlyList<DifficultyLevel> Levels => _levels;

        /// <summary>Whether every number is the identity: the game plays exactly as one without difficulty.</summary>
        public bool IsIdentity => StartingMoney == 1.0 && ConstructionPrices == 1.0 && VisitorDemand == 1.0 && Weather.IsNormal && BreakdownRate == 1.0;

        /// <summary>
        /// Normal difficulty: every level Normal and every number the identity (game-difficulty "Normal changes nothing").
        /// The identity numbers are the rule itself, not a tuning value; the difficulty table's check requires its Normal
        /// column to equal them.
        /// </summary>
        public static DifficultyValues Normal { get; } = new DifficultyValues(DifficultyPreset.Normal,
            new[] { DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Normal, DifficultyLevel.Normal },
            1.0, 1.0, 1.0, WeatherHarshness.Normal, 1.0);

        /// <summary>Easy, Normal or Hard from the shipped difficulty table.</summary>
        public static DifficultyValues FromPreset(DifficultyPreset preset) => DifficultyTable.Shipped.Preset(preset);

        /// <summary>A Custom difficulty with these five levels (in <see cref="Settings"/> order), from the shipped difficulty table.</summary>
        public static DifficultyValues Custom(IReadOnlyList<DifficultyLevel> levels) => DifficultyTable.Shipped.Resolve(DifficultyPreset.Custom, levels);

        public override string ToString() =>
            $"{Preset}: money {LevelOf(DifficultySetting.StartingMoney)} × {StartingMoney}, prices {LevelOf(DifficultySetting.ConstructionPrices)} × {ConstructionPrices}, " +
            $"demand {LevelOf(DifficultySetting.VisitorDemand)} × {VisitorDemand}, weather {LevelOf(DifficultySetting.WeatherHarshness)} ({Weather}), " +
            $"breakdowns {LevelOf(DifficultySetting.BreakdownRate)} × {BreakdownRate}";
    }
}
