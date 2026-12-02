using System.Collections.Generic;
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
        private readonly List<OrientedRect> _occupied = new List<OrientedRect>();
        private int _nextId = 1;

        public IReadOnlyList<TowLift> TowLifts => _towLifts;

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
    }
}
