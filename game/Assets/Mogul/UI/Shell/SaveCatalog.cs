using System;
using System.Collections.Generic;

namespace Mogul.UI.Shell
{
    /// <summary>Answers whether any saved game exists and which resort slugs the saves use. The save system replaces <see cref="EmptySaveCatalog"/>.</summary>
    public interface ISaveCatalog
    {
        bool HasAnySave { get; }

        /// <summary>The slugs (file names without extension) of the saved resorts; a new or renamed resort avoids them.</summary>
        IReadOnlyCollection<string> Slugs { get; }
    }

    /// <summary>Used until saving exists: there are never any saves, so Continue stays disabled.</summary>
    public sealed class EmptySaveCatalog : ISaveCatalog
    {
        public bool HasAnySave => false;

        public IReadOnlyCollection<string> Slugs => Array.Empty<string>();
    }
}
