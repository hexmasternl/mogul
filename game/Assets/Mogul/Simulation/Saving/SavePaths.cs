using System;
using System.IO;

namespace Mogul.Simulation.Saving
{
    public enum SavePlatform
    {
        Windows,
        MacOS,
        Linux,
    }

    /// <summary>
    /// Where saves go (game-save-game design §5): the platform's per-user application-data folder, then
    /// <c>Mogul/SaveGames</c>. Windows: %APPDATA%; macOS: ~/Library/Application Support; Linux: $XDG_DATA_HOME or
    /// ~/.local/share. <see cref="Override"/> redirects it (tests, the editor). Pure: the platform and the environment
    /// are passed in, so every rule is testable on any machine.
    /// </summary>
    public static class SavePaths
    {
        public const string Folder = "Mogul";
        public const string SubFolder = "SaveGames";
        public const string Extension = ".mgl";
        public const string BackupExtension = ".mgl.bak";
        public const string TempExtension = ".mgl.tmp";

        /// <summary>When set, <see cref="Directory"/> is this folder (tests and the editor).</summary>
        public static string Override { get; set; }

        /// <summary>The saves folder for this machine.</summary>
        public static string Directory => Override ?? DirectoryFor(Current, Environment.GetEnvironmentVariable,
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

        public static SavePlatform Current
        {
            get
            {
                switch (Environment.OSVersion.Platform)
                {
                    case PlatformID.Win32NT:
                    case PlatformID.Win32Windows:
                        return SavePlatform.Windows;
                    case PlatformID.MacOSX:
                        return SavePlatform.MacOS;
                    default:
                        // Mono reports macOS as Unix; its home has a Library folder.
                        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                        return System.IO.Directory.Exists(Path.Combine(home, "Library", "Application Support"))
                            ? SavePlatform.MacOS
                            : SavePlatform.Linux;
                }
            }
        }

        /// <summary>The saves folder on <paramref name="platform"/>, given the environment and the user's folders.</summary>
        public static string DirectoryFor(SavePlatform platform, Func<string, string> environment, string applicationData, string home)
        {
            string root;
            switch (platform)
            {
                case SavePlatform.Windows:
                    root = !string.IsNullOrEmpty(applicationData) ? applicationData : Path.Combine(home, "AppData", "Roaming");
                    break;
                case SavePlatform.MacOS:
                    root = Path.Combine(home, "Library", "Application Support");
                    break;
                default:
                    var xdg = environment("XDG_DATA_HOME");
                    root = !string.IsNullOrEmpty(xdg) && Path.IsPathRooted(xdg) ? xdg : Path.Combine(home, ".local", "share");
                    break;
            }

            return Path.Combine(root, Folder, SubFolder);
        }

        public static string FileFor(string directory, string slug) => Path.Combine(directory, slug + Extension);

        public static string BackupFor(string directory, string slug) => Path.Combine(directory, slug + BackupExtension);

        public static string TempFor(string directory, string slug) => Path.Combine(directory, slug + TempExtension);
    }
}
