using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Weather;
using Newtonsoft.Json.Linq;

namespace Mogul.Simulation.Setup
{
    /// <summary>
    /// The difficulty table (game-play-new-game-setup design §2): <c>Content/Resources/Game/difficulty.json</c> with the
    /// Easy, Normal and Hard numbers of the five difficulty values, read once on first use like the balance file. The
    /// numbers live here, not in code (game-difficulty "Five difficulty values"). In the editor and development builds a
    /// table that fails <see cref="Check"/> logs one error listing every problem.
    /// </summary>
    public sealed class DifficultyTable
    {
        /// <summary>The Resources path of the difficulty table.</summary>
        public const string Resource = "Game/difficulty";

        private static readonly string[] SettingKeys = { "startingMoney", "constructionPrices", "visitorDemand", "weatherHarshness", "breakdownRate" };
        private static readonly string[] LevelKeys = { "easy", "normal", "hard" };

        private static DifficultyTable _shipped;

        // [setting, level]; the weather row is unused here (see _weather).
        private readonly double[,] _factors = new double[SettingKeys.Length, LevelKeys.Length];
        private readonly WeatherHarshness[] _weather = new WeatherHarshness[LevelKeys.Length];
        private readonly bool[] _weatherKnown = new bool[LevelKeys.Length];

        private DifficultyTable()
        {
            for (var s = 0; s < SettingKeys.Length; s++)
            {
                for (var l = 0; l < LevelKeys.Length; l++)
                {
                    _factors[s, l] = double.NaN;
                }
            }
        }

        /// <summary>The shipped table, loaded on first use.</summary>
        public static DifficultyTable Shipped => _shipped ??= LoadShipped();

        /// <summary>The multiplier of a numeric setting (every setting but <see cref="DifficultySetting.WeatherHarshness"/>) at a level.</summary>
        public double Factor(DifficultySetting setting, DifficultyLevel level)
        {
            if (setting == DifficultySetting.WeatherHarshness)
            {
                throw new ArgumentException("Weather harshness is not a single factor; use Weather(level).", nameof(setting));
            }

            return _factors[(int)setting, (int)level];
        }

        /// <summary>The weather harshness of a level.</summary>
        public WeatherHarshness Weather(DifficultyLevel level) => _weather[(int)level];

        /// <summary>Easy, Normal or Hard: all five values at that level. Custom has no levels of its own; use <see cref="Resolve"/>.</summary>
        public DifficultyValues Preset(DifficultyPreset preset)
        {
            if (preset == DifficultyPreset.Custom)
            {
                throw new ArgumentException("Custom is resolved from its levels.", nameof(preset));
            }

            var level = (DifficultyLevel)(int)preset;
            return Resolve(preset, new[] { level, level, level, level, level });
        }

        /// <summary>The difficulty with <paramref name="levels"/> (in <see cref="DifficultyValues.Settings"/> order) under <paramref name="preset"/>.</summary>
        public DifficultyValues Resolve(DifficultyPreset preset, IReadOnlyList<DifficultyLevel> levels)
        {
            if (levels == null || levels.Count != SettingKeys.Length)
            {
                throw new ArgumentException($"A difficulty needs {SettingKeys.Length} levels.", nameof(levels));
            }

            return new DifficultyValues(preset, levels,
                Factor(DifficultySetting.StartingMoney, levels[(int)DifficultySetting.StartingMoney]),
                Factor(DifficultySetting.ConstructionPrices, levels[(int)DifficultySetting.ConstructionPrices]),
                Factor(DifficultySetting.VisitorDemand, levels[(int)DifficultySetting.VisitorDemand]),
                Weather(levels[(int)DifficultySetting.WeatherHarshness]),
                Factor(DifficultySetting.BreakdownRate, levels[(int)DifficultySetting.BreakdownRate]));
        }

        /// <summary>
        /// Reads a table from JSON. Missing or non-numeric entries are left unset and reported by <see cref="Check"/>;
        /// text that is not JSON throws <see cref="Newtonsoft.Json.JsonException"/>.
        /// </summary>
        public static DifficultyTable Parse(string json)
        {
            var root = JObject.Parse(json ?? throw new ArgumentNullException(nameof(json)));
            var table = new DifficultyTable();
            for (var s = 0; s < SettingKeys.Length; s++)
            {
                var row = root[SettingKeys[s]] as JObject;
                for (var l = 0; l < LevelKeys.Length; l++)
                {
                    var cell = row?[LevelKeys[l]];
                    if (s == (int)DifficultySetting.WeatherHarshness)
                    {
                        if (cell is JObject w && Number(w["precipitationFactor"], out var p) && Number(w["temperatureOffset"], out var t)
                            && Number(w["windFactor"], out var wind))
                        {
                            table._weather[l] = new WeatherHarshness((float)p, (float)t, (float)wind);
                            table._weatherKnown[l] = true;
                        }
                    }
                    else if (Number(cell, out var f))
                    {
                        table._factors[s, l] = f;
                    }
                }
            }

            return table;
        }

        /// <summary>
        /// Every problem of <paramref name="table"/>: a missing or invalid entry, a factor that is not above zero, and a
        /// Normal column that is not the identity (factors 1, offset 0), since Normal must change nothing. Empty when valid.
        /// </summary>
        public static IReadOnlyList<string> Check(DifficultyTable table)
        {
            var problems = new List<string>();
            for (var s = 0; s < SettingKeys.Length; s++)
            {
                for (var l = 0; l < LevelKeys.Length; l++)
                {
                    var where = SettingKeys[s] + "." + LevelKeys[l];
                    if (s == (int)DifficultySetting.WeatherHarshness)
                    {
                        if (!table._weatherKnown[l])
                        {
                            problems.Add(where + " is missing or not three numbers (precipitationFactor, temperatureOffset, windFactor).");
                            continue;
                        }

                        var w = table._weather[l];
                        if (!(w.PrecipitationFactor > 0f) || !(w.WindFactor > 0f) || float.IsNaN(w.TemperatureOffset) || float.IsInfinity(w.TemperatureOffset))
                        {
                            problems.Add(where + " needs factors above 0 and a finite temperature offset.");
                        }
                        else if (l == (int)DifficultyLevel.Normal && !w.IsNormal)
                        {
                            problems.Add(where + " must be the identity (× 1, 0 °C, × 1): Normal changes nothing.");
                        }

                        continue;
                    }

                    var f = table._factors[s, l];
                    if (double.IsNaN(f))
                    {
                        problems.Add(where + " is missing or not a number.");
                    }
                    else if (!(f > 0.0) || double.IsInfinity(f))
                    {
                        problems.Add(where + " must be a factor above 0, not " + f.ToString(CultureInfo.InvariantCulture) + ".");
                    }
                    else if (l == (int)DifficultyLevel.Normal && f != 1.0)
                    {
                        problems.Add(where + " must be 1: Normal changes nothing.");
                    }
                }
            }

            return problems;
        }

        /// <summary>Parses <paramref name="json"/> as the shipped table is parsed: in the editor and development builds its problems are logged as one error.</summary>
        public static DifficultyTable FromText(string json)
        {
            var table = Parse(json);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var problems = Check(table);
            if (problems.Count > 0)
            {
                UnityEngine.Debug.LogError("The difficulty table has problems:\n" + string.Join("\n", problems));
            }
#endif
            return table;
        }

        private static bool Number(JToken token, out double value)
        {
            value = double.NaN;
            if (token == null || (token.Type != JTokenType.Float && token.Type != JTokenType.Integer))
            {
                return false;
            }

            value = token.Value<double>();
            return true;
        }

        private static DifficultyTable LoadShipped()
        {
            var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>(Resource);
            if (asset == null)
            {
                throw new InvalidOperationException("The difficulty table is missing: Resources/" + Resource);
            }

            return FromText(asset.text);
        }
    }
}
