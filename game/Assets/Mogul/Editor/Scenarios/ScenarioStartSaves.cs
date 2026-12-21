using System;
using System.Globalization;
using System.IO;
using Mogul.Editor.Balance;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Scenarios
{
    /// <summary>
    /// Builds the start saves of the shipped scenarios (game-play-new-game-setup 4.6) in the game itself: a new game on
    /// the base map, the reference starter resort built through the player's build commands, then the scenario's state
    /// (a balance in the red, a poor reputation), written with the normal save writer to
    /// <c>Content/Scenarios/Resources/Scenarios/</c>. <b>Mogul ▸ Scenarios ▸ Rebuild start saves</b> runs it; rerun it
    /// after the base map is regenerated (the scenario catalogue test fails on a checksum mismatch).
    /// </summary>
    public static class ScenarioStartSaves
    {
        public const string Folder = "Assets/Mogul/Content/Scenarios/Resources/Scenarios";

        public const string RescueId = "rescue-a-failing-resort";

        /// <summary>The rescue resort's balance: deep in the red.</summary>
        public const long RescueBalanceTaler = -40_000;

        /// <summary>The rescue resort's reputation: well below the goal of 50.</summary>
        public const double RescueReputation = 32;

        public static string RescuePath => Folder + "/" + RescueId + ".bytes";

        [MenuItem("Mogul/Scenarios/Rebuild start saves")]
        public static void RebuildAll()
        {
            WriteRescue();
            AssetDatabase.Refresh();
            Debug.Log("[Scenarios] Rebuilt the start saves in " + Folder);
        }

        /// <summary>The rescue resort as a session: built, opened, in debt and with a poor reputation.</summary>
        public static GameSession BuildRescue()
        {
            var session = StarterResortBuilder.NewGame();
            StarterResortBuilder.Build(session, StarterResort.Reference);
            session.SetOpenToPublic(true);
            session.SetResort(new ResortIdentity("Failing Peaks", "failing-peaks"));
            session.Ledger.Set(RescueBalanceTaler);
            session.ResortValue.Reputation.Restore(RescueReputation, Array.Empty<double>());
            session.ResortValue.MarkResortChanged();
            return session;
        }

        /// <summary>The save bytes of <paramref name="session"/> on the base map (map id and heights checksum in the snapshot).</summary>
        public static byte[] Encode(GameSession session)
        {
            var map = AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(StarterResortBuilder.MapPath)
                      ?? throw new InvalidOperationException("No base map at " + StarterResortBuilder.MapPath);
            var snapshot = session.Capture();
            snapshot.Map = new MapRef { Id = MapCatalogue.BaseId, HeightsCrc = Crc32.Compute(map.Heights.bytes) };
            snapshot.Snow = new SnowSnapshot();
            var header = new SaveHeader
            {
                Name = session.Resort.Name,
                Slug = session.Resort.Slug,
                GameVersion = Application.version,
                SavedAtUtc = "2026-12-21T00:00:00.000Z", // fixed: rebuilding an unchanged resort gives the same file
                GameTime = session.Clock.SimulatedSeconds,
                MapId = MapCatalogue.BaseId,
                Mode = session.Mode.ToString(),
                ScenarioName = "",
            };
            return SaveFormat.Encode(header, snapshot);
        }

        public static void WriteRescue()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(RescuePath, Encode(BuildRescue()));
        }

        /// <summary>The CRC of the shipped base map's heights (what a start save on it must carry).</summary>
        public static uint BaseMapChecksum()
        {
            var map = AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(StarterResortBuilder.MapPath);
            return Crc32.Compute(map.Heights.bytes);
        }
    }
}
