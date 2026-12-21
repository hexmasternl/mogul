using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Mogul.Simulation.Achievements
{
    /// <summary>One achievement in the player profile: when it was unlocked (UTC; null while locked) and its best progress.</summary>
    public sealed class AchievementRecord
    {
        public DateTime? UnlockedUtc { get; set; }

        public long BestProgress { get; set; }

        public AchievementRecord Copy() => new AchievementRecord { UnlockedUtc = UnlockedUtc, BestProgress = BestProgress };
    }

    /// <summary>The content of <c>achievements.json</c>: per id (ordinal order, unknown ids included) an <see cref="AchievementRecord"/>.</summary>
    public sealed class AchievementProfileData
    {
        public SortedDictionary<string, AchievementRecord> Records { get; } = new SortedDictionary<string, AchievementRecord>(StringComparer.Ordinal);

        /// <summary>The record of <paramref name="id"/>, added (locked, no progress) when missing.</summary>
        public AchievementRecord For(string id)
        {
            if (!Records.TryGetValue(id, out var record))
            {
                record = new AchievementRecord();
                Records[id] = record;
            }

            return record;
        }
    }

    /// <summary>
    /// Reads and writes <c>achievements.json</c> (game-play-achievements design §5) in the player data folder, next to
    /// <c>settings.json</c>. Writes go to a temp file that then replaces the real one, so a crash never leaves a
    /// half-written profile. A missing, unreadable or malformed file reads as empty; a malformed one is first copied to
    /// <c>achievements.json.bad</c> so the next write does not silently lose it. Ids the catalogue does not know are kept.
    /// </summary>
    public sealed class AchievementStore
    {
        public const string FileName = "achievements.json";
        public const string BadSuffix = ".bad";

        /// <summary>The format written now; a newer file is read as far as it is understood.</summary>
        public const int FormatVersion = 1;

        public AchievementStore(string directory)
        {
            Directory = directory ?? throw new ArgumentNullException(nameof(directory));
        }

        public string Directory { get; }

        public string FilePath => Path.Combine(Directory, FileName);

        public string BadFilePath => FilePath + BadSuffix;

        /// <summary>Where problems are reported (a malformed file); the Unity log by default.</summary>
        public Action<string> Log { get; set; } = message => UnityEngine.Debug.LogWarning(message);

        /// <summary>The stored profile; empty when the file is missing, unreadable or malformed.</summary>
        public AchievementProfileData Load()
        {
            string text;
            try
            {
                if (!File.Exists(FilePath))
                {
                    return new AchievementProfileData();
                }

                text = File.ReadAllText(FilePath);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is System.Security.SecurityException)
            {
                Log?.Invoke($"Mogul: could not read {FilePath}: {e.Message}. Achievements start empty.");
                return new AchievementProfileData();
            }

            try
            {
                return Parse(text);
            }
            catch (Exception e) when (e is JsonException || e is FormatException || e is InvalidCastException || e is ArgumentException || e is OverflowException)
            {
                KeepBadCopy();
                Log?.Invoke($"Mogul: {FilePath} is damaged ({e.Message}); kept as {BadFilePath}. Achievements start empty.");
                return new AchievementProfileData();
            }
        }

        /// <summary>Writes the profile through a temp file that then replaces the real one.</summary>
        public void Save(AchievementProfileData data)
        {
            System.IO.Directory.CreateDirectory(Directory);
            var tempPath = FilePath + ".tmp";
            File.WriteAllText(tempPath, Serialize(data), new UTF8Encoding(false));
            if (File.Exists(FilePath))
            {
                File.Replace(tempPath, FilePath, null);
            }
            else
            {
                File.Move(tempPath, FilePath);
            }
        }

        /// <summary>The JSON text of a profile: the format version and, per id, the unlock date (ISO 8601 UTC or null) and best progress.</summary>
        public static string Serialize(AchievementProfileData data)
        {
            var records = new JObject();
            foreach (var pair in data.Records)
            {
                records[pair.Key] = new JObject
                {
                    ["unlockedUtc"] = pair.Value.UnlockedUtc.HasValue
                        ? new JValue(pair.Value.UnlockedUtc.Value.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture))
                        : JValue.CreateNull(),
                    ["bestProgress"] = pair.Value.BestProgress,
                };
            }

            var root = new JObject { ["formatVersion"] = FormatVersion, ["achievements"] = records };
            return root.ToString(Formatting.Indented);
        }

        /// <summary>Reads profile JSON; throws <see cref="JsonException"/> or <see cref="FormatException"/> on a malformed file.</summary>
        public static AchievementProfileData Parse(string text)
        {
            var token = JToken.Parse(text, new JsonLoadSettings { CommentHandling = CommentHandling.Ignore });
            if (!(token is JObject root))
            {
                throw new JsonException("The profile is not a JSON object.");
            }

            var data = new AchievementProfileData();
            var records = root["achievements"];
            if (records == null || records.Type == JTokenType.Null)
            {
                return data;
            }

            if (!(records is JObject list))
            {
                throw new JsonException("\"achievements\" is not an object.");
            }

            foreach (var property in list.Properties())
            {
                if (!(property.Value is JObject value))
                {
                    throw new JsonException($"The record of {property.Name} is not an object.");
                }

                var record = new AchievementRecord();
                var unlocked = value["unlockedUtc"];
                if (unlocked != null && unlocked.Type != JTokenType.Null)
                {
                    record.UnlockedUtc = unlocked.Type == JTokenType.Date
                        ? ((DateTime)unlocked).ToUniversalTime()
                        : DateTime.Parse((string)unlocked, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
                }

                var best = value["bestProgress"];
                record.BestProgress = best == null || best.Type == JTokenType.Null ? 0L : Math.Max(0L, (long)best);
                data.Records[property.Name] = record;
            }

            return data;
        }

        private void KeepBadCopy()
        {
            try
            {
                File.Copy(FilePath, BadFilePath, true);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Log?.Invoke($"Mogul: could not keep a copy of the damaged {FilePath}: {e.Message}");
            }
        }
    }
}
