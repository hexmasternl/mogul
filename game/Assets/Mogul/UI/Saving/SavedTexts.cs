using System.IO;

namespace Mogul.UI.Saving
{
    /// <summary>The player-facing texts of saving and loading (game-save-game specs).</summary>
    public static class SavedTexts
    {
        public const string SavedTitle = "Game saved";
        public const string FailedTitle = "Saving failed";
        public const string Saving = "Saving…";
        public const string QuitWithoutSavingTitle = "Quit without saving?";
        public const string LoadFailedTitle = "This save could not be loaded";
        public const string SaveEntry = "Save";

        public static string Saved(string path) =>
            string.IsNullOrEmpty(path) ? "Your resort is saved." : "Your resort is saved as " + Path.GetFileName(path) + ".";

        public static string Failed(string reason) =>
            "Saving failed: " + (string.IsNullOrEmpty(reason) ? "unknown error" : reason) + ". Play goes on; try again later.";

        public static string QuitWithoutSaving(string reason) =>
            "The game could not be saved (" + (string.IsNullOrEmpty(reason) ? "unknown error" : reason) + "). Quit anyway and lose the progress since the last save?";
    }
}
