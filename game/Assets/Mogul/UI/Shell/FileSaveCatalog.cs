using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Simulation.Saving;

namespace Mogul.UI.Shell
{
    /// <summary>
    /// The saves in the save folder (game-save-game design §9): every <c>*.mgl</c> whose header reads, newest first.
    /// Only the header of each file is read (a few hundred bytes). Files that are not readable saves are skipped, so a
    /// stray or damaged file never hides the others. The folder is <see cref="SavePaths.Directory"/> unless given.
    /// </summary>
    public sealed class FileSaveCatalog : ISaveCatalog
    {
        private readonly string _directory;
        private List<SaveEntry> _entries = new List<SaveEntry>();

        public FileSaveCatalog(string directory = null)
        {
            _directory = directory;
            Refresh();
        }

        public string Directory => _directory ?? SavePaths.Directory;

        /// <summary>The readable saves, most recent first.</summary>
        public IReadOnlyList<SaveEntry> Entries => _entries;

        public bool HasAnySave => _entries.Count > 0;

        public IReadOnlyCollection<string> Slugs => _entries.Select(e => e.Slug).ToArray();

        public SaveEntry Latest => _entries.Count > 0 ? _entries[0] : null;

        public void Refresh()
        {
            var entries = new List<SaveEntry>();
            var directory = Directory;
            if (System.IO.Directory.Exists(directory))
            {
                foreach (var path in System.IO.Directory.GetFiles(directory))
                {
                    if (!string.Equals(Path.GetExtension(path), SavePaths.Extension, StringComparison.OrdinalIgnoreCase))
                    {
                        continue; // .mgl.bak, .mgl.tmp and anything else
                    }

                    var entry = Read(path);
                    if (entry != null)
                    {
                        entries.Add(entry);
                    }
                }
            }

            _entries = entries.OrderByDescending(e => e.SavedAtUtc).ThenBy(e => e.Slug, StringComparer.Ordinal).ToList();
        }

        /// <summary>The entry for one file, or null when its header does not read.</summary>
        public static SaveEntry Read(string path)
        {
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var header = SaveFormat.ReadHeader(stream);
                return new SaveEntry(path, Path.GetFileNameWithoutExtension(path), header.Name, header.SavedAt, header.FormatVersion, header.GameVersion);
            }
            catch (Exception e) when (e is SaveFormatException || e is IOException || e is UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
