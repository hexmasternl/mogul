namespace Mogul.UI.Shell
{
    /// <summary>Answers whether any saved game exists. The save system replaces <see cref="EmptySaveCatalog"/>.</summary>
    public interface ISaveCatalog
    {
        bool HasAnySave { get; }
    }

    /// <summary>Used until saving exists: there are never any saves, so Continue stays disabled.</summary>
    public sealed class EmptySaveCatalog : ISaveCatalog
    {
        public bool HasAnySave => false;
    }
}
