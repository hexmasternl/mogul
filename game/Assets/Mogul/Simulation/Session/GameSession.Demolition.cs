using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Demolition;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Services;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// Demolishing any structure (structure-demolition spec, game-play-demolish-move-structures design §1, §5–§7): one
    /// quote and one flow for every kind, driven by a small per-kind adapter. Money is booked at Confirm; a lift with
    /// riders and a slope with skiers empty first, everything else goes at once. <see cref="StructureRemoved"/> is raised
    /// once the registry entry is gone.
    /// </summary>
    public sealed partial class GameSession
    {
        /// <summary>Raised after a demolished structure left its registry: views, selection and caches drop it (design §6).</summary>
        public event Action<StructureRef> StructureRemoved;

        /// <summary>Raised after a building or parking lot moved, keeping its id and state (design §6, §8).</summary>
        public event Action<StructureMove> StructureMoved;

        /// <summary>Counts removals and moves, so caches built from the registries notice them.</summary>
        [Mogul.Simulation.Saving.NotSaved("A change counter for caches within a run; not player state.")]
        public int StructureRevision { get; private set; }

        private readonly SortedSet<int> _closingSlopes = new SortedSet<int>();

        /// <summary>The slopes closing for demolition: nobody starts them, they go once their last skier is off.</summary>
        public IReadOnlyCollection<int> ClosingSlopes => _closingSlopes;

        /// <summary>Whether slope <paramref name="slopeId"/> is closing for demolition.</summary>
        public bool IsSlopeClosing(int slopeId) => _closingSlopes.Count > 0 && _closingSlopes.Contains(slopeId);

        /// <summary>Whether lift <paramref name="liftId"/> is emptying for demolition.</summary>
        public bool IsLiftDemolishing(int liftId) => LiftWorks.Find(liftId)?.Kind == LiftWorksKind.Demolition;

        /// <summary>Whether <paramref name="structure"/> is being demolished (paid, still emptying).</summary>
        public bool IsBeingDemolished(StructureRef structure) =>
            structure.Kind == StructureKind.Lift ? IsLiftDemolishing(structure.Id) : structure.Kind == StructureKind.Slope && IsSlopeClosing(structure.Id);

        /// <summary>The demolition confirmation's figures for <paramref name="structure"/>; changes nothing.</summary>
        public DemolitionQuote QuoteDemolition(StructureRef structure)
        {
            var adapter = DemolitionAdapter.For(this, structure);
            var quote = new DemolitionQuote(structure, adapter.Name, adapter.Exists && !IsBeingDemolished(structure));
            if (!quote.Exists)
            {
                return quote;
            }

            if (structure.Kind != StructureKind.Slope)
            {
                quote.BuildValueTaler = BuildValueOf(structure);
                var age = Calendar.GameSeconds - (BuildDates.Of(structure) ?? 0L);
                quote.RefundTaler = ResaleValue.Refund(quote.BuildValueTaler, age, adapter.Condition);
                quote.FeeTaler = structure.Kind == StructureKind.Lift ? ResaleValue.LiftFee(quote.BuildValueTaler) : 0;
            }

            AddNetworkWarnings(quote);
            foreach (var plan in PlanRehousing(structure))
            {
                if (plan.Target.HasValue)
                {
                    quote.GuestsRehoused += plan.Guests;
                }
                else
                {
                    quote.GuestsRefunded += plan.Guests;
                    quote.GuestRefundTaler += plan.RefundTaler;
                }
            }

            var staff = PlanStaff(structure, out var noun);
            if (noun != null)
            {
                quote.StaffNoun = noun;
                foreach (var target in staff)
                {
                    if (target > 0)
                    {
                        quote.StaffMoved++;
                    }
                    else
                    {
                        quote.StaffDismissed++;
                    }
                }
            }

            return quote;
        }

        /// <summary>Adds the network warnings for a lift or slope (filled in by the network impact check).</summary>
        partial void AddNetworkWarnings(DemolitionQuote quote);

        /// <summary>
        /// Demolishes <paramref name="structure"/> (structure-demolition "Paying and receiving on confirm"): books the net at
        /// once, re-houses or refunds stay guests, moves or dismisses staff, puts visitors outside and removes the structure
        /// at once, or, for a lift with riders or a slope with skiers, closes it and removes it once empty.
        /// </summary>
        public DemolitionOutcome Demolish(StructureRef structure)
        {
            var quote = QuoteDemolition(structure);
            if (!quote.Exists)
            {
                return DemolitionOutcome.Unknown;
            }

            if (!quote.CanConfirm(SpendableTaler))
            {
                return DemolitionOutcome.NotEnoughMoney;
            }

            if (quote.RefundTaler > 0)
            {
                Ledger.Receive(quote.RefundTaler, FinanceCategory.OtherIncome, structure);
            }

            if (quote.FeeTaler > 0)
            {
                Ledger.Book(quote.FeeTaler, FinanceCategory.Construction, structure);
            }

            switch (structure.Kind)
            {
                case StructureKind.Lift:
                    return StartLiftDemolition(structure.Id);
                case StructureKind.Slope:
                    if (Visitors.SkiersOn(structure.Id) > 0)
                    {
                        _closingSlopes.Add(structure.Id); // nobody starts it; its skiers finish (structure-demolition "Skiers finish")
                        StructureRevision++;
                        return DemolitionOutcome.Emptying;
                    }

                    FinishSlopeDemolition(structure.Id);
                    return DemolitionOutcome.Removed;
                default:
                    RemoveBuildingNow(structure);
                    return DemolitionOutcome.Removed;
            }
        }

        private DemolitionOutcome StartLiftDemolition(int liftId)
        {
            if (LiftWorks.HasWorks(liftId))
            {
                LiftWorks.Remove(liftId); // works in progress stop: the lift goes
            }

            StartWorks(new LiftWorksJob(liftId, LiftWorksKind.Demolition, null, 0));
            var job = LiftWorks.Find(liftId);
            if (job == null || job.Phase != LiftWorksPhase.Emptying)
            {
                FinishLiftDemolition(liftId); // a stopped or broken-down lift goes at once, its riders set down at their station
                return DemolitionOutcome.Removed;
            }

            return DemolitionOutcome.Emptying;
        }

        /// <summary>Takes an emptied (or stopped) lift out of the game with its stations, supports, line and carriers.</summary>
        private void FinishLiftDemolition(int liftId)
        {
            if (Lifts.TypeIdOf(liftId) == null)
            {
                LiftWorks.Remove(liftId);
                return;
            }

            Maintenance.CancelJobsFor(liftId);
            Lifts.Remove(liftId);
            Maintenance.State.Remove(liftId);
            Inspections.Forget(liftId);
            LiftUpgrades.Clear(liftId);
            LiftWorks.Remove(liftId);
            ForgetClosure(liftId);
            _visitorWorld?.ForgetLift(liftId);
            ConnectSlopeZones();
            LiftWorks.RaiseChanged();
            LiftRemoved?.Invoke(liftId);
            Forget(new StructureRef(StructureKind.Lift, liftId));
        }

        /// <summary>Removes a slope from the network and the map; its ground and cleared strip stay as they are.</summary>
        private void FinishSlopeDemolition(int slopeId)
        {
            _closingSlopes.Remove(slopeId);
            if (!SlopeNetwork.RemoveSlope(slopeId))
            {
                return;
            }

            ConnectSlopeZones();
            Forget(new StructureRef(StructureKind.Slope, slopeId));
        }

        /// <summary>Sets the slopes emptying for demolition from a save (format 39); ids of slopes not in the network are skipped.</summary>
        internal void RestoreClosingSlopes(IEnumerable<int> slopeIds)
        {
            _closingSlopes.Clear();
            if (slopeIds != null)
            {
                foreach (var id in slopeIds)
                {
                    if (SlopeNetwork.FindSlope(id) != null)
                    {
                        _closingSlopes.Add(id);
                    }
                }
            }

            StructureRevision++;
        }

        /// <summary>One step of the slopes closing for demolition: each goes once nobody skis it.</summary>
        private void StepDemolitions()
        {
            if (_closingSlopes.Count == 0)
            {
                return;
            }

            foreach (var id in new List<int>(_closingSlopes))
            {
                if (SlopeNetwork.FindSlope(id) == null || Visitors.SkiersOn(id) == 0)
                {
                    FinishSlopeDemolition(id);
                }
            }
        }

        /// <summary>A building or parking lot goes at once: guests, staff, visitors and cars first, then the entry.</summary>
        private void RemoveBuildingNow(StructureRef structure)
        {
            var adapter = DemolitionAdapter.For(this, structure);
            var now = Calendar.GameSeconds;
            ApplyRehousing(structure, now);
            ApplyStaff(structure);
            if (adapter.Entrance.HasValue)
            {
                Visitors.Evict(VisitorWorld, structure, adapter.Entrance.Value, now);
            }

            if (structure.Kind == StructureKind.ParkingLot)
            {
                MoveCarsOff(structure.Id);
            }

            adapter.Remove();
            if (structure.Kind == StructureKind.ParkingLot)
            {
                UpdateLotConnections();
            }

            AccommodationOptions.Remove(structure);
            Forget(structure);
        }

        /// <summary>The common part of every removal: books, collateral, caches, then <see cref="StructureRemoved"/>.</summary>
        private void Forget(StructureRef structure)
        {
            BuildDates.Remove(structure);
            BuildValues.Remove(structure);
            Bank.Collateral.Remove(structure);
            StructureRevision++;
            StructureRemoved?.Invoke(structure);
        }

        // --- guests -------------------------------------------------------------------------------------------------

        /// <summary>One stay group of a demolished accommodation: where it moves (null: refunded and leaves).</summary>
        private readonly struct RehousePlan
        {
            public RehousePlan(int groupId, int guests, VisitorHome? target, long refundTaler)
            {
                GroupId = groupId;
                Guests = guests;
                Target = target;
                RefundTaler = refundTaler;
            }

            public int GroupId { get; }

            public int Guests { get; }

            public VisitorHome? Target { get; }

            public long RefundTaler { get; }
        }

        private static bool TryHomeKind(StructureKind kind, out VisitorHomeKind home)
        {
            switch (kind)
            {
                case StructureKind.Apartment: home = VisitorHomeKind.Apartment; return true;
                case StructureKind.Hotel: home = VisitorHomeKind.Hotel; return true;
                case StructureKind.Lodging: home = VisitorHomeKind.Lodging; return true;
                default: home = default; return false;
            }
        }

        /// <summary>
        /// The stay groups of an accommodation in arrival order, each with another accommodation that has beds for every
        /// remaining night (counting the groups placed before it), or none (design §7).
        /// </summary>
        private List<RehousePlan> PlanRehousing(StructureRef structure)
        {
            var plans = new List<RehousePlan>();
            if (!TryHomeKind(structure.Kind, out var homeKind))
            {
                return plans;
            }

            var groups = new List<VisitorGroup>();
            foreach (var g in Visitors.Registry.Groups)
            {
                if (g.Kind == VisitorKind.StayGuest && g.HomeKind == homeKind && g.HomeId == structure.Id)
                {
                    groups.Add(g);
                }
            }

            groups.Sort((a, b) => a.ArriveAt != b.ArriveAt ? a.ArriveAt.CompareTo(b.ArriveAt) : a.Id.CompareTo(b.Id));
            var today = VisitorSystem.DayOf(Calendar.GameSeconds);
            var extra = new Dictionary<(VisitorHomeKind, int, long), int>();
            var homes = VisitorWorld.Accommodations;
            foreach (var g in groups)
            {
                var from = Math.Max(today, g.StayStartDay);
                var nights = (int)Math.Max(0L, g.StayStartDay + g.StayDays - from);
                VisitorHome? target = null;
                foreach (var home in homes)
                {
                    if (home.Kind == homeKind && home.Id == structure.Id)
                    {
                        continue;
                    }

                    var fits = true;
                    for (var d = from; d < from + Math.Max(1, nights) && fits; d++)
                    {
                        extra.TryGetValue((home.Kind, home.Id, d), out var added);
                        fits = home.Capacity - Visitors.GuestsOn(home.Kind, home.Id, d) - added >= g.Members.Count;
                    }

                    if (fits)
                    {
                        target = home;
                        break;
                    }
                }

                if (target.HasValue)
                {
                    for (var d = from; d < from + Math.Max(1, nights); d++)
                    {
                        var key = (target.Value.Kind, target.Value.Id, d);
                        extra.TryGetValue(key, out var added);
                        extra[key] = added + g.Members.Count;
                    }
                }

                var refund = target.HasValue || !g.HasArrived ? 0L : (long)nights * g.Members.Count * g.NightlyPriceTaler;
                plans.Add(new RehousePlan(g.Id, g.Members.Count, target, refund));
            }

            return plans;
        }

        private void ApplyRehousing(StructureRef structure, long now)
        {
            foreach (var plan in PlanRehousing(structure))
            {
                var group = Visitors.Registry.FindGroup(plan.GroupId);
                if (group == null)
                {
                    continue;
                }

                if (plan.Target.HasValue)
                {
                    Visitors.Rehouse(VisitorWorld, group, plan.Target.Value.Kind, plan.Target.Value.Id);
                    continue;
                }

                if (plan.RefundTaler > 0)
                {
                    Ledger.Book(plan.RefundTaler, FinanceCategory.Accommodation, structure); // structure-demolition "Refunded"
                }

                Visitors.SendAway(plan.GroupId, now);
            }
        }

        // --- staff --------------------------------------------------------------------------------------------------

        /// <summary>
        /// Where each staff member of a garage or ski school goes: the id of another base with room, or 0 (dismissed).
        /// <paramref name="noun"/> is "mechanics" or "instructors"; null (and an empty list) when the structure has no staff.
        /// </summary>
        private List<int> PlanStaff(StructureRef structure, out string noun)
        {
            var plan = new List<int>();
            noun = null;
            if (structure.Kind == StructureKind.ServiceBuilding && ServiceBuildings.Find(structure.Id) is { } garage
                && garage.Design.Kind == ServiceBuildingKind.MaintenanceGarage)
            {
                noun = "mechanics";
                var room = new List<(int Id, int Free)>();
                foreach (var other in Mechanics.Garages())
                {
                    if (other.Id != structure.Id)
                    {
                        room.Add((other.Id, Mogul.Simulation.Maintenance.MaintenanceSystem.MaxMechanicsPerGarage - Maintenance.MechanicsAt(other.Id)));
                    }
                }

                foreach (var m in Maintenance.State.Mechanics)
                {
                    if (m.GarageId == structure.Id)
                    {
                        plan.Add(Take(room));
                    }
                }
            }
            else if (structure.Kind == StructureKind.SkiSchool && SkiSchools.Find(structure.Id) is { } school)
            {
                noun = "instructors";
                var room = new List<(int Id, int Free)>();
                foreach (var other in SkiSchools.All)
                {
                    if (other.Id != structure.Id)
                    {
                        room.Add((other.Id, Mogul.Simulation.Services.SkiSchool.SkiSchoolCatalogue.MaxInstructors - other.Instructors));
                    }
                }

                for (var i = 0; i < school.Instructors; i++)
                {
                    plan.Add(Take(room));
                }
            }

            return plan;
        }

        private static int Take(List<(int Id, int Free)> room)
        {
            for (var i = 0; i < room.Count; i++)
            {
                if (room[i].Free > 0)
                {
                    room[i] = (room[i].Id, room[i].Free - 1);
                    return room[i].Id;
                }
            }

            return 0;
        }

        private void ApplyStaff(StructureRef structure)
        {
            var plan = PlanStaff(structure, out var noun);
            if (noun == "mechanics")
            {
                var ids = new List<int>();
                foreach (var m in Maintenance.State.Mechanics)
                {
                    if (m.GarageId == structure.Id)
                    {
                        ids.Add(m.Id);
                    }
                }

                for (var i = 0; i < ids.Count && i < plan.Count; i++)
                {
                    if (plan[i] <= 0 || !Maintenance.Transfer(ids[i], plan[i]))
                    {
                        Maintenance.Dismiss(ids[i]); // structure-demolition "Last garage"
                    }
                }
            }
            else if (noun == "instructors")
            {
                foreach (var target in plan)
                {
                    if (target > 0)
                    {
                        ChangeInstructors(target, +1);
                    }
                }
            }
        }

        // --- cars ---------------------------------------------------------------------------------------------------

        /// <summary>
        /// The cars of a demolished lot move to another connected lot with a free bay; the rest drive off. Their groups
        /// keep their day and take the lot their car is in, or the nearest other lot, as home.
        /// </summary>
        private void MoveCarsOff(int lotId)
        {
            BuiltParkingLot Other(Func<BuiltParkingLot, bool> ok)
            {
                foreach (var lot in ParkingLots.All)
                {
                    if (lot.Id != lotId && ok(lot))
                    {
                        return lot;
                    }
                }

                return null;
            }

            var fallback = Other(_ => true);
            foreach (var car in Cars.TakeCarsOf(lotId))
            {
                var group = Visitors.Registry.FindGroup(car.GroupId);
                var size = group?.Members.Count ?? 4;
                var to = Other(l => ParkingLots.IsConnected(l.Id) && Cars.FreeBay(l) >= 0);
                if (to != null)
                {
                    Cars.Park(Roads, to, car.GroupId, size);
                }

                if (group != null && (to ?? fallback) is { } home)
                {
                    Visitors.Rehouse(VisitorWorld, group, VisitorHomeKind.ParkingLot, home.Id);
                }
            }

            foreach (var g in Visitors.Registry.Groups)
            {
                if (g.HomeKind == VisitorHomeKind.ParkingLot && g.HomeId == lotId && fallback != null)
                {
                    Visitors.Rehouse(VisitorWorld, g, VisitorHomeKind.ParkingLot, fallback.Id);
                }
            }
        }

        // --- adapters -----------------------------------------------------------------------------------------------

        /// <summary>
        /// What the demolition flow needs to know about one structure of any kind (design §1): whether it exists, its
        /// name, its condition (lifts), its entrance (buildings and lots) and how to take it out of its registry.
        /// </summary>
        public interface IDemolishable
        {
            bool Exists { get; }

            string Name { get; }

            /// <summary>A lift's condition, 0 … 1; null for everything else.</summary>
            double? Condition { get; }

            /// <summary>Where visitors inside are put; null for lifts and slopes.</summary>
            float2? Entrance { get; }

            /// <summary>Takes the structure out of its registry (buildings and parking lots).</summary>
            void Remove();
        }

        private sealed class DemolitionAdapter : IDemolishable
        {
            private Action _remove;

            public bool Exists { get; private set; }

            public string Name { get; private set; }

            public double? Condition { get; private set; }

            public float2? Entrance { get; private set; }

            public void Remove() => _remove?.Invoke();

            public static DemolitionAdapter For(GameSession s, StructureRef r)
            {
                var a = new DemolitionAdapter();
                var id = r.Id;
                switch (r.Kind)
                {
                    case StructureKind.Lift:
                        a.Exists = s.Lifts.TypeIdOf(id) != null;
                        a.Condition = (s.Maintenance.ConditionOf(id)?.Percent ?? 100.0) / 100.0;
                        break;
                    case StructureKind.Slope:
                        a.Exists = s.SlopeNetwork.FindSlope(id) != null;
                        break;
                    case StructureKind.Apartment:
                        a.Building(s.Apartments.Find(id)?.Centre, () => s.Apartments.Remove(id));
                        break;
                    case StructureKind.Hotel:
                        var hotel = s.Hotels.Find(id);
                        a.Building(hotel == null ? null : hotel.Position ?? float2.zero, () => s.Hotels.Remove(id));
                        break;
                    case StructureKind.Lodging:
                        a.Building(s.Lodging.Find(id)?.Centre, () => s.Lodging.Remove(id));
                        break;
                    case StructureKind.Venue:
                        var venue = s.Venues.Find(id);
                        a.Building(venue == null ? null : venue.Position ?? float2.zero, () => s.Venues.Remove(id));
                        break;
                    case StructureKind.Retail:
                        a.Building(s.Retail.Find(id)?.Centre, () => s.Retail.Remove(id));
                        break;
                    case StructureKind.Amenity:
                        a.Building(s.Amenities.Find(id)?.Centre, () => s.Amenities.Remove(id));
                        break;
                    case StructureKind.ServiceBuilding:
                        a.Building(s.ServiceBuildings.Find(id)?.Centre, () => s.ServiceBuildings.Remove(id));
                        break;
                    case StructureKind.SkiSchool:
                        a.Building(s.SkiSchools.Find(id)?.Centre, () => s.SkiSchools.Remove(id));
                        break;
                    case StructureKind.SkiGarden:
                        a.Building(s.SkiGardens.Find(id)?.Centre, () => s.SkiGardens.Remove(id));
                        break;
                    case StructureKind.ParkingLot:
                        a.Building(s.ParkingLots.Find(id)?.Entrance, () => s.ParkingLots.Remove(id));
                        break;
                }

                a.Name = a.Exists ? s.Facts.For(r)?.Name ?? r.ToString() : r.ToString();
                return a;
            }

            private void Building(float2? entrance, Func<bool> remove)
            {
                Exists = entrance.HasValue;
                Entrance = entrance;
                _remove = () => remove();
            }
        }
    }
}
