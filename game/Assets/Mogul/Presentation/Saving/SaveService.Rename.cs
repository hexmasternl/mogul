using System;
using System.IO;
using Mogul.Simulation.Resort;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;

namespace Mogul.Presentation.Saving
{
    /// <summary>
    /// Renaming moves the save (game-save-game design §8): on <see cref="GameSession.ResortRenamed"/> the next save first
    /// moves <c>{old}.mgl</c> and <c>{old}.mgl.bak</c> to the new slug on the worker, then writes, so the header carries
    /// the new name straight away. When the move fails the old files stay, a Warning says so, and the save writes the
    /// new slug as a fresh file.
    /// </summary>
    public sealed partial class SaveService
    {
        private GameSession _renameSource;
        private string _pendingMoveFrom;
        private volatile string _moveError;

        private void AttachRename()
        {
            DetachRename();
            _renameSource = Session;
            if (_renameSource != null)
            {
                _renameSource.ResortRenamed += OnResortRenamed;
            }
        }

        private void DetachRename()
        {
            if (_renameSource != null)
            {
                _renameSource.ResortRenamed -= OnResortRenamed;
                _renameSource = null;
            }
        }

        private void OnResortRenamed(ResortRenamed renamed)
        {
            if (renamed.Previous.Slug != renamed.Current.Slug && _pendingMoveFrom == null)
            {
                _pendingMoveFrom = renamed.Previous.Slug; // a second rename before the save still moves the first file
            }

            Save(SaveReason.Rename);
        }

        private string TakePendingMove(string slug)
        {
            var from = _pendingMoveFrom;
            _pendingMoveFrom = null;
            return from == slug ? null : from;
        }

        /// <summary>Worker: moves the old slug's save and backup to <paramref name="to"/>; returns why it failed, or null.</summary>
        internal static string MoveSave(string directory, string from, string to)
        {
            if (string.IsNullOrEmpty(from))
            {
                return null;
            }

            var oldFile = SavePaths.FileFor(directory, from);
            if (!File.Exists(oldFile))
            {
                return null; // never saved under the old name: nothing to move
            }

            var newFile = SavePaths.FileFor(directory, to);
            var oldBackup = SavePaths.BackupFor(directory, from);
            var newBackup = SavePaths.BackupFor(directory, to);
            try
            {
                if (File.Exists(newFile))
                {
                    return "a save named " + Path.GetFileName(newFile) + " is already there";
                }

                File.Move(oldFile, newFile);
                if (File.Exists(oldBackup) && !File.Exists(newBackup))
                {
                    File.Move(oldBackup, newBackup);
                }

                return null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                if (!File.Exists(oldFile) && File.Exists(newFile))
                {
                    return null; // the save moved; only the backup stayed behind
                }

                return e.Message;
            }
        }

        private void ReportMoveError()
        {
            var error = _moveError;
            _moveError = null;
            if (error != null)
            {
                SaveHub.RaiseCompleted(new SaveResult(SaveReason.Rename, false, null, "the save could not be renamed: " + error));
            }
        }
    }
}
