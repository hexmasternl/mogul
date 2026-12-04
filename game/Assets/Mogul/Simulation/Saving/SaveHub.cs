using System;

namespace Mogul.Simulation.Saving
{
    public enum SaveReason
    {
        Manual,
        Autosave,
        LeaveToMenu,
        Quit,
        Rename,
    }

    /// <summary>The outcome of one save.</summary>
    public readonly struct SaveResult
    {
        public SaveResult(SaveReason reason, bool succeeded, string path, string error)
        {
            Reason = reason;
            Succeeded = succeeded;
            Path = path;
            Error = error;
        }

        public SaveReason Reason { get; }

        public bool Succeeded { get; }

        public string Path { get; }

        public string Error { get; }
    }

    /// <summary>Saving as the UI sees it: Presentation's save service implements it.</summary>
    public interface ISaveHandler
    {
        bool IsSaving { get; }

        /// <summary>Starts a save; <paramref name="done"/> runs on the main thread when it finished (or failed).</summary>
        void Save(SaveReason reason, Action<SaveResult> done = null);
    }

    /// <summary>
    /// The meeting point between the UI, which asks for saves and loads, and Presentation, which does them (the UI
    /// cannot see Presentation; game-save-game design §6–9), in the style of <see cref="Session.CurrentGame"/>.
    /// </summary>
    public static class SaveHub
    {
        /// <summary>The Game scene's save service; null outside a game.</summary>
        public static ISaveHandler Handler { get; set; }

        /// <summary>Raised on the main thread after every save, manual or automatic (the HUD shows the notification).</summary>
        public static event Action<SaveResult> Completed;

        /// <summary>The save the next Game scene should load (set by Continue); null for a new game.</summary>
        public static string PendingLoad { get; set; }

        /// <summary>Why the last load failed (shown by the main menu, then cleared); null when it did not.</summary>
        public static string LastLoadError { get; set; }

        /// <summary>True while a build tool shows an unconfirmed preview: the autosave waits (design §7).</summary>
        public static bool PreviewActive { get; set; }

        public static void RaiseCompleted(SaveResult result) => Completed?.Invoke(result);

        /// <summary>Raised when Continue could not load the save; the HUD goes back to the main menu, which shows <see cref="LastLoadError"/>.</summary>
        public static event Action<string> LoadFailed;

        public static void RaiseLoadFailed(string reason) => LoadFailed?.Invoke(reason);

        /// <summary>Clears every field and listener (play mode start, no domain reload).</summary>
        public static void Reset()
        {
            Handler = null;
            Completed = null;
            LoadFailed = null;
            PendingLoad = null;
            LastLoadError = null;
            PreviewActive = false;
        }
    }
}
