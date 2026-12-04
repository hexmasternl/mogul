using System.Collections.Generic;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;

namespace Mogul.Simulation.Lifts
{
    /// <summary>
    /// The built lifts in build order (design §5). Owned by the game session; it is also the occupancy the line
    /// solver checks new lines against.
    /// </summary>
    public sealed class LiftRegistry : ILiftOccupancy
    {
        private readonly List<TowLift> _towLifts = new List<TowLift>();
        private readonly List<ChairLift> _chairLifts = new List<ChairLift>();
        private readonly List<DetachableLift> _detachableLifts = new List<DetachableLift>();
        private readonly List<OrientedRect> _occupied = new List<OrientedRect>();
        private int _nextId = 1;

        /// <summary>The id the next lift gets; a restored game sets it so ids continue where the save left them.</summary>
        internal int NextId
        {
            get => _nextId;
            set => _nextId = value;
        }

        public IReadOnlyList<TowLift> TowLifts => _towLifts;

        /// <summary>Fixed-grip chairlifts (chair design §4); not in the occupancy yet, the line-solver change adds that.</summary>
        public IReadOnlyList<ChairLift> ChairLifts => _chairLifts;

        /// <summary>Detachable chairlifts (detachable design §4); not in the occupancy yet, the line-solver change adds that.</summary>
        public IReadOnlyList<DetachableLift> DetachableLifts => _detachableLifts;

        public IReadOnlyList<OrientedRect> Occupied => _occupied;

        /// <summary>Adds a lift for a valid plan and returns it.</summary>
        public TowLift Add(TowLinePlan plan)
        {
            if (!plan.IsValid)
            {
                throw new System.ArgumentException("Only a valid line can be built: " + string.Join(", ", plan.Issues), nameof(plan));
            }

            var lift = new TowLift(_nextId++, plan);
            _towLifts.Add(lift);
            _occupied.AddRange(plan.Occupied);
            return lift;
        }

        public TowLift Find(int id) => _towLifts.Find(l => l.Id == id);

        /// <summary>Adds a chairlift on a built cable path and returns it.</summary>
        public ChairLift AddChairLift(ChairCablePath path)
        {
            var lift = new ChairLift(_nextId++, path);
            _chairLifts.Add(lift);
            return lift;
        }

        public ChairLift FindChairLift(int id) => _chairLifts.Find(l => l.Id == id);

        /// <summary>Adds a detachable chairlift on a built cable path and returns it.</summary>
        public DetachableLift AddDetachableLift(DetachableCablePath path)
        {
            var lift = new DetachableLift(_nextId++, path);
            _detachableLifts.Add(lift);
            return lift;
        }

        public DetachableLift FindDetachableLift(int id) => _detachableLifts.Find(l => l.Id == id);
    }
}
