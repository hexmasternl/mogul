using System.Collections.Generic;
using Mogul.Simulation.Lifts;

namespace Mogul.Simulation.Maintenance
{
    /// <summary>
    /// The maintenance state of one game (design §1): a condition record per built lift, kept in ascending lift id so
    /// every pass over the lifts (and every random draw) runs in a stable order.
    /// </summary>
    public sealed class MaintenanceState
    {
        private readonly List<LiftCondition> _conditions = new List<LiftCondition>();
        private readonly Dictionary<int, LiftCondition> _byId = new Dictionary<int, LiftCondition>();

        /// <summary>Daytime game seconds since the last game-minute tick (0–59).</summary>
        public long SecondsIntoMinute { get; internal set; }

        /// <summary>Every lift's condition, in ascending lift id.</summary>
        public IReadOnlyList<LiftCondition> Conditions => _conditions;

        /// <summary>The condition of lift <paramref name="liftId"/>; null for an unknown id.</summary>
        public LiftCondition Find(int liftId) => _byId.TryGetValue(liftId, out var c) ? c : null;

        /// <summary>
        /// Adds a 100% Running record for every lift in <paramref name="lifts"/> that has none yet (any lift kind, however
        /// it was added: a build, a scenario or a restored save). Cheap when nothing is new.
        /// </summary>
        public void Sync(LiftRegistry lifts)
        {
            var total = lifts.TowLifts.Count + lifts.ChairLifts.Count + lifts.DetachableLifts.Count;
            if (total == _conditions.Count)
            {
                return;
            }

            foreach (var l in lifts.TowLifts)
            {
                Add(l.Id, () => new MaintainedLift(l));
            }

            foreach (var l in lifts.ChairLifts)
            {
                Add(l.Id, () => new MaintainedLift(l));
            }

            foreach (var l in lifts.DetachableLifts)
            {
                Add(l.Id, () => new MaintainedLift(l));
            }
        }

        private void Add(int id, System.Func<MaintainedLift> make)
        {
            if (_byId.ContainsKey(id))
            {
                return;
            }

            var condition = new LiftCondition(make());
            _byId.Add(id, condition);
            var at = 0;
            while (at < _conditions.Count && _conditions[at].LiftId < id)
            {
                at++;
            }

            _conditions.Insert(at, condition);
        }
    }
}
