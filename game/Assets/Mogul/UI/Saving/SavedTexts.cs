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
        public const string LeaveWithoutSavingTitle = "Leave without saving?";
        public const string LeaveAnyway = "Leave";
        public const string Stay = "Stay";
        public const string Quit = "Quit";
        public const string Cancel = "Cancel";
        public const string Ok = "OK";

        /// <summary>The Home button's confirmation (game-ui-hud-updates design §4).</summary>
        public const string HomeTitle = "Return to the main menu?";
        public const string HomeText = "Your resort will be saved.";
        public const string MainMenu = "Main menu";

        public static string Saved(string path) =>
            string.IsNullOrEmpty(path) ? "Your resort is saved." : "Your resort is saved as " + Path.GetFileName(path) + ".";

        public static string Failed(string reason) =>
            "Saving failed: " + (string.IsNullOrEmpty(reason) ? "unknown error" : reason) + ". Play goes on; try again later.";

        public static string LeaveWithoutSaving(string reason) =>
            "The game could not be saved (" + (string.IsNullOrEmpty(reason) ? "unknown error" : reason) + "). Leave anyway and lose the progress since the last save?";

        /// <summary>The reason a save could not be loaded, as a sentence.</summary>
        public static string LoadFailed(string reason)
        {
            if (string.IsNullOrEmpty(reason))
            {
                return "The save could not be read. The files were not changed.";
            }

            var sentence = char.ToUpperInvariant(reason[0]) + reason.Substring(1);
            return (sentence.EndsWith(".") ? sentence : sentence + ".") + " The files were not changed.";
        }

        public static string QuitWithoutSaving(string reason) =>
            "The game could not be saved (" + (string.IsNullOrEmpty(reason) ? "unknown error" : reason) + "). Quit anyway and lose the progress since the last save?";
    }
}
