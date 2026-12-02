using System.IO;
using System.Text;

namespace Mogul.UI.Settings
{
    /// <summary>
    /// Reads and writes <c>settings.json</c> in a directory (normally <c>Application.persistentDataPath</c>;
    /// tests pass a temp directory). Writes go to a temp file first and then replace the real file,
    /// so a crash never leaves a half-written settings file.
    /// </summary>
    public sealed class SettingsStore
    {
        public const string FileName = "settings.json";

        public SettingsStore(string directory)
        {
            Directory = directory;
        }

        public string Directory { get; }
        public string FilePath => Path.Combine(Directory, FileName);

        public GameSettings Load()
        {
            try
            {
                return File.Exists(FilePath)
                    ? GameSettingsJson.Parse(File.ReadAllText(FilePath))
                    : GameSettings.Default;
            }
            catch (IOException)
            {
                return GameSettings.Default;
            }
            catch (System.UnauthorizedAccessException)
            {
                return GameSettings.Default;
            }
        }

        public void Save(GameSettings settings)
        {
            System.IO.Directory.CreateDirectory(Directory);
            var tempPath = FilePath + ".tmp";
            File.WriteAllText(tempPath, GameSettingsJson.Serialize(settings), new UTF8Encoding(false));

            if (File.Exists(FilePath))
            {
                File.Replace(tempPath, FilePath, null);
            }
            else
            {
                File.Move(tempPath, FilePath);
            }
        }
    }
}
