using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Services;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>The visitor simulation of a game (game-play-visitor-spawning).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The visitor numbers (code defaults; the runner maps VisitorSettings.asset onto it).</summary>
        [Mogul.Simulation.Saving.NotSaved("Design numbers from the settings asset, not player state.")]
        public VisitorTuning VisitorTuning { get; set; } = VisitorTuning.CreateDefault();

        /// <summary>The parking lots day visitors arrive at (design §7).</summary>
        public ParkingLotRegistry ParkingLots { get; } = new ParkingLotRegistry();

        public event Action<BuiltParkingLot> ParkingLotBuilt;

        /// <summary>
        /// Checks a parking lot placement: the service-building check with the lot's 5° limit and no relief limit,
        /// then lift stations and slopes.
        /// </summary>
        public ServiceBuildingPlacementResult CheckParkingLot(float2 centre, float yawDegrees, float2? sizeM = null, string typeId = null)
        {
            if (Field == null)
            {
                throw new InvalidOperationException("This session has no height field to place buildings on.");
            }

            var type = ParkingLotTypes.OrSmall(typeId);
            var size = type.ClampSize(sizeM ?? type.DefaultSizeM);
            var result = ServiceBuildingPlacement.Evaluate(Field, Regions, type.DesignOf(size), centre, yawDegrees, BuildingFootprints(), Trees,
                _removedTrees, ParkingLotDesign.MaxSteepnessDegrees, float.MaxValue);
            if (!result.IsValid)
            {
                return result;
            }
            var footprint = new BuildingFootprint(centre, yawDegrees, size);
            if (footprint.OverlapsAny(RoadFootprints()) || footprint.OverlapsAny(StopFootprints()))
            {
                return result.WithIssue(ServicePlacementIssue.SpaceTaken); // roads and stops keep lots off (task 2.4)
            }

            if (OnLiftStation(footprint))
            {
                return result.WithIssue(ServicePlacementIssue.SpaceTaken);
            }

            if (!InPlayAreaAll(result.Outline))
            {
                return result.WithIssue(ServicePlacementIssue.OutsidePlayArea);
            }

            if (OnSlope(result.Outline))
            {
                return result.WithIssue(ServicePlacementIssue.OnSlope);
            }

            // The entry road (game-play-parking-lot-upgrade D2): the same ground, region, building, lift station, slope
            // and bus stop rules as the lot, but it may overlap roads. Its trees are cleared with the lot's.
            var entry = ParkingLotDesign.EntryRoadFootprintOf(centre, yawDegrees, size);
            var road = ServiceBuildingPlacement.Evaluate(Field, Regions, entry.SizeM, true, entry.Centre, yawDegrees, BuildingFootprints(), Trees,
                _removedTrees, ParkingLotDesign.MaxSteepnessDegrees, float.MaxValue);
            if (!road.IsValid)
            {
                return result.WithIssue(road.Issue);
            }

            if (entry.OverlapsAny(StopFootprints()) || OnLiftStation(entry))
            {
                return result.WithIssue(ServicePlacementIssue.SpaceTaken);
            }

            if (!InPlayAreaAll(road.Outline))
            {
                return result.WithIssue(ServicePlacementIssue.OutsidePlayArea);
            }

            if (OnSlope(road.Outline))
            {
                return result.WithIssue(ServicePlacementIssue.OnSlope);
            }

            if (road.Trees.Length == 0)
            {
                return result;
            }

            var trees = new SortedSet<int>(result.Trees);
            trees.UnionWith(road.Trees);
            return new ServiceBuildingPlacementResult(result.Issue, result.FloorAltitude, result.MinGroundAltitude, result.Outline, trees.ToArray());
        }

        /// <summary>Whether <paramref name="footprint"/> overlaps a lift station.</summary>
        private bool OnLiftStation(in BuildingFootprint footprint)
        {
            foreach (var rect in Lifts.Occupied)
            {
                var yaw = math.degrees(math.atan2(rect.AxisZ.x, rect.AxisZ.y));
                if (footprint.Overlaps(new BuildingFootprint(rect.Centre, yaw, new float2(rect.HalfWidth * 2f, rect.HalfLength * 2f))))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A lot's price: its type's base plus its spaces at the type's price per space (game-play-parking-lot-upgrade D1), plus the trees it clears (design D3).</summary>
        public Quote QuoteParkingLot(in ServiceBuildingPlacementResult placement, float2? sizeM = null, string typeId = null)
        {
            var type = ParkingLotTypes.OrSmall(typeId);
            var spaces = ParkingLotDesign.SpacesOf(type.ClampSize(sizeM ?? type.DefaultSizeM));
            var trees = placement.Trees?.Length ?? 0;
            return Prices.Rounding.RoundQuote(new[]
            {
                new QuotePart(QuotePartKind.Building, Prices.Parking.Type(type.Id).BuildTaler(spaces)),
                new QuotePart(QuotePartKind.Clearing, trees * Prices.PerTreeTaler),
            }, trees, 0);
        }

        internal Affordability ChargeParkingLot(Quote fresh, Quote shown) => ChargeBuild(fresh, shown);

        internal BuiltParkingLot AddParkingLot(float2 centre, float yawDegrees, in ServiceBuildingPlacementResult placement, float2? sizeM = null, string typeId = null)
        {
            var lot = ParkingLots.Add(centre, yawDegrees, sizeM, typeId);
            RecordBuilt(Mogul.Simulation.Structures.StructureKind.ParkingLot, lot.Id);
            UpdateLotConnections();
            ClearTrees(placement.Trees ?? Array.Empty<int>());
            ParkingLotBuilt?.Invoke(lot);
            return lot;
        }

        [Mogul.Simulation.Saving.NotSaved("A view over the session rebuilt from the saved lifts, slopes and buildings.")]
        private SessionVisitorWorld _visitorWorld;

        /// <summary>The visitors, their prices, income and agents (game-play-visitor-spawning).</summary>
        public VisitorSystem Visitors { get; } = new VisitorSystem { CarsChooseLots = true };

        /// <summary>
        /// The visitors present in the resort now, guests in their accommodation included (game-ui-hud-updates design §1).
        /// Counted on every read; allocates nothing.
        /// </summary>
        public int VisitorsInResort => Visitors.Registry.CountPresent();

        /// <summary>
        /// The visitors on the slopes now: skiing, queueing for or riding a lift, or in a lesson on the snow
        /// (game-ui-hud-updates design §1). Counted on every read; allocates nothing.
        /// </summary>
        public int VisitorsOnSlopes => Visitors.Registry.CountOnSlopes();

        /// <summary>Raised with the new state when <see cref="SetOpenToPublic"/> opened or closed the resort.</summary>
        public event Action<bool> ResortOpenChanged;

        /// <summary>Whether the resort is open to the public (game-play-open-to-public; a new game starts closed).</summary>
        public bool OpenToPublic => Visitors.OpenToPublic;

        /// <summary>
        /// Opens or closes the resort to the public (design §1). A player command like <see cref="Rename"/>: it works while
        /// time is paused and only flips the flag; the opening day, same-day arrivals and notification follow on the next step.
        /// </summary>
        public bool SetOpenToPublic(bool open)
        {
            if (!Visitors.SetOpenToPublic(open))
            {
                return false;
            }

            ResortOpenChanged?.Invoke(open);
            return true;
        }

        /// <summary>
        /// Whether guests could come if the resort is open: a ski loop and an apartment, hotel or parking lot
        /// (<see cref="VisitorSystem.IsReady"/>). Only the not-ready hint reads it; it opens nothing (game-play-open-to-public).
        /// </summary>
        public bool IsReadyForGuests => VisitorSystem.IsReady(VisitorWorld);

        /// <summary>The visitor simulation's view of this game (network rebuilt when lifts, slopes or buildings change).</summary>
        public IVisitorWorld VisitorWorld => _visitorWorld ??= new SessionVisitorWorld(this);

        /// <summary>The nightly price per guest of an apartment or hotel (the price book, defaulting to the nightly value).</summary>
        public int NightlyPriceOf(Mogul.Simulation.Structures.StructureRef accommodation) =>
            Visitors.Prices.PriceOf(accommodation, NightlyValueOf(accommodation));

        /// <summary>Sets the nightly price per guest (clamped to 0–9,999); returns what was stored.</summary>
        public int SetNightlyPrice(Mogul.Simulation.Structures.StructureRef accommodation, int price) =>
            Visitors.Prices.SetPrice(accommodation, price);

        /// <summary>
        /// Development spawn (task 5.3): a stay group of 2 for 7 nights in the first hotel (else apartment) and a day group
        /// of 3 at the first parking lot, arriving now whatever the season. Either is null when there is no such place.
        /// </summary>
        public (VisitorGroup Stay, VisitorGroup Day) SpawnTestVisitors()
        {
            var world = VisitorWorld;
            var now = Calendar.GameSeconds;
            VisitorGroup stay = null;
            VisitorGroup day = null;
            VisitorHome? home = null;
            foreach (var h in world.Accommodations)
            {
                if (home == null || (h.Kind == VisitorHomeKind.Hotel && home.Value.Kind != VisitorHomeKind.Hotel))
                {
                    home = h;
                }
            }

            if (home != null)
            {
                stay = Visitors.Spawn(world, VisitorKind.StayGuest, home.Value, 2, 7, now);
            }

            if (world.ParkingLots.Count > 0)
            {
                day = Visitors.Spawn(world, VisitorKind.DayVisitor, world.ParkingLots[0], 3, 1, now);
            }

            return (stay, day);
        }

        private void StepVisitors(long before, long now)
        {
            Visitors.Tuning = VisitorTuning;
            Visitors.Step(VisitorWorld, before, now, Clock.StepSeconds);
            StepInfrastructure(before, now); // cars and buses on game time (game-play-parking-roads-shuttle)
        }

        /// <summary>The live <see cref="IVisitorWorld"/> over a session.</summary>
        private sealed class SessionVisitorWorld : IVisitorWorld, ILessonWorld, IAmenityWorld, ISeasonPassWorld, IClinicWorld
        {
            private readonly List<VisitorAmenity> _amenities = new List<VisitorAmenity>();
            private int _amenityCount = -1;

            /// <summary>The built amenities (game-play-guest-amenities), rebuilt when one is added.</summary>
            public IReadOnlyList<VisitorAmenity> Amenities
            {
                get
                {
                    var all = _s.Amenities.All;
                    if (_amenityCount != all.Count)
                    {
                        _amenityCount = all.Count;
                        _amenities.Clear();
                        foreach (var a in all)
                        {
                            _amenities.Add(VisitorAmenity.Of(a));
                        }
                    }

                    return _amenities;
                }
            }

            /// <summary>The game sells passes at sales points (game-play-guest-amenities design §3).</summary>
            public bool SellsPassesAtSalesPoints => true;

            private readonly GameSession _s;
            private readonly List<VisitorHome> _accommodations = new List<VisitorHome>();
            private readonly List<VisitorHome> _lots = new List<VisitorHome>();
            private readonly List<VisitorVenue> _venues = new List<VisitorVenue>();
            private ResortNetwork _network = ResortNetwork.Empty;
            private long _signature = long.MinValue;

            public SessionVisitorWorld(GameSession session) => _s = session;

            /// <summary>The built medical centres at their drop-off strips (game-play-ski-patrol-rescue).</summary>
            public IReadOnlyList<VisitorClinic> MedicalCentres => _s.Rescue.Clinics;

            public ResortNetwork Network
            {
                get
                {
                    Refresh();
                    return _network;
                }
            }

            public IReadOnlyList<VisitorHome> Accommodations
            {
                get
                {
                    Refresh();
                    return _accommodations;
                }
            }

            public IReadOnlyList<VisitorHome> ParkingLots
            {
                get
                {
                    Refresh();
                    return _lots;
                }
            }

            public IReadOnlyList<VisitorVenue> Venues
            {
                get
                {
                    Refresh();
                    return _venues;
                }
            }

            private readonly List<VisitorRetail> _retail = new List<VisitorRetail>();

            public IReadOnlyList<VisitorRetail> Retail
            {
                get
                {
                    var all = _s.Retail.All;
                    if (_retail.Count != all.Count)
                    {
                        _retail.Clear();
                        foreach (var r in all)
                        {
                            _retail.Add(VisitorRetail.Of(r));
                        }
                    }

                    return _retail;
                }
            }

            private readonly List<LessonSchool> _schools = new List<LessonSchool>();

            /// <summary>The ski schools with their instructors and nearest garden (game-play-ski-school-lessons); rebuilt each read (a handful).</summary>
            public IReadOnlyList<LessonSchool> SkiSchools
            {
                get
                {
                    _schools.Clear();
                    foreach (var school in _s.SkiSchools.All)
                    {
                        var garden = school.Centre;
                        var yaw = school.YawDegrees;
                        var best = float.MaxValue;
                        foreach (var g in _s.SkiGardens.All)
                        {
                            var d = math.distancesq(g.Centre, school.Centre);
                            if (d < best)
                            {
                                best = d;
                                garden = g.Centre;
                                yaw = g.YawDegrees;
                            }
                        }

                        const string name = "Ski school";
                        _schools.Add(new LessonSchool(school.Id, school.Centre, school.Instructors, name, garden, yaw));
                    }

                    return _schools;
                }
            }

            public void PayInstructorWages(int schoolId, long taler) =>
                _s.Ledger.Book(taler, Mogul.Simulation.Economy.Finance.FinanceCategory.Wages,
                    new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.SkiSchool, schoolId));

            public float Reputation => _s.ResortValue.ReputationForDemand;

            public float ReputationFactor(float reputation) =>
                Mogul.Simulation.Economy.ResortValue.ReputationFactor.Of(reputation, _s.ResortValueTuning);

            public int[] PassPricesOn(System.DateTime date) => _s.PassPrices.DayPassPricesOn(date);

            public bool SellsSeasonPasses => true;

            public int SeasonPassPrice => _s.PassPrices.Get(Mogul.Simulation.Economy.PassPrices.SeasonId);

            public int StandardDayPassPrice =>
                _s.PassPrices.EffectivePrice(Mogul.Simulation.Economy.PassPrices.OneDayId, Mogul.Simulation.Economy.PricePeriod.Standard);

            public void Receive(long taler, Mogul.Simulation.Economy.Finance.FinanceCategory category, Mogul.Simulation.Structures.StructureRef? structure = null) =>
                _s.Ledger.Receive(taler, category, structure);

            public string ResortName => _s.Resort.Name;

            private readonly Dictionary<int, ILiftCarriers> _carriers = new Dictionary<int, ILiftCarriers>();

            private readonly Dictionary<int, SessionLiftCarriers.GondolaCabinLoad> _loads = new Dictionary<int, SessionLiftCarriers.GondolaCabinLoad>();

            public ILiftCarriers Carriers(int liftId)
            {
                if (_carriers.TryGetValue(liftId, out var carriers))
                {
                    return carriers;
                }

                if (Mogul.Simulation.Lifts.Gondola.GondolaLegs.TryDecode(liftId, out var gondolaId, out var from, out var to))
                {
                    var gondola = _s.Lifts.FindGondolaLift(gondolaId);
                    if (gondola == null || from >= gondola.StationCount || to >= gondola.StationCount)
                    {
                        return null;
                    }

                    if (!_loads.TryGetValue(gondolaId, out var load) || load.Cabins != gondola.CabinCount)
                    {
                        _loads[gondolaId] = load = new SessionLiftCarriers.GondolaCabinLoad(gondola.CabinCount, gondola.Type.Seats);
                    }

                    carriers = SessionLiftCarriers.Of(gondola, from, to, load);
                    _carriers[liftId] = carriers;
                    return carriers;
                }

                var tow = _s.Lifts.Find(liftId);
                var chair = tow == null ? _s.Lifts.FindChairLift(liftId) : null;
                var detachable = tow == null && chair == null ? _s.Lifts.FindDetachableLift(liftId) : null;
                var cableCar = tow == null && chair == null && detachable == null ? _s.Lifts.FindCableCar(liftId) : null;
                carriers = tow != null ? SessionLiftCarriers.Of(tow)
                    : chair != null ? SessionLiftCarriers.Of(chair)
                    : detachable != null ? SessionLiftCarriers.Of(detachable)
                    : cableCar != null ? SessionLiftCarriers.Of(cableCar)
                    : null;
                if (carriers != null)
                {
                    _carriers[liftId] = carriers;
                }

                return carriers;
            }

            /// <summary>Drops the carriers cached for lift <paramref name="liftId"/> (it was replaced by a new lift under its id).</summary>
            public void ForgetLift(int liftId)
            {
                _carriers.Remove(liftId);
                _loads.Remove(liftId);
                foreach (var leg in new List<int>(_carriers.Keys))
                {
                    if (Mogul.Simulation.Lifts.Gondola.GondolaLegs.TryDecode(leg, out var gondolaId, out _, out _) && gondolaId == liftId)
                    {
                        _carriers.Remove(leg);
                    }
                }

                _signature = long.MinValue; // the network is built again
            }

            private long Signature()
            {
                unchecked
                {
                    long h = 17;
                    void Mix(long x) => h = h * 31 + x;
                    foreach (var l in _s.Lifts.TowLifts) { Mix(l.Id); Mix((long)(l.Capacity * 10f)); }
                    foreach (var l in _s.Lifts.ChairLifts) { Mix(l.Id + 100_000); Mix((long)(l.Capacity * 10f)); }
                    foreach (var l in _s.Lifts.DetachableLifts) { Mix(l.Id + 200_000); Mix((long)(l.Capacity * 10f)); }
                    foreach (var l in _s.Lifts.GondolaLifts) { Mix(l.Id + 250_000); Mix((long)(l.Capacity * 10f)); Mix(l.State.Running ? 1 : 0); }
                    foreach (var l in _s.Lifts.CableCars) { Mix(l.Id + 260_000); Mix((long)(l.Capacity * 10f)); Mix(l.State.Running ? 1 : 0); }
                    foreach (var z in _s.SlopeNetwork.Zones) { Mix(z.Id + 300_000); Mix((long)z.Centre.x); Mix((long)z.Centre.y); }
                    foreach (var sl in _s.SlopeNetwork.Slopes) { Mix(sl.Id + 400_000); Mix(sl.StartZoneId); Mix(sl.EndZoneId); Mix((int)_s.Grooming.CurrentColour(sl)); }
                    foreach (var a in _s.Apartments.All) { Mix(a.Id + 500_000); }
                    foreach (var l in _s.Lodging.All) { Mix(l.Id + 900_000); }
                    foreach (var ho in _s.Hotels.All) { Mix(ho.Id + 600_000); Mix(ho.Position.HasValue ? 1 : 0); }
                    foreach (var v in _s.Venues.All) { Mix(v.Id + 700_000); Mix(v.Position.HasValue ? 1 : 0); }
                    foreach (var p in _s.ParkingLots.All) { Mix(p.Id + 800_000); Mix(_s.ParkingLots.IsConnected(p.Id) ? 1 : 0); }
                    foreach (var st in _s.Shuttle.Stops) { Mix(st.Id + 1_000_000); }
                    Mix(_s.StructureRevision); // a demolished or moved structure (game-play-demolish-move-structures)
                    foreach (var ln in _s.Shuttle.Lines) { Mix(ln.Id + 1_100_000); Mix(ln.Buses.Count); Mix(ln.StopIds.Count); Mix((long)ln.LoopLength); }
                    return h;
                }
            }

            private void Refresh()
            {
                var signature = Signature();
                if (signature == _signature)
                {
                    return;
                }

                _signature = signature;
                _accommodations.Clear();
                _lots.Clear();
                _venues.Clear();
                var places = new List<NetworkPlace>();
                foreach (var a in _s.Apartments.All)
                {
                    var r = new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Apartment, a.Id);
                    var name = _s.Facts.For(r)?.Name ?? "Apartment";
                    var budgets = a.Design.Variant == Mogul.Simulation.Accommodation.Apartments.ApartmentVariant.Luxurious
                        ? BudgetMix.Luxurious
                        : BudgetMix.Regular;
                    _accommodations.Add(new VisitorHome(VisitorHomeKind.Apartment, a.Id, a.Centre, a.Design.MaxGuests, _s.NightlyValueOf(r), name, budgets));
                    places.Add(new NetworkPlace(NetworkPlaceKind.Apartment, a.Id, a.Centre, name));
                }

                // Chalets, guesthouses and hostels (game-play-chalets-guesthouses-hostels design §5): capacity counts as beds.
                foreach (var l in _s.Lodging.All)
                {
                    var r = new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Lodging, l.Id);
                    var name = _s.Facts.For(r)?.Name ?? "Lodging";
                    var design = l.Design;
                    _accommodations.Add(new VisitorHome(VisitorHomeKind.Lodging, l.Id, l.Centre, design.Guests, _s.NightlyValueOf(r), name, design.BudgetMix));
                    places.Add(new NetworkPlace(NetworkPlaceKind.Lodging, l.Id, l.Centre, name));
                }

                foreach (var h in _s.Hotels.All)
                {
                    var r = new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Hotel, h.Id);
                    var name = _s.Facts.For(r)?.Name ?? "Hotel";
                    var at = h.Position ?? float2.zero;
                    var budgets = h.Design.Variant == HotelVariant.Luxurious ? BudgetMix.Luxurious : BudgetMix.Regular;
                    _accommodations.Add(new VisitorHome(VisitorHomeKind.Hotel, h.Id, at, h.MaxGuests, _s.NightlyValueOf(r), name, budgets));
                    if (h.Position.HasValue)
                    {
                        places.Add(new NetworkPlace(NetworkPlaceKind.Hotel, h.Id, at, name));
                    }
                }

                foreach (var v in _s.Venues.All)
                {
                    if (!v.Position.HasValue)
                    {
                        continue;
                    }

                    var r = new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Venue, v.Id);
                    var name = _s.Facts.For(r)?.Name ?? "Venue";
                    var design = v.Design;
                    var slopeside = design.PlacementClass == Mogul.Simulation.Services.FoodAndDrink.VenuePlacementClass.Slopeside;
                    var partySlopes = slopeside ? _s.PartySlopes.Of(v) : null;
                    _venues.Add(new VisitorVenue(v.Id, v.Position.Value, name, design, _s.Prices.VenueSpendPerVisit(v.DesignId),
                        !slopeside || partySlopes.Count > 0, partySlopes, v.YawDegrees));
                    places.Add(new NetworkPlace(NetworkPlaceKind.Venue, v.Id, v.Position.Value, name));
                }

                foreach (var p in _s.ParkingLots.All)
                {
                    var name = p.Type.Name + " " + p.Id;
                    if (_s.ParkingLots.IsConnected(p.Id)) // only lots by a road take day visitors (design D4)
                    {
                        _lots.Add(new VisitorHome(VisitorHomeKind.ParkingLot, p.Id, p.Entrance, p.Capacity, 0.0, name));
                    }

                    places.Add(new NetworkPlace(NetworkPlaceKind.ParkingLot, p.Id, p.Entrance, name));
                }

                var capacity = new Dictionary<int, (float Capacity, float Speed, NetworkLiftKind Kind)>();
                foreach (var l in _s.Lifts.TowLifts) capacity[l.Id] = (l.Capacity, l.State.TargetSpeed, NetworkLiftKind.Tow);
                foreach (var l in _s.Lifts.ChairLifts) capacity[l.Id] = (l.Capacity, l.State.TargetSpeed, NetworkLiftKind.Chair);
                foreach (var l in _s.Lifts.DetachableLifts) capacity[l.Id] = (l.Capacity, l.State.TargetSpeed, NetworkLiftKind.Detachable);
                foreach (var l in _s.Lifts.CableCars) capacity[l.Id] = (l.Capacity, l.Figures.Length / l.Figures.TravelTime, NetworkLiftKind.CableCar);
                var lifts = new List<NetworkLift>();
                var gondolaNames = new Dictionary<int, string>();
                foreach (var end in _s.LiftEnds())
                {
                    if (_s.Lifts.FindGondolaLift(end.LiftId) != null)
                    {
                        gondolaNames[end.LiftId] = end.Name;
                        continue;
                    }

                    capacity.TryGetValue(end.LiftId, out var c);
                    lifts.Add(new NetworkLift(end.LiftId, end.Name, end.Entrance, end.Exit, c.Capacity, c.Speed, c.Kind));
                }

                // A gondola joins as one lift per leg, up and down (gondola design §6); a stopped gondola has none, and
                // its cabins start empty when it runs again (its riders were set down when its legs went).
                foreach (var g in _s.Lifts.GondolaLifts)
                {
                    if (!g.State.Running)
                    {
                        _loads.Remove(g.Id);
                        foreach (var leg in Mogul.Simulation.Lifts.Gondola.GondolaLegs.IdsOf(g))
                        {
                            _carriers.Remove(leg);
                        }

                        continue;
                    }

                    gondolaNames.TryGetValue(g.Id, out var name);
                    foreach (var (from, to) in Mogul.Simulation.Lifts.Gondola.GondolaLegs.Of(g.StationCount))
                    {
                        lifts.Add(new NetworkLift(Mogul.Simulation.Lifts.Gondola.GondolaLegs.Id(g.Id, from, to), name,
                            Mogul.Simulation.Lifts.Gondola.GondolaLegs.StationPoint(g.Line, from),
                            Mogul.Simulation.Lifts.Gondola.GondolaLegs.StationPoint(g.Line, to), g.Capacity, g.State.TargetSpeed,
                            NetworkLiftKind.Gondola, g.Id, from, to, to < from));
                    }
                }

                var regions = _s.Regions;
                System.Func<float2, bool> inValley = regions == null ? null
                    : p => regions.Classify(p.x, p.y) == Mogul.Simulation.Terrain.Generation.MapRegion.Valley;
                var stops = new List<NetworkStop>();
                foreach (var st in _s.Shuttle.Stops)
                {
                    stops.Add(new NetworkStop(st.Id, st.Centre, st.Name));
                }

                var buses = new List<NetworkBusEdge>();
                foreach (var ln in _s.Shuttle.Lines)
                {
                    for (var i = 0; i < ln.StopIds.Count; i++)
                    {
                        for (var j = 0; j < ln.StopIds.Count; j++)
                        {
                            if (i != j)
                            {
                                var along = ln.StopOffsets[j] - ln.StopOffsets[i];
                                buses.Add(new NetworkBusEdge(ln.Id, ln.StopIds[i], ln.StopIds[j], ln.RideSeconds(i, j), along > 0f ? along : along + ln.LoopLength));
                            }
                        }
                    }
                }

                _network = ResortNetworkBuilder.Build(lifts, new SlopeNetworkSource(_s.SlopeNetwork, _s.Grooming.CurrentColour,
                    (id, colour) => Mogul.Simulation.Grooming.GroomingRules.CurrentColour(colour, _s.Grooming.MogulLevel(id))), places, inValley, _s.VisitorTuning,
                    stops, buses);
            }
        }
    }
}