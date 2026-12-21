using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Milestones;
using Newtonsoft.Json.Linq;

namespace Mogul.Simulation.Setup
{
    /// <summary>How a goal compares its value with its target.</summary>
    public enum GoalComparison
    {
        AtLeast,
        AtMost,
    }

    /// <summary>
    /// One scenario goal (game-scenarios "Goal metrics"): a milestone metric (or balance, reputation), a target and a
    /// comparison. Measured through <see cref="MilestoneMetrics"/>, the same way as milestones.
    /// </summary>
    public sealed class ScenarioGoal
    {
        public ScenarioGoal(MilestoneMetric metric, long target, GoalComparison comparison = GoalComparison.AtLeast,
            MilestoneLiftKind liftKind = MilestoneLiftKind.Any)
        {
            Metric = metric;
            Target = target;
            Comparison = comparison;
            LiftKind = liftKind;
        }

        public MilestoneMetric Metric { get; }

        public long Target { get; }

        public GoalComparison Comparison { get; }

        /// <summary>The lift kind of a <see cref="MilestoneMetric.HighestTopStation"/> goal.</summary>
        public MilestoneLiftKind LiftKind { get; }

        public long Measure(MilestoneContext context) => MilestoneMetrics.For(Metric, LiftKind).Measure(context);

        public bool IsMet(long value) => Comparison == GoalComparison.AtLeast ? value >= Target : value <= Target;

        /// <summary>The bar share: value / target for "at least" (0 to 1), met or not for "at most".</summary>
        public float Progress(long value)
        {
            if (Comparison == GoalComparison.AtMost)
            {
                return IsMet(value) ? 1f : 0f;
            }

            if (Target <= 0)
            {
                return IsMet(value) ? 1f : 0f;
            }

            return Math.Max(0f, MilestoneMetrics.Progress(value, Target));
        }

        /// <summary>"Daily visitors", "Balance", "Reputation", …</summary>
        public string Label => Metric switch
        {
            MilestoneMetric.DailyVisitors => "Daily visitors",
            MilestoneMetric.Lifts => "Lifts",
            MilestoneMetric.Slopes => "Slopes",
            MilestoneMetric.HighestTopStation => "Highest top station",
            MilestoneMetric.ResortValueStars => "Resort value stars",
            MilestoneMetric.Balance => "Balance",
            MilestoneMetric.Reputation => "Reputation",
            _ => Metric.ToString(),
        };

        /// <summary>"Balance at least Tl 0", "Daily visitors at least 5,000".</summary>
        public string Description => Label + (Comparison == GoalComparison.AtLeast ? " at least " : " at most ") + Format(Target);

        /// <summary>The progress text: "1,240 / 5,000", "−Tl 40,000 / Tl 0" (game-scenarios "Balance goal").</summary>
        public string ProgressText(long value) => Format(value) + " / " + Format(Target);

        /// <summary>A value of this goal's metric as text: Taler for the balance, metres for an altitude, a count otherwise.</summary>
        public string Format(long value)
        {
            var number = Math.Abs(value).ToString("#,0", CultureInfo.InvariantCulture);
            var sign = value < 0 ? "\u2212" : "";
            return Metric switch
            {
                MilestoneMetric.Balance => sign + "Tl " + number,
                MilestoneMetric.HighestTopStation => sign + number + " m",
                _ => sign + number,
            };
        }
    }

    /// <summary>
    /// One scenario of the catalogue (game-scenarios "Scenario catalogue"): id, name, description, map, difficulty,
    /// start state (the map's empty start, or a committed start save), goals and deadline.
    /// </summary>
    public sealed class ScenarioEntry
    {
        public string Id { get; set; } = "";

        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        /// <summary>The map catalogue id.</summary>
        public string MapId { get; set; } = "";

        /// <summary>The difficulty preset; Custom uses <see cref="Levels"/>.</summary>
        public DifficultyPreset Preset { get; set; } = DifficultyPreset.Normal;

        /// <summary>The five levels of a Custom difficulty (in <see cref="DifficultyValues.Settings"/> order); null otherwise.</summary>
        public IReadOnlyList<DifficultyLevel> Levels { get; set; }

        /// <summary>The Resources path of the start save (a <c>.bytes</c> copy of a normal save); null or empty for the map's empty start.</summary>
        public string StartSave { get; set; }

        public bool HasStartSave => !string.IsNullOrEmpty(StartSave);

        public List<ScenarioGoal> Goals { get; } = new List<ScenarioGoal>();

        /// <summary>The last day the goals can be met (the scenario is lost at the day change after it).</summary>
        public DateTime Deadline { get; set; }

        /// <summary>The scenario's difficulty values from the shipped table.</summary>
        public DifficultyValues Difficulty(DifficultyTable table = null)
        {
            table ??= DifficultyTable.Shipped;
            return Preset == DifficultyPreset.Custom && Levels != null
                ? table.Resolve(DifficultyPreset.Custom, Levels)
                : table.Preset(Preset == DifficultyPreset.Custom ? DifficultyPreset.Normal : Preset);
        }

        /// <summary>A new game's setup for this scenario: Scenario mode, its difficulty, a running state with its deadline.</summary>
        public GameSetup NewSetup(DifficultyTable table = null) =>
            new GameSetup(GameMode.Scenario, Difficulty(table), new ScenarioState(Id) { Name = Name, Deadline = Deadline });

        /// <summary>"Base map · Normal · until 30 April 2028" facts for a card.</summary>
        public string DeadlineText => Deadline.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// The scenario catalogue (game-play-new-game-setup design §4): <c>Content/Resources/Game/scenarios.json</c>, read
    /// once on first use like the difficulty table. Data in Simulation (not a Presentation asset) so the main menu, the
    /// game and the tests all read the same entries; a scenario is one entry plus, optionally, its start save.
    /// </summary>
    public sealed class ScenarioCatalogue
    {
        /// <summary>The Resources path of the catalogue.</summary>
        public const string Resource = "Game/scenarios";

        private static ScenarioCatalogue _shipped;

        public List<ScenarioEntry> Entries { get; } = new List<ScenarioEntry>();

        /// <summary>The shipped catalogue, loaded on first use.</summary>
        public static ScenarioCatalogue Shipped => _shipped ??= LoadShipped();

        /// <summary>The entry with <paramref name="id"/>, or null.</summary>
        public ScenarioEntry Find(string id)
        {
            foreach (var e in Entries)
            {
                if (string.Equals(e.Id, id, StringComparison.Ordinal))
                {
                    return e;
                }
            }

            return null;
        }

        /// <summary>
        /// Reads a catalogue from JSON. Unknown metrics or comparisons drop the goal (the check then reports a
        /// scenario without goals); a missing deadline reads as <see cref="DateTime.MinValue"/> and is reported.
        /// </summary>
        public static ScenarioCatalogue Parse(string json)
        {
            var root = JObject.Parse(json ?? throw new ArgumentNullException(nameof(json)));
            var catalogue = new ScenarioCatalogue();
            if (!(root["scenarios"] is JArray list))
            {
                return catalogue;
            }

            foreach (var token in list)
            {
                if (!(token is JObject o))
                {
                    continue;
                }

                var entry = new ScenarioEntry
                {
                    Id = (string)o["id"] ?? "",
                    Name = (string)o["name"] ?? "",
                    Description = (string)o["description"] ?? "",
                    MapId = (string)o["map"] ?? "",
                    StartSave = (string)o["startSave"],
                    Deadline = DateTime.TryParseExact((string)o["deadline"], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                        ? d
                        : DateTime.MinValue,
                };
                if (Enum.TryParse((string)o["difficulty"] ?? "Normal", true, out DifficultyPreset preset))
                {
                    entry.Preset = preset;
                }

                if (o["levels"] is JArray levels)
                {
                    var parsed = new List<DifficultyLevel>();
                    foreach (var l in levels)
                    {
                        parsed.Add(Enum.TryParse((string)l, true, out DifficultyLevel level) ? level : DifficultyLevel.Normal);
                    }

                    entry.Levels = parsed;
                }

                if (o["goals"] is JArray goals)
                {
                    foreach (var g in goals)
                    {
                        if (g is JObject go && Enum.TryParse((string)go["metric"] ?? "", true, out MilestoneMetric metric)
                            && Enum.IsDefined(typeof(MilestoneMetric), metric))
                        {
                            var atMost = go["atMost"];
                            var target = atMost ?? go["atLeast"];
                            if (target == null || (target.Type != JTokenType.Integer && target.Type != JTokenType.Float))
                            {
                                continue;
                            }

                            Enum.TryParse((string)go["liftKind"] ?? "Any", true, out MilestoneLiftKind kind);
                            entry.Goals.Add(new ScenarioGoal(metric, target.Value<long>(), atMost != null ? GoalComparison.AtMost : GoalComparison.AtLeast, kind));
                        }
                    }
                }

                catalogue.Entries.Add(entry);
            }

            return catalogue;
        }

        /// <summary>
        /// Every problem of <paramref name="catalogue"/> (game-scenarios "Catalogue check"), each naming the scenario: an
        /// empty or duplicate id, a missing name, a map id <paramref name="isKnownMap"/> does not know, no goals, no
        /// deadline, and the start save problem <paramref name="startSaveProblem"/> reports (missing, wrong map or
        /// checksum; null when fine). Empty when valid.
        /// </summary>
        public static IReadOnlyList<string> Check(ScenarioCatalogue catalogue, Func<string, bool> isKnownMap, Func<ScenarioEntry, string> startSaveProblem)
        {
            var problems = new List<string>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var e in catalogue.Entries)
            {
                var who = "Scenario '" + (string.IsNullOrEmpty(e.Id) ? e.Name : e.Id) + "'";
                if (string.IsNullOrEmpty(e.Id))
                {
                    problems.Add(who + " has no id.");
                }
                else if (!ids.Add(e.Id))
                {
                    problems.Add(who + ": the id is used by more than one scenario.");
                }

                if (string.IsNullOrEmpty(e.Name))
                {
                    problems.Add(who + " has no name.");
                }

                if (isKnownMap != null && !isKnownMap(e.MapId))
                {
                    problems.Add(who + ": map '" + e.MapId + "' is not in the map catalogue.");
                }

                if (e.Goals.Count == 0)
                {
                    problems.Add(who + " has no goals.");
                }

                if (e.Deadline == DateTime.MinValue)
                {
                    problems.Add(who + " has no deadline (yyyy-MM-dd).");
                }

                if (e.HasStartSave && startSaveProblem != null)
                {
                    var problem = startSaveProblem(e);
                    if (problem != null)
                    {
                        problems.Add(who + ": " + problem);
                    }
                }
            }

            return problems;
        }

        /// <summary>The start save's bytes from Resources, or null when it is missing.</summary>
        public static byte[] LoadStartSave(ScenarioEntry entry)
        {
            if (entry == null || !entry.HasStartSave)
            {
                return null;
            }

            var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>(entry.StartSave);
            return asset != null ? asset.bytes : null;
        }

        /// <summary>
        /// The problem of a start save's <paramref name="bytes"/> for <paramref name="entry"/>: missing, not a readable save,
        /// made on another map or another version of the map (<paramref name="mapChecksum"/>); null when it fits.
        /// </summary>
        public static string StartSaveProblem(ScenarioEntry entry, byte[] bytes, uint mapChecksum)
        {
            if (bytes == null)
            {
                return "the start save 'Resources/" + entry.StartSave + "' is missing.";
            }

            try
            {
                var (_, snapshot) = Saving.SaveFormat.Decode(bytes);
                if (snapshot.Map == null || !string.Equals(snapshot.Map.Id, entry.MapId, StringComparison.Ordinal))
                {
                    return "the start save is on map '" + snapshot.Map?.Id + "', not '" + entry.MapId + "'.";
                }

                if (snapshot.Map.HeightsCrc != mapChecksum)
                {
                    return "the start save was made on another version of map '" + entry.MapId + "' (checksum differs).";
                }

                return null;
            }
            catch (Saving.SaveFormatException e)
            {
                return "the start save cannot be read (" + e.Message + ").";
            }
        }

        private static ScenarioCatalogue LoadShipped()
        {
            var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>(Resource);
            if (asset == null)
            {
                throw new InvalidOperationException("The scenario catalogue is missing: Resources/" + Resource);
            }

            var catalogue = Parse(asset.text);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var problems = Check(catalogue, null, null);
            if (problems.Count > 0)
            {
                UnityEngine.Debug.LogError("The scenario catalogue has problems:\n" + string.Join("\n", problems));
            }
#endif
            return catalogue;
        }
    }
}
