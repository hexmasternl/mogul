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
    }

    /// <summary>A day visitor group's car (design D5): it follows a polyline and does not meet other vehicles.</summary>
    public sealed class Car
    {
        public int GroupId;
        public int LotId;

        /// <summary>The bay the car parks in (-1 when the lot was full: it stands at the entrance).</summary>
        public int Bay = -1;

        public CarState State;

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

    /// <summary>
    /// The cars of day visitor groups (game-play-parking-roads-shuttle task 3.1): each group's car leaves the map edge in
    /// time for the group to step out at its arrival time (never before 06:00), drives the roads to a free bay of its
    /// lot and parks, and drives back to the map edge once the whole group has left. Stepped on game time.
    /// </summary>
    public sealed class CarSystem
    {
        private readonly List<Car> _cars = new List<Car>();

        public IReadOnlyList<Car> Cars => _cars;

        public void Clear() => _cars.Clear();

        public Car OfGroup(int groupId) => _cars.Find(c => c.GroupId == groupId && c.State != CarState.DrivingOut);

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

        /// <summary>The lowest bay of the lot no car holds (-1 when all are taken).</summary>
        public int FreeBay(BuiltParkingLot lot)
        {
            var taken = new HashSet<int>();
            foreach (var c in _cars)
            {
                if (c.LotId == lot.Id && c.State != CarState.DrivingOut)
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

        /// <summary>The way in: map edge along the roads to the lot, then to the entrance and the bay.</summary>
        public static List<float2> RouteIn(RoadNetwork roads, BuiltParkingLot lot, int bay, out float roadLength)
        {
            var route = roads.Route(roads.MapEdgePoint, lot.RoadEnd) ?? new List<float2> { roads.MapEdgePoint };
            route.Add(lot.RoadEnd);
            roadLength = RoadNetwork.LengthOf(route);
            route.Add(lot.Entrance);
            route.Add(bay >= 0 ? lot.BayPosition(bay) : lot.Entrance);
            return route;
        }

        /// <summary>Seconds a car needs for a route with <paramref name="roadLength"/> metres of road.</summary>
        public static double DriveSeconds(float routeLength, float roadLength) =>
            roadLength / InfrastructureTuning.CarRoadSpeed + math.max(0f, routeLength - roadLength) / InfrastructureTuning.CarLotSpeed;

        /// <summary>Adds a car for a group that is already in the lot (older saves, development spawns).</summary>
        public Car Park(RoadNetwork roads, BuiltParkingLot lot, int groupId)
        {
            var bay = FreeBay(lot);
            var car = new Car { GroupId = groupId, LotId = lot.Id, Bay = bay, State = CarState.Parked };
            car.Route = RouteIn(roads, lot, bay, out car.RoadLength);
            car.Along = car.RouteLength;
            _cars.Add(car);
            return car;
        }

        /// <summary>Restores a saved car, its route laid again from the roads and lot.</summary>
        public Car Restore(RoadNetwork roads, BuiltParkingLot lot, int groupId, int bay, CarState state, float along)
        {
            var car = new Car { GroupId = groupId, LotId = lot.Id, Bay = bay, State = state, Along = along };
            car.Route = RouteIn(roads, lot, bay, out car.RoadLength);
            if (state == CarState.DrivingOut)
            {
                car.Route.Reverse();
                car.RoadLength = car.RouteLength - car.RoadLength;
            }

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
            foreach (var group in registry.Groups)
            {
                if (group == null || group.Kind != VisitorKind.DayVisitor || group.HomeKind != VisitorHomeKind.ParkingLot || OfGroup(group.Id) != null)
                {
                    continue;
                }

                var lot = lots.Find(group.HomeId);
                if (lot == null)
                {
                    continue;
                }

                if (group.HasArrived)
                {
                    Park(roads, lot, group.Id);
                    continue;
                }

                var bay = FreeBay(lot);
                var route = RouteIn(roads, lot, bay, out var roadLength);
                var length = RoadNetwork.LengthOf(route);
                var drive = DriveSeconds(length, roadLength);
                var earliest = VisitorSystem.At(VisitorSystem.DayOf((long)group.ArriveAt), InfrastructureTuning.EarliestCarHour);
                var spawn = math.max(group.ArriveAt - drive, earliest);
                if (spawn > now)
                {
                    continue;
                }

                if (spawn + drive > group.ArriveAt)
                {
                    group.ArriveAt = spawn + drive; // the drive needs longer than the time since 06:00: the group is a little late
                }

                var car = new Car { GroupId = group.Id, LotId = lot.Id, Bay = bay, State = CarState.DrivingIn, Route = route, RoadLength = roadLength };
                _cars.Add(car);
                fresh.Add(car);
                Advance(car, (float)(now - spawn));
            }

            for (var i = _cars.Count - 1; i >= 0; i--)
            {
                var car = _cars[i];
                if (fresh.Contains(car))
                {
                    continue;
                }

                var group = registry.FindGroup(car.GroupId);
                if (car.State == CarState.DrivingIn)
                {
                    Advance(car, dt);
                }
                else if (car.State == CarState.Parked && (group == null || group.Kind != VisitorKind.DayVisitor))
                {
                    // The whole group has left: the car leaves its bay and drives to the map edge.
                    car.State = CarState.DrivingOut;
                    car.Route.Reverse();
                    car.RoadLength = car.RouteLength - car.RoadLength;
                    car.Along = 0f;
                }
                else if (car.State == CarState.DrivingOut)
                {
                    Advance(car, dt);
                    if (car.Along >= car.RouteLength - 0.05f)
                    {
                        _cars.RemoveAt(i);
                    }
                }
            }
        }

        private static void Advance(Car car, float seconds)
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
            }
        }
    }
}
