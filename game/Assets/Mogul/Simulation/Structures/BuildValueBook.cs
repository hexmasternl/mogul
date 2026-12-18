using System.Collections.Generic;

namespace Mogul.Simulation.Structures
{
    /// <summary>
    /// What each lift, building and parking lot was built for, without tree and rock clearing (structure-demolition "Build
    /// value is recorded", game-play-demolish-move-structures design §2). A structure without an entry (an older save, or a
    /// structure added without a price) uses today's price-list price of the same design, line or size
    /// (<see cref="Mogul.Simulation.Session.GameSession.BuildValueOf"/>). Moving a building does not change it.
    /// </summary>
    public sealed class BuildValueBook
    {
        private readonly Dictionary<StructureRef, long> _values = new Dictionary<StructureRef, long>();

        public int Count => _values.Count;

        public void Record(StructureRef structure, long taler) => _values[structure] = taler;

        /// <summary>The recorded build value of <paramref name="structure"/>; null when not recorded.</summary>
        public long? Of(StructureRef structure) => _values.TryGetValue(structure, out var v) ? v : (long?)null;

        public bool Remove(StructureRef structure) => _values.Remove(structure);

        /// <summary>Every recorded value in a stable order (kind, then id), for saving.</summary>
        public List<KeyValuePair<StructureRef, long>> Sorted()
        {
            var all = new List<KeyValuePair<StructureRef, long>>(_values);
            all.Sort((a, b) => a.Key.CompareTo(b.Key));
            return all;
        }

        public void Clear() => _values.Clear();
    }
}
