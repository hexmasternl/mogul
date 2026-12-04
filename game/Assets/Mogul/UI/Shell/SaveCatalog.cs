using System;
using System.Collections.Generic;

namespace Mogul.UI.Shell
{
    /// <summary>The saved resorts as the main menu sees them (headers only).</summary>
    public interface ISaveCatalog
    {
        bool HasAnySave { get; }

        /// <summary>The slugs (file names without extension) of the saved resorts; a new or renamed resort avoids them.</summary>
        IReadOnlyCollection<string> Slugs { get; }

        /// <summary>The save Continue loads: the one saved most recently; null when there is none.</summary>
        SaveEntry Latest => null;

        /// <summary>Reads the save folder again (the main menu calls it each time it is shown).</summary>
        void Refresh()
        {
        }
    }

    /// <summary>One save in the catalog, read from its header.</summary>
    public sealed class SaveEntry
    {
        public SaveEntry(string path, string slug, string name, DateTime savedAtUtc, int formatVersion, string gameVersion)
        {
            Path = path;
            Slug = slug;
            Name = name;
            SavedAtUtc = savedAtUtc;
            FormatVersion = formatVersion;
            GameVersion = gameVersion;
        }

        public string Path { get; }

        public string Slug { get; }

        public string Name { get; }

        public DateTime SavedAtUtc { get; }

        public int FormatVersion { get; }

        public string GameVersion { get; }
    }

    /// <summary>No saves at all (tests, and the state before saving existed): Continue stays disabled.</summary>
    public sealed class EmptySaveCatalog : ISaveCatalog
    {
        public bool HasAnySave => false;

        public IReadOnlyCollection<string> Slugs => Array.Empty<string>();
    }
}
