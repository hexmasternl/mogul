using System;
using System.IO;
using Mogul.Presentation.Weather;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Viewing;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Saving
{
    /// <summary>
    /// Continue (game-save-game design §9): when the main menu asked for a save (<see cref="SaveHub.PendingLoad"/>),
    /// the fresh session is restored from it before the first frame, so the presenters draw the loaded world from the
    /// restore events; then the snow and the camera view are put back. The main file is read first and the backup
    /// when the main one cannot be used. When neither can, <see cref="SaveHub.LastLoadError"/> says why and
    /// <see cref="SaveHub.RaiseLoadFailed"/> sends the player back to the main menu. The files are never changed.
    /// </summary>
    public sealed partial class SaveService
    {
        /// <summary>The file the running game was loaded from; null for a new game.</summary>
        public string LoadedFrom { get; private set; }

        /// <summary>True when Continue failed: the scene is on its way back to the main menu and must not save.</summary>
        public bool LoadFailed { get; private set; }

        private void LoadPending()
        {
            var path = SaveHub.PendingLoad;
            if (string.IsNullOrEmpty(path))
            {
                LoadScenarioStart();
                return;
            }

            SaveHub.PendingLoad = null;
            var session = Session;
            if (session == null)
            {
                FailLoad("the game world is not ready");
                return;
            }

            var directory = Path.GetDirectoryName(path);
            var slug = Path.GetFileNameWithoutExtension(path);
            var backup = SavePaths.BackupFor(directory, slug);
            if (!TryRead(path, out var snapshot, out var error))
            {
                if (!File.Exists(backup) || !TryRead(backup, out snapshot, out _))
                {
                    FailLoad(error);
                    return;
                }

                Debug.LogWarning($"[Save] {Path.GetFileName(path)} could not be used ({error}); loaded the backup instead.");
                path = backup;
            }

            try
            {
                session.RestoreFrom(snapshot);
            }
            catch (Exception e)
            {
                FailLoad("the save is damaged (" + e.Message + ")");
                return;
            }

            ApplyPresentation(snapshot);
            LoadedFrom = path;
            Debug.Log($"[Save] Loaded {session.Resort.Name} from {path}");
        }

        /// <summary>
        /// A new scenario game with a prebuilt start (game-play-new-game-setup design §4): the start save is decoded and
        /// restored through the normal load path, then the player's setup (mode, difficulty, fresh scenario state) and
        /// resort identity (already given to the new session by the Game scene) replace the save's. The start save keeps
        /// its own balance. A start save on another map version is refused like any save, back to the main menu.
        /// </summary>
        private void LoadScenarioStart()
        {
            var session = Session;
            var setup = session?.Setup;
            var entry = session?.ScenarioEntry;
            if (setup?.Scenario == null || entry == null || !entry.HasStartSave || session.Clock.Steps > 0)
            {
                return;
            }

            var bytes = Mogul.Simulation.Setup.ScenarioCatalogue.LoadStartSave(entry);
            var problem = Mogul.Simulation.Setup.ScenarioCatalogue.StartSaveProblem(entry, bytes, MapReference().HeightsCrc);
            if (problem != null)
            {
                FailLoad("the scenario cannot start: " + problem);
                return;
            }

            var identity = session.Resort;
            var weatherSeed = session.Weather.Seed;
            try
            {
                var (_, snapshot) = SaveFormat.Decode(bytes);
                session.RestoreFrom(snapshot);
                session.UseScenarioStart(setup);
                session.SetResort(identity); // the player's resort name, not the start save's
                session.UseWeatherSeed(weatherSeed); // this game's own weather, like any new game
                ApplyPresentation(snapshot);
            }
            catch (Exception e)
            {
                FailLoad("the scenario's start save is damaged (" + e.Message + ")");
                return;
            }

            Debug.Log($"[Save] Started scenario {entry.Id} as {session.Resort.Name}");
        }

        /// <summary>Why a save whose map id is not in the map catalogue is refused (spec continue-game "Unknown map").</summary>
        public const string MapNotAvailable = "this save's map is not available";

        /// <summary>Why a save made on another version of its map is refused (spec continue-game "Map changed").</summary>
        public const string DifferentMap = "it was made for a different map";

        /// <summary>
        /// The map id in the header of the save at <paramref name="path"/>, or of its backup when the main file's header
        /// does not read (game-play-map-selection design §6: only the header is read); null when neither reads.
        /// </summary>
        public static string MapIdOf(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            var backup = SavePaths.BackupFor(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path));
            foreach (var file in new[] { path, backup })
            {
                try
                {
                    using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    return SaveFormat.ReadHeader(stream).MapId ?? "";
                }
                catch (Exception e) when (e is SaveFormatException || e is IOException || e is UnauthorizedAccessException)
                {
                    // try the backup; the load itself reports why the file cannot be used
                }
            }

            return null;
        }

        /// <summary>Reads and checks one file: format, checksum, version and map. False with the player-facing reason.</summary>
        public bool TryRead(string path, out SaveSnapshot snapshot, out string error)
        {
            snapshot = null;
            try
            {
                var (_, decoded) = SaveFormat.Decode(File.ReadAllBytes(path));
                var map = MapReference();
                var catalogue = _runner != null && _runner.Loader != null ? _runner.Loader.Catalogue : null;
                if (decoded.Map != null && catalogue != null && catalogue.Find(decoded.Map.Id) == null)
                {
                    error = MapNotAvailable;
                    return false;
                }

                if (decoded.Map == null || !Mogul.Presentation.Terrain.MapCatalogue.SameId(decoded.Map.Id, map.Id) || decoded.Map.HeightsCrc != map.HeightsCrc)
                {
                    error = DifferentMap;
                    return false;
                }

                snapshot = decoded;
                error = null;
                return true;
            }
            catch (SaveFormatException e)
            {
                error = e.Issue == SaveReadIssue.NewerVersion ? e.Message : "the file is damaged (" + e.Message + ")";
                return false;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                error = "the file could not be read (" + e.Message + ")";
                return false;
            }
        }

        private void ApplyPresentation(SaveSnapshot snapshot)
        {
            var snow = SnowPresenter.Current;
            if (snow != null && snow.Accumulator != null && snapshot.Snow != null)
            {
                snow.Accumulator.Restore(snapshot.Snow.NewSnowCm);
                SnowGlobals.SetNewSnow(snow.Accumulator.NewSnowCm);
            }

            if (_rig != null && snapshot.View != null && snapshot.View.HasView)
            {
                var v = snapshot.View;
                _rig.SetView(new CameraView(new float2(v.Focus.X, v.Focus.Y), v.Heading, v.Pitch, v.Distance));
            }
        }

        private void FailLoad(string reason)
        {
            LoadFailed = true; // this scene holds no real game now: never save it over the files
            Debug.LogWarning("[Save] The save could not be loaded: " + reason);
            SaveHub.LastLoadError = reason;
            SaveHub.RaiseLoadFailed(reason);
        }
    }
}
