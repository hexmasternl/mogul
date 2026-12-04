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

        /// <summary>The named random stream <see cref="BreakdownStreamName"/>.</summary>
        public const string BreakdownStreamName = "lift-breakdowns";

        /// <summary>The fixed seed of a new game's breakdown stream (the game has no game-wide seed yet).</summary>
        public const uint BreakdownSeed = 0x6C696674; // "lift"

        /// <summary>The "lift-breakdowns" stream: one draw per running, non-Critical lift per game minute.</summary>
        internal Unity.Mathematics.Random BreakdownStream = new Unity.Mathematics.Random(BreakdownSeed);

        /// <summary>The breakdown stream's state, as saved in <c>RandomSnapshot.Streams</c>.</summary>
        public uint BreakdownStreamState
        {
            get => BreakdownStream.state;
            set => BreakdownStream.state = value != 0 ? value : BreakdownSeed;
        }

        /// <summary>The "Lifts need maintenance" warning was raised and is not raised again until reset.</summary>
        public bool NoMechanicsWarned { get; internal set; }

        /// <summary>Mechanics employed in the whole resort.</summary>
        public int MechanicCount => 0;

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
