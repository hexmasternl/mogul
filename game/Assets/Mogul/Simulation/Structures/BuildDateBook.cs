using System.Collections.Generic;

namespace Mogul.Simulation.Structures
{
    /// <summary>
    /// The game time (calendar game seconds) each lift and building was built at (structure-details spec "Build date is
    /// recorded", game-play-structure-details design §2). A structure without an entry was built before build dates were
    /// recorded (an older save) and shows "Before records".
    /// </summary>
    public sealed class BuildDateBook
    {
        private readonly Dictionary<StructureRef, long> _dates = new Dictionary<StructureRef, long>();

        public int Count => _dates.Count;

        public void Record(StructureRef structure, long gameSeconds) => _dates[structure] = gameSeconds;

        /// <summary>The game seconds <paramref name="structure"/> was built at; null when not recorded.</summary>
        public long? Of(StructureRef structure) => _dates.TryGetValue(structure, out var s) ? s : (long?)null;

        public bool Remove(StructureRef structure) => _dates.Remove(structure);

        /// <summary>Every recorded date in a stable order (kind, then id), for saving.</summary>
        public List<KeyValuePair<StructureRef, long>> Sorted()
        {
            var all = new List<KeyValuePair<StructureRef, long>>(_dates);
            all.Sort((a, b) => a.Key.CompareTo(b.Key));
            return all;
        }

        public void Clear() => _dates.Clear();
    }
}
