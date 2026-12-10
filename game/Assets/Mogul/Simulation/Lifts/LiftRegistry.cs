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

        /// <summary>
        /// The upgrade figures a lift is built with (game-play-lift-upgrades design §1); the session hands in its
        /// <see cref="LiftUpgrades.ModifiersOf"/> so a restored lift gets its upgrades before its riders. None when unset.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("A hook the session wires to its LiftUpgrades, not state.")]
        internal System.Func<int, LiftModifiers> ModifiersFor { get; set; }

        private LiftModifiers? Modifiers(int id) => ModifiersFor?.Invoke(id);

        /// <summary>
        /// The name a replaced lift keeps (game-play-lift-upgrades design §4); the session hands in its
        /// <see cref="LiftUpgrades.NameOf"/>. Null: names come from the type and id.
        /// </summary>
        [Mogul.Simulation.Saving.NotSaved("A hook the session wires to its LiftUpgrades, not state.")]
        internal System.Func<int, string> NameFor { get; set; }

        /// <summary>The name lift <paramref name="id"/> kept when it was replaced; null when it has none.</summary>
        public string NameOf(int id) => NameFor?.Invoke(id);

        /// <summary>Puts every family's lifts back in ascending id (a lift rebuilt under its old id joins its place).</summary>
        internal void SortById()
        {
            _towLifts.Sort((a, b) => a.Id.CompareTo(b.Id));
            _chairLifts.Sort((a, b) => a.Id.CompareTo(b.Id));
            _detachableLifts.Sort((a, b) => a.Id.CompareTo(b.Id));
            _gondolaLifts.Sort((a, b) => a.Id.CompareTo(b.Id));
            _cableCars.Sort((a, b) => a.Id.CompareTo(b.Id));
        }

        public IReadOnlyList<TowLift> TowLifts => _towLifts;

        /// <summary>Fixed-grip chairlifts (chair design §4); tool-built and loaded ones are in the occupancy with their stations and corridor.</summary>
        public IReadOnlyList<ChairLift> ChairLifts => _chairLifts;

        /// <summary>Detachable chairlifts (detachable design §4); tool-built and loaded ones are in the occupancy with their stations and corridor.</summary>
        public IReadOnlyList<DetachableLift> DetachableLifts => _detachableLifts;

        public IReadOnlyList<OrientedRect> Occupied => _occupied;

        /// <summary>Adds a lift for a valid plan and returns it.</summary>
        public TowLift Add(TowLinePlan plan)
        {
            if (!plan.IsValid)
            {
                throw new System.ArgumentException("Only a valid line can be built: " + string.Join(", ", plan.Issues), nameof(plan));
            }

            var id = _nextId++;
            var lift = new TowLift(id, plan, Modifiers(id));
            _towLifts.Add(lift);
            _occupied.AddRange(plan.Occupied);
            return lift;
        }

        public TowLift Find(int id) => _towLifts.Find(l => l.Id == id);

        /// <summary>Adds a chairlift on a built cable path and returns it.</summary>
        public ChairLift AddChairLift(ChairCablePath path, IEnumerable<OrientedRect> occupied = null)
        {
            var id = _nextId++;
            var lift = new ChairLift(id, path, Modifiers(id));
            _chairLifts.Add(lift);
            AddChairOccupied(id, occupied);
            return lift;
        }

        public ChairLift FindChairLift(int id) => _chairLifts.Find(l => l.Id == id);

        /// <summary>Adds a detachable chairlift on a built cable path and returns it.</summary>
        public DetachableLift AddDetachableLift(DetachableCablePath path, IEnumerable<OrientedRect> occupied = null)
        {
            var id = _nextId++;
            var lift = new DetachableLift(id, path, Modifiers(id));
            _detachableLifts.Add(lift);
            AddChairOccupied(id, occupied);
            return lift;
        }

        /// <summary>The ground each chairlift (either family) keeps clear: its stations and corridor (chair-lift-build-tool).</summary>
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from each chairlift's saved line on load (ChairLineChecker.Occupied).")]
        private readonly Dictionary<int, List<OrientedRect>> _chairOccupied = new Dictionary<int, List<OrientedRect>>();

        private void AddChairOccupied(int id, IEnumerable<OrientedRect> occupied)
        {
            if (occupied == null)
            {
                return;
            }

            var rects = new List<OrientedRect>(occupied);
            _chairOccupied[id] = rects;
            _occupied.AddRange(rects);
        }

        private void RemoveChairOccupied(int id)
        {
            if (_chairOccupied.TryGetValue(id, out var rects))
            {
                _chairOccupied.Remove(id);
                RemoveOccupied(rects);
            }
        }

        public DetachableLift FindDetachableLift(int id) => _detachableLifts.Find(l => l.Id == id);

        private readonly List<Mogul.Simulation.Lifts.Gondola.GondolaLift> _gondolaLifts = new List<Mogul.Simulation.Lifts.Gondola.GondolaLift>();

        /// <summary>Gondolas (gondola design §4), in the occupancy with their station halls and corridor.</summary>
        public IReadOnlyList<Mogul.Simulation.Lifts.Gondola.GondolaLift> GondolaLifts => _gondolaLifts;

        /// <summary>Adds a gondola on a built cable path, with the footprints other lifts must keep clear of, and returns it.</summary>
        public Mogul.Simulation.Lifts.Gondola.GondolaLift AddGondolaLift(Mogul.Simulation.Lifts.Gondola.GondolaCablePath path, IEnumerable<OrientedRect> occupied = null)
        {
            var id = _nextId++;
            var lift = new Mogul.Simulation.Lifts.Gondola.GondolaLift(id, path, Modifiers(id));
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
            var id = _nextId++;
            var car = new Mogul.Simulation.Lifts.CableCar.CableCar(id, path, Modifiers(id));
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

        /// <summary>The type id of the lift with this id, of any family; null for an unknown id.</summary>
        public string TypeIdOf(int id) =>
            Find(id)?.Type.Id ?? FindChairLift(id)?.Type.Id ?? FindDetachableLift(id)?.Type.Id ?? FindGondolaLift(id)?.Type.Id
            ?? FindCableCar(id)?.Type.Id;

        /// <summary>
        /// Applies upgrade figures to the lift with this id (game-play-lift-upgrades design §2): the family rebuilds its
        /// carriers at the new spacing and clamps its speed. Returns whether the number of carriers changed (views redraw).
        /// </summary>
        public bool ApplyModifiers(int id, LiftModifiers modifiers)
        {
            var tow = Find(id);
            if (tow != null)
            {
                var before = tow.CarrierCount;
                tow.ApplyModifiers(modifiers);
                return before != tow.CarrierCount;
            }

            var chair = FindChairLift(id);
            if (chair != null)
            {
                var before = chair.ChairCount;
                chair.ApplyModifiers(modifiers);
                return before != chair.ChairCount;
            }

            var detachable = FindDetachableLift(id);
            if (detachable != null)
            {
                var before = detachable.ChairCount;
                detachable.ApplyModifiers(modifiers);
                return before != detachable.ChairCount;
            }

            var gondola = FindGondolaLift(id);
            if (gondola != null)
            {
                var before = gondola.CabinCount;
                gondola.ApplyModifiers(modifiers);
                return before != gondola.CabinCount;
            }

            FindCableCar(id)?.ApplyModifiers(modifiers);
            return false;
        }

        /// <summary>
        /// Takes the lift with this id out of the registry with the ground it occupied (lift-replacement design §4); ids
        /// are not handed out again. False for an unknown id.
        /// </summary>
        internal bool Remove(int id)
        {
            var tow = Find(id);
            if (tow != null)
            {
                _towLifts.Remove(tow);
                RemoveOccupied(tow.Plan.Occupied);
                return true;
            }

            var chair = FindChairLift(id);
            if (chair != null)
            {
                RemoveChairOccupied(id);
                return _chairLifts.Remove(chair);
            }

            var detachable = FindDetachableLift(id);
            if (detachable != null)
            {
                RemoveChairOccupied(id);
                return _detachableLifts.Remove(detachable);
            }

            var gondola = FindGondolaLift(id);
            if (gondola != null)
            {
                _gondolaLifts.Remove(gondola);
                RemoveOccupied(gondola.Occupied);
                return true;
            }

            var car = FindCableCar(id);
            if (car != null)
            {
                _cableCars.Remove(car);
                RemoveOccupied(car.Occupied);
                return true;
            }

            return false;
        }

        /// <summary>The ground the lift with this id occupies (stations, corridor, towers); empty for unknown ids and sandbox chairlifts.</summary>
        public IReadOnlyList<OrientedRect> OccupiedBy(int id)
        {
            var tow = Find(id);
            if (tow != null)
            {
                return new List<OrientedRect>(tow.Plan.Occupied);
            }

            if (_chairOccupied.TryGetValue(id, out var chair))
            {
                return new List<OrientedRect>(chair);
            }

            return (IReadOnlyList<OrientedRect>)FindGondolaLift(id)?.Occupied ?? FindCableCar(id)?.Occupied ?? System.Array.Empty<OrientedRect>();
        }

        private void RemoveOccupied(IEnumerable<OrientedRect> rects)
        {
            foreach (var r in rects)
            {
                var at = _occupied.FindIndex(o => o.Equals(r));
                if (at >= 0)
                {
                    _occupied.RemoveAt(at);
                }
            }
        }

        /// <summary>Every built lift of any family (tow, fixed-grip, detachable, gondola, cable car).</summary>
        public int Count => _towLifts.Count + _chairLifts.Count + _detachableLifts.Count + _gondolaLifts.Count + _cableCars.Count;
    }
}
