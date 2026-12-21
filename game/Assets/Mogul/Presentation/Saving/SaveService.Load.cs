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

        /// <summary>Reads and checks one file: format, checksum, version and map. False with the player-facing reason.</summary>
        public bool TryRead(string path, out SaveSnapshot snapshot, out string error)
        {
            snapshot = null;
            try
            {
                var (_, decoded) = SaveFormat.Decode(File.ReadAllBytes(path));
                var map = MapReference();
                if (decoded.Map == null || !Mogul.Presentation.Terrain.MapCatalogue.SameId(decoded.Map.Id, map.Id) || decoded.Map.HeightsCrc != map.HeightsCrc)
                {
                    error = "it was made for a different map";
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
