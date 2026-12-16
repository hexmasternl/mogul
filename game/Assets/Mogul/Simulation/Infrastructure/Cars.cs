using System;
using System.Collections.Generic;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;

namespace Mogul.Simulation.Infrastructure
{
    public enum CarState
    {
        DrivingIn = 0,
        Parked = 1,
        DrivingOut = 2,

        /// <summary>No lot had room: the car drives along the main road to its other end (game-play-main-road-cars D4).</summary>
        DrivingThrough = 3,

        /// <summary>
        /// The parking fee was more than its visitors would pay: the car drives to the end of the lot's entry road, turns
        /// and leaves at a main road end (game-play-parking-lot-upgrade D6). No bay is reserved.
        /// </summary>
        TurningAway = 4,
    }

    /// <summary>The car types (game-play-main-road-cars design D5): two small ones for up to 4 visitors, a van for up to 8.</summary>
    public enum CarModel
    {
        Hatchback = 0,
        Estate = 1,
        Van = 2,
    }

    /// <summary>Seats and the choice of a model for a group.</summary>
    public static class CarModels
    {
        public static readonly CarModel[] Small = { CarModel.Hatchback, CarModel.Estate };
        public static readonly CarModel[] Large = { CarModel.Van };

        public static int SeatsOf(CarModel model) => model == CarModel.Van ? 8 : 4;

        public static bool IsLarge(CarModel model) => SeatsOf(model) > 4;

        /// <summary>A model for a group of <paramref name="groupSize"/>: a random small one up to 4, a random large one above.</summary>
        public static CarModel For(int groupSize, uint draw)
        {
            var list = groupSize > 4 ? Large : Small;
            return list[draw % (uint)list.Length];
        }
    }

    /// <summary>
    /// A car's random looks and road ends (design D4, D5): drawn from the game's seed by the group's id, so a reloaded game
    /// gives the same group the same car, colour and ends without saving a random state.
    /// </summary>
    public readonly struct CarDraw
    {
        private const uint Salt = 0x6361725fu; // "car_"

        public CarDraw(int groupId, int groupSize)
        {
            var seed = math.hash(new uint2((uint)groupId, Salt));
            var random = new Unity.Mathematics.Random(seed == 0 ? 1u : seed);
            EntryEnd = random.NextInt(2);
            Model = CarModels.For(groupSize, random.NextUInt());
            Colour = random.NextInt(InfrastructureTuning.CarPaletteSize);
            ExitEnd = random.NextInt(2);
        }

        /// <summary>0: the main road's west end, 1: its south end.</summary>
        public int EntryEnd { get; }

        public CarModel Model { get; }

        /// <summary>An index into the car palette.</summary>
        public int Colour { get; }

        public int ExitEnd { get; }
    }

    /// <summary>A day visitor group's car (design D5): it follows a polyline and does not meet other vehicles.</summary>
    public sealed class Car
    {
        public int GroupId;

        /// <summary>The lot it parks at (-1 while driving through).</summary>
        public int LotId = -1;

        /// <summary>The bay the car parks in (-1 when the lot was full: it stands at the entrance).</summary>
        public int Bay = -1;

        public CarState State;

        public CarModel Model;

        /// <summary>An index into the car palette (<see cref="InfrastructureTuning.CarPaletteSize"/> colours).</summary>
        public int Colour;

        /// <summary>The main road end it entered at (0 west, 1 south).</summary>
        public int EntryEnd;

        /// <summary>The main road end it leaves at (0 west, 1 south).</summary>
        public int ExitEnd;

        /// <summary>Metres along <see cref="Route"/>.</summary>
        public float Along;

        /// <summary>The road part of the route (m); the rest is inside the lot at walking pace.</summary>
        public float RoadLength;

        public List<float2> Route = new List<float2>();

        public float RouteLength => RoadNetwork.LengthOf(Route);

        public float2 Position => RoadNetwork.PointAlong(Route, Along);

        /// <summary>The heading at the car (unit vector; +Z when standing still).</summary>
        public float2 Heading
        {
            get
            {
                var a = RoadNetwork.PointAlong(Route, Along - 1f);
                var b = RoadNetwork.PointAlong(Route, Along + 1f);
                return math.lengthsq(b - a) > 1e-6f ? math.normalize(b - a) : new float2(0f, 1f);
            }
        }
    }

    /// <summary>Why a car drove through.</summary>
    public enum DriveThroughReason
    {
        /// <summary>No parking lot is connected to the roads (or there is none).</summary>
        NoLot,

        /// <summary>Every connected lot is full.</summary>
        Full,

        /// <summary>A lot had room but the parking fee was more than the visitors would pay (game-play-parking-lot-upgrade D6).</summary>
        Fee,
    }

    /// <summary>A car that found no lot with room, with the group it carried (removed by the handler).</summary>
    public readonly struct DriveThrough
    {
        public DriveThrough(Car car, VisitorGroup group, DriveThroughReason reason, BuiltParkingLot fullLot)
        {
            Car = car;
            Group = group;
            Reason = reason;
            FullLot = fullLot;
        }

        public Car Car { get; }

        public VisitorGroup Group { get; }

        public DriveThroughReason Reason { get; }

        /// <summary>The full connected lot nearest by road to the car's entry end (null with <see cref="DriveThroughReason.NoLot"/>).</summary>
        public BuiltParkingLot FullLot { get; }
    }

    /// <summary>
    /// The cars of day visitor groups (game-play-parking-roads-shuttle task 3.1, game-play-main-road-cars D4): each group's
    /// car enters at a random end of the main road in time for the group to step out at its arrival time (never before
    /// 06:00). When it enters it picks the connected lot with room nearest by road and reserves a bay there; with none it
    /// drives through to the other end. Once the whole group has left, it drives to a random end. Stepped on game time.
    /// </summary>
    public sealed class CarSystem
    {
        private readonly List<Car> _cars = new List<Car>();

        public IReadOnlyList<Car> Cars => _cars;

        /// <summary>Raised when a car enters and finds no lot with room; the handler turns its group away.</summary>
        public event Action<DriveThrough> DroveThrough;

        /// <summary>Raised when a car reaches its bay; the handler books the parking fee (game-play-parking-lot-upgrade D7).</summary>
        public event Action<Car> Parked;

        /// <summary>The parking fee cars check on entering (null: parking is free and every car accepts).</summary>
        public ParkingFees Fees { get; set; }

        /// <summary>The number of built lifts of any type, counted when a car enters (for the willingness to pay).</summary>
        public Func<int> LiftCount { get; set; }

        public void Clear()
        {
            _cars.Clear();
            _order = null;
        }

        /// <summary>Takes every car of lot <paramref name="lotId"/> out of the system (its lot is demolished) and returns them.</summary>
        public List<Car> TakeCarsOf(int lotId)
        {
            var taken = _cars.FindAll(c => c.LotId == lotId);
            _cars.RemoveAll(c => c.LotId == lotId);
            _order = null;
            return taken;
        }

        public Car OfGroup(int groupId) => _cars.Find(c => c.GroupId == groupId && c.State != CarState.DrivingOut && c.State != CarState.DrivingThrough
                                                         && c.State != CarState.TurningAway);

        /// <summary>Cars parked (or parking) at a lot now.</summary>
        public int ParkedAt(int lotId)
        {
            var n = 0;
            foreach (var c in _cars)
            {
                n += c.LotId == lotId && c.State == CarState.Parked ? 1 : 0;
            }

            return n;
        }

        /// <summary>The lowest bay of the lot no car holds or has reserved (-1 when all are taken).</summary>
        public int FreeBay(BuiltParkingLot lot)
        {
            var taken = new HashSet<int>();
            foreach (var c in _cars)
            {
                if (c.LotId == lot.Id && (c.State == CarState.DrivingIn || c.State == CarState.Parked))
                {
                    taken.Add(c.Bay);
                }
            }

            for (var i = 0; i < lot.Spaces; i++)
            {
                if (!taken.Contains(i))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// The way in: from <paramref name="from"/> (a map edge) along the roads to the end of the lot's entry road, along
        /// the entry road and up the ramp to the entrance, then in straight legs along the lot's centre line and the row's
        /// front line into the bay (game-play-parking-lot-upgrade D2, D3; game-play-parked-car-bays D3).
        /// </summary>
        public static List<float2> RouteIn(RoadNetwork roads, float2 from, BuiltParkingLot lot, int bay, out float roadLength)
        {
            var route = roads.Route(from, lot.EntryRoadEnd) ?? new List<float2> { from };
            route.Add(lot.EntryRoadEnd);
            roadLength = RoadNetwork.LengthOf(route);
            route.AddRange(lot.InLotRoute(bay));
            return route;
        }

        /// <summary>The way in from the main road's west end.</summary>
        public static List<float2> RouteIn(RoadNetwork roads, BuiltParkingLot lot, int bay, out float roadLength) =>
            RouteIn(roads, roads.MapEdgePoint, lot, bay, out roadLength);

        /// <summary>The way out: from the bay to the entrance, the lot's road end and along the roads to <paramref name="to"/>.</summary>
        public static List<float2> RouteOut(RoadNetwork roads, BuiltParkingLot lot, int bay, float2 to, out float lotLength)
        {
            var route = RouteIn(roads, to, lot, bay, out var roadLength);
            lotLength = RoadNetwork.LengthOf(route) - roadLength;
            route.Reverse();
            return route;
        }

        /// <summary>
        /// A fee drive-on's way (game-play-parking-lot-upgrade D6): along the roads from <paramref name="from"/> to the end
        /// of the lot's entry road, a turn there, and along the roads to <paramref name="to"/> (a main road end).
        /// </summary>
        public static List<float2> TurnRoute(RoadNetwork roads, float2 from, BuiltParkingLot lot, float2 to)
        {
            var route = roads.Route(from, lot.EntryRoadEnd) ?? new List<float2> { from };
            route.Add(lot.EntryRoadEnd);
            var back = roads.Route(lot.EntryRoadEnd, to) ?? new List<float2> { lot.EntryRoadEnd, to };
            foreach (var p in back)
            {
                if (math.distancesq(route[route.Count - 1], p) > 1e-6f)
                {
                    route.Add(p);
                }
            }

            if (math.distancesq(route[route.Count - 1], to) > 1e-6f)
            {
                route.Add(to);
            }

            return route;
        }

        /// <summary>The main road from end <paramref name="entry"/> to its other end (a car driving through).</summary>
        public static List<float2> Through(RoadNetwork roads, int entry)
        {
            var main = roads.MainRoad;
            if (main == null)
            {
                return new List<float2> { roads.MapEdgePoint };
            }

            var points = new List<float2>(main.Points);
            if (entry == 1)
            {
                points.Reverse();
            }

            return points;
        }

        /// <summary>Seconds a car needs for a route with <paramref name="roadLength"/> metres of road.</summary>
        public static double DriveSeconds(float routeLength, float roadLength) =>
            roadLength / InfrastructureTuning.CarRoadSpeed + math.max(0f, routeLength - roadLength) / InfrastructureTuning.CarLotSpeed;

        /// <summary>Adds a car for a group that is already in the lot (older saves, development spawns).</summary>
        public Car Park(RoadNetwork roads, BuiltParkingLot lot, int groupId, int groupSize = 4)
        {
            var draw = new CarDraw(groupId, groupSize);
            var bay = FreeBay(lot);
            var car = new Car
            {
                GroupId = groupId, LotId = lot.Id, Bay = bay, State = CarState.Parked, Model = draw.Model, Colour = draw.Colour,
                EntryEnd = draw.EntryEnd, ExitEnd = draw.ExitEnd,
            };
            car.Route = RouteIn(roads, roads.MapEdgePointOf(car.EntryEnd), lot, bay, out car.RoadLength);
            car.Along = car.RouteLength;
            _cars.Add(car);
            return car;
        }

        /// <summary>Restores a saved car, its route laid again from the roads and lot (null lot: driving through).</summary>
        public Car Restore(RoadNetwork roads, BuiltParkingLot lot, int groupId, int bay, CarState state, float along,
            CarModel model, int colour, int entryEnd, int exitEnd)
        {
            var car = new Car
            {
                GroupId = groupId, LotId = lot?.Id ?? -1, Bay = bay, State = state, Along = along, Model = model,
                Colour = math.clamp(colour, 0, InfrastructureTuning.CarPaletteSize - 1), EntryEnd = entryEnd, ExitEnd = exitEnd,
            };
            if (state == CarState.DrivingThrough || lot == null)
            {
                car.State = CarState.DrivingThrough;
                car.LotId = -1;
                car.Route = Through(roads, entryEnd);
                car.RoadLength = car.RouteLength;
            }
            else if (state == CarState.TurningAway)
            {
                car.Bay = -1;
                car.Route = TurnRoute(roads, roads.MapEdgePointOf(entryEnd), lot, roads.MapEdgePointOf(exitEnd));
                car.RoadLength = car.RouteLength;
            }
            else if (state == CarState.DrivingOut)
            {
                car.Route = RouteOut(roads, lot, bay, roads.MapEdgePointOf(exitEnd), out var lotLength);
                car.RoadLength = lotLength; // driving out starts inside the lot: the first metres are lot metres
            }
            else
            {
                car.Route = RouteIn(roads, roads.MapEdgePointOf(entryEnd), lot, bay, out car.RoadLength);
            }

            // game-play-parked-car-bays D4: the route is laid again, so a parked car stands at its end (its bay, facing the
            // back edge) and a moving car keeps its place, clamped to the new route.
            car.Along = car.State == CarState.Parked ? car.RouteLength : math.clamp(car.Along, 0f, car.RouteLength);
            _cars.Add(car);
            return car;
        }

        /// <summary>Moves the cars from <paramref name="before"/> to <paramref name="now"/> (game seconds).</summary>
        public void Step(RoadNetwork roads, ParkingLotRegistry lots, VisitorRegistry registry, long before, long now)
        {
            if (now <= before || roads == null || lots == null || registry == null)
            {
                return;
            }

            var dt = (float)(now - before);
            var fresh = new HashSet<Car>(); // cars that start this step move only from their start time
            List<DriveThrough> through = null;
            List<Car> parked = null;
            LotOrder order = null;
            foreach (var group in registry.Groups)
            {
                if (group == null || group.Kind != VisitorKind.DayVisitor || group.HomeKind != VisitorHomeKind.ParkingLot || OfGroup(group.Id) != null)
                {
                    continue;
                }

                if (group.HasArrived)
                {
                    var home = lots.Find(group.HomeId);
                    if (home != null)
                    {
                        Park(roads, home, group.Id, group.Members.Count);
                    }

                    continue;
                }

                var draw = new CarDraw(group.Id, group.Members.Count);
                var entry = roads.MapEdgePointOf(draw.EntryEnd);
                order ??= Order(roads, lots);

                // The planned drive: to the group's lot when it already has one (development spawns, tests), else to the
                // nearest connected lot from this end, else halfway along the main road.
                var preset = group.HomeId >= 0 ? lots.Find(group.HomeId) : null;
                if (group.HomeId >= 0 && preset == null)
                {
                    continue; // its lot is gone
                }

                double drive;
                if (preset != null)
                {
                    var plannedRoute = RouteIn(roads, entry, preset, 0, out var plannedRoad);
                    drive = DriveSeconds(RoadNetwork.LengthOf(plannedRoute), plannedRoad);
                }
                else
                {
                    drive = order.PlannedDriveSeconds(draw.EntryEnd);
                }

                var earliest = VisitorSystem.At(VisitorSystem.DayOf((long)group.ArriveAt), InfrastructureTuning.EarliestCarHour);
                var spawn = math.max(group.ArriveAt - drive, earliest);
                if (spawn > now)
                {
                    continue;
                }

                var car = new Car { GroupId = group.Id, Model = draw.Model, Colour = draw.Colour, EntryEnd = draw.EntryEnd, ExitEnd = draw.ExitEnd };
                var lot = preset;
                var bay = -1;
                if (lot != null)
                {
                    bay = FreeBay(lot);
                }
                else
                {
                    // Design D4: the connected lot with room nearest by road from the entry end; the bay is reserved now.
                    foreach (var candidate in order.From(draw.EntryEnd))
                    {
                        var free = FreeBay(candidate);
                        if (free >= 0 && DayVisitorsAt(registry, candidate.Id, group.StayStartDay) + group.Members.Count <= candidate.Capacity)
                        {
                            lot = candidate;
                            bay = free;
                            break;
                        }
                    }
                }

                // game-play-parking-lot-upgrade D6: a lot with room was found (checked first), but the fee is more than
                // the group will pay. No bay is reserved; the car turns at the end of the lot's entry road.
                if (lot != null && preset == null && Fees != null
                    && !Fees.Accepts(LiftCount?.Invoke() ?? 0, group.Tolerance > 0f ? group.Tolerance : 1f))
                {
                    car.State = CarState.TurningAway;
                    car.LotId = lot.Id;
                    car.Bay = -1;
                    car.Route = TurnRoute(roads, entry, lot, roads.MapEdgePointOf(draw.ExitEnd));
                    car.RoadLength = car.RouteLength;
                    (through ??= new List<DriveThrough>()).Add(new DriveThrough(car, group, DriveThroughReason.Fee, lot));
                }
                else if (lot == null)
                {
                    car.State = CarState.DrivingThrough;
                    car.Route = Through(roads, draw.EntryEnd);
                    car.RoadLength = car.RouteLength;
                    var reason = order.AnyConnected ? DriveThroughReason.Full : DriveThroughReason.NoLot;
                    (through ??= new List<DriveThrough>()).Add(new DriveThrough(car, group, reason, order.Nearest(draw.EntryEnd)));
                }
                else
                {
                    group.HomeId = lot.Id;
                    car.LotId = lot.Id;
                    car.Bay = bay;
                    car.State = CarState.DrivingIn;
                    car.Route = RouteIn(roads, entry, lot, bay, out car.RoadLength);
                    var actual = DriveSeconds(car.RouteLength, car.RoadLength);
                    if (spawn + actual > group.ArriveAt)
                    {
                        group.ArriveAt = spawn + actual; // the drive needs longer than planned: the group is a little late
                    }
                }

                _cars.Add(car);
                fresh.Add(car);
                if (Advance(car, (float)(now - spawn)))
                {
                    (parked ??= new List<Car>()).Add(car);
                }
            }

            for (var i = _cars.Count - 1; i >= 0; i--)
            {
                var car = _cars[i];
                if (fresh.Contains(car))
                {
                    if ((car.State == CarState.DrivingThrough || car.State == CarState.TurningAway) && car.Along >= car.RouteLength - 0.05f)
                    {
                        _cars.RemoveAt(i);
                    }

                    continue;
                }

                if (car.State == CarState.DrivingIn)
                {
                    if (Advance(car, dt))
                    {
                        (parked ??= new List<Car>()).Add(car); // it reached its bay this step: it pays the fee
                    }
                }
                else if (car.State == CarState.Parked)
                {
                    var group = registry.FindGroup(car.GroupId);
                    if (group == null || group.Kind != VisitorKind.DayVisitor)
                    {
                        // The whole group has left: the car leaves its bay and drives to a random end of the main road.
                        var lot = lots.Find(car.LotId);
                        car.State = CarState.DrivingOut;
                        if (lot != null)
                        {
                            car.Route = RouteOut(roads, lot, car.Bay, roads.MapEdgePointOf(car.ExitEnd), out var lotLength);
                            car.RoadLength = lotLength;
                        }
                        else
                        {
                            car.Route.Reverse();
                            car.RoadLength = car.RouteLength - car.RoadLength;
                        }

                        car.Along = 0f;
                    }
                }
                else if (car.State == CarState.DrivingOut || car.State == CarState.DrivingThrough || car.State == CarState.TurningAway)
                {
                    Advance(car, dt);
                    if (car.Along >= car.RouteLength - 0.05f)
                    {
                        _cars.RemoveAt(i);
                    }
                }
            }

            if (parked != null)
            {
                foreach (var car in parked)
                {
                    Parked?.Invoke(car);
                }
            }

            if (through != null)
            {
                foreach (var t in through)
                {
                    DroveThrough?.Invoke(t);
                }
            }
        }

        /// <summary>The day visitors who chose <paramref name="lotId"/> for <paramref name="day"/>.</summary>
        private static int DayVisitorsAt(VisitorRegistry registry, int lotId, long day)
        {
            var n = 0;
            foreach (var g in registry.Groups)
            {
                if (g != null && g.Kind == VisitorKind.DayVisitor && g.HomeId == lotId && g.StayStartDay == day)
                {
                    n += g.Members.Count;
                }
            }

            return n;
        }

        /// <summary>Moves a car along its route; true when it reached its bay in this call.</summary>
        private static bool Advance(Car car, float seconds)
        {
            var length = car.RouteLength;
            var lotFirst = car.State == CarState.DrivingOut; // driving out starts inside the lot
            while (seconds > 1e-4f && car.Along < length)
            {
                var inLot = lotFirst ? car.Along < car.RoadLength : car.Along >= car.RoadLength;
                var speed = inLot ? InfrastructureTuning.CarLotSpeed : InfrastructureTuning.CarRoadSpeed;
                var boundary = lotFirst
                    ? (inLot ? car.RoadLength : length)
                    : (inLot ? length : car.RoadLength);
                var step = math.min(seconds * speed, boundary - car.Along);
                if (step <= 1e-5f)
                {
                    car.Along = boundary;
                    continue;
                }

                car.Along += step;
                seconds -= step / speed;
            }

            if (car.Along >= length - 0.05f && car.State == CarState.DrivingIn)
            {
                car.Along = length;
                car.State = CarState.Parked;
                return true;
            }

            return false;
        }

        private LotOrder _order;
        private long _orderKey = long.MinValue;

        /// <summary>The lot order, worked out again only when the roads, the lots or their connections changed.</summary>
        private LotOrder Order(RoadNetwork roads, ParkingLotRegistry lots)
        {
            long key = roads.Nodes.Count * 7919L + roads.Edges.Count * 104729L + lots.Count;
            foreach (var lot in lots.All)
            {
                key = key * 31 + lot.Id * 2 + (lots.IsConnected(lot.Id) ? 1 : 0);
                key = key * 31 + (long)math.round(lot.Centre.x) * 3 + (long)math.round(lot.Centre.y);
            }

            if (_order == null || key != _orderKey || !ReferenceEquals(_order.Roads, roads))
            {
                _order = new LotOrder(roads, lots);
                _orderKey = key;
            }

            return _order;
        }

        /// <summary>The connected lots ordered by road distance from each main road end.</summary>
        private sealed class LotOrder
        {
            private readonly List<BuiltParkingLot>[] _byEnd = { new List<BuiltParkingLot>(), new List<BuiltParkingLot>() };
            private readonly double[] _plannedDrive = new double[2];

            public RoadNetwork Roads { get; }

            /// <summary>Seconds to the nearest connected lot from <paramref name="end"/>, or halfway along the main road without one.</summary>
            public double PlannedDriveSeconds(int end) => _plannedDrive[math.clamp(end, 0, 1)];

            public LotOrder(RoadNetwork roads, ParkingLotRegistry lots)
            {
                Roads = roads;
                for (var end = 0; end < 2; end++)
                {
                    var from = roads.MapEdgePointOf(end);
                    var ranked = new List<(float Distance, BuiltParkingLot Lot, float2 RoadEnd)>();
                    foreach (var lot in lots.All)
                    {
                        if (!lots.IsConnected(lot.Id))
                        {
                            continue;
                        }

                        var route = roads.Route(from, lot.EntryRoadEnd);
                        if (route != null)
                        {
                            ranked.Add((RoadNetwork.LengthOf(route), lot, route.Count > 0 ? route[route.Count - 1] : from));
                        }
                    }

                    ranked.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Lot.Id.CompareTo(b.Lot.Id));
                    foreach (var r in ranked)
                    {
                        _byEnd[end].Add(r.Lot);
                    }

                    if (ranked.Count > 0)
                    {
                        var lot = ranked[0].Lot;
                        // The roads up to the end of the entry road (with the step from the road onto it), the entry road and
                        // the straight in-lot legs to bay 0 (game-play-parked-car-bays D5), exactly as RouteIn lays them.
                        var road = ranked[0].Distance + math.distance(ranked[0].RoadEnd, lot.EntryRoadEnd);
                        var inLot = math.distance(lot.EntryRoadEnd, lot.Entrance) + RoadNetwork.LengthOf(lot.InLotRoute(0));
                        _plannedDrive[end] = DriveSeconds(road + inLot, road);
                    }
                    else
                    {
                        _plannedDrive[end] = RoadNetwork.LengthOf(Through(roads, end)) * 0.5f / InfrastructureTuning.CarRoadSpeed;
                    }
                }
            }

            public bool AnyConnected => _byEnd[0].Count > 0 || _byEnd[1].Count > 0;

            public IReadOnlyList<BuiltParkingLot> From(int end) => _byEnd[math.clamp(end, 0, 1)];

            public BuiltParkingLot Nearest(int end) => From(end).Count > 0 ? From(end)[0] : null;
        }
    }
}
