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

        private readonly List<Mogul.Simulation.Lifts.Gondola.GondolaLift> _gondolaLifts = new List<Mogul.Simulation.Lifts.Gondola.GondolaLift>();

        /// <summary>Gondolas (gondola design §4), in the occupancy with their station halls and corridor.</summary>
        public IReadOnlyList<Mogul.Simulation.Lifts.Gondola.GondolaLift> GondolaLifts => _gondolaLifts;

        /// <summary>Adds a gondola on a built cable path, with the footprints other lifts must keep clear of, and returns it.</summary>
        public Mogul.Simulation.Lifts.Gondola.GondolaLift AddGondolaLift(Mogul.Simulation.Lifts.Gondola.GondolaCablePath path, IEnumerable<OrientedRect> occupied = null)
        {
            var lift = new Mogul.Simulation.Lifts.Gondola.GondolaLift(_nextId++, path);
            _gondolaLifts.Add(lift);
            if (occupied != null)
            {
                var rects = new List<OrientedRect>(occupied);
                lift.Occupied = rects;
                _occupied.AddRange(rects);
            }

            return lift;
        }

        public Mogul.Simulation.Lifts.Gondola.GondolaLift FindGondolaLift(int id) => _gondolaLifts.Find(l => l.Id == id);

        private readonly List<Mogul.Simulation.Lifts.CableCar.CableCar> _cableCars = new List<Mogul.Simulation.Lifts.CableCar.CableCar>();

        /// <summary>Cable cars (cable car design §4), in the occupancy with their station and tower footprints and approaches only.</summary>
        public IReadOnlyList<Mogul.Simulation.Lifts.CableCar.CableCar> CableCars => _cableCars;

        /// <summary>Adds a cable car on a built cabin path, with the ground other lifts must keep clear of, and returns it.</summary>
        public Mogul.Simulation.Lifts.CableCar.CableCar AddCableCar(Mogul.Simulation.Lifts.CableCar.CableCarPath path, IEnumerable<OrientedRect> occupied = null)
        {
            var car = new Mogul.Simulation.Lifts.CableCar.CableCar(_nextId++, path);
            _cableCars.Add(car);
            if (occupied != null)
            {
                var rects = new List<OrientedRect>(occupied);
                car.Occupied = rects;
                _occupied.AddRange(rects);
            }

            return car;
        }

        public Mogul.Simulation.Lifts.CableCar.CableCar FindCableCar(int id) => _cableCars.Find(l => l.Id == id);

        /// <summary>The detachable chairlift or gondola with this id, the lifts with a speed control; null for any other.</summary>
        public ISpeedControlledLift FindSpeedControlled(int id) =>
            (ISpeedControlledLift)FindDetachableLift(id) ?? (ISpeedControlledLift)FindGondolaLift(id) ?? FindCableCar(id);

        /// <summary>Every built lift of any family (tow, fixed-grip, detachable, gondola, cable car).</summary>
        public int Count => _towLifts.Count + _chairLifts.Count + _detachableLifts.Count + _gondolaLifts.Count + _cableCars.Count;
    }
}
