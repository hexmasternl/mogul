using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Grooming
{
    /// <summary>A mechanic who is free to drive a groomer at 19:00 (game-play-mechanic-pool design §2).</summary>
    public readonly struct FreeMechanic
    {
        public FreeMechanic(int id, int homeGarageId, float2 position, float2 home, bool atHome)
        {
            Id = id;
            HomeGarageId = homeGarageId;
            Position = position;
            Home = home;
            AtHome = atHome;
        }

        public int Id { get; }

        public int HomeGarageId { get; }

        /// <summary>Where the mechanic is at 19:00 (map X/Z).</summary>
        public float2 Position { get; }

        /// <summary>Where the mechanic's snowmobile parks at their home garage (map X/Z).</summary>
        public float2 Home { get; }

        /// <summary>Idle at the home garage (not riding back to it).</summary>
        public bool AtHome { get; }
    }

    /// <summary>
    /// The mechanic driving groomer <see cref="Index"/> of garage <see cref="GarageId"/> tonight: where they set off on
    /// their snowmobile, when the groomer is ready and how long the ride back to their home garage takes.
    /// </summary>
    public sealed class GroomerDriver
    {
        public GroomerDriver(int mechanicId, int homeGarageId, int garageId, int index, float2 from, float2 groomerHome, float2 mechanicHome,
            double rideInSeconds, double rideBackSeconds)
        {
            MechanicId = mechanicId;
            HomeGarageId = homeGarageId;
            GarageId = garageId;
            Index = index;
            From = from;
            GroomerHome = groomerHome;
            MechanicHome = mechanicHome;
            RideInSeconds = rideInSeconds;
            RideBackSeconds = rideBackSeconds;
        }

        public int MechanicId { get; }

        public int HomeGarageId { get; }

        /// <summary>The garage of the driven groomer.</summary>
        public int GarageId { get; }

        public int Index { get; }

        /// <summary>Where the snowmobile ride to the groomer starts (the mechanic's place at 19:00).</summary>
        public float2 From { get; }

        /// <summary>The groomer's forecourt spot, where the ride in ends and the ride back starts.</summary>
        public float2 GroomerHome { get; }

        /// <summary>The mechanic's own parking spot, where the ride back ends.</summary>
        public float2 MechanicHome { get; }

        /// <summary>Game seconds of the snowmobile ride to the groomer (0 at the own garage).</summary>
        public double RideInSeconds { get; }

        /// <summary>Game seconds of the snowmobile ride back home (0 at the own garage).</summary>
        public double RideBackSeconds { get; }

        /// <summary>Whether the driver drives a groomer of another garage than their own.</summary>
        public bool AtAnotherGarage => GarageId != HomeGarageId;

        /// <summary>How far beside the groomer's spot the snowmobile parks while its driver is out grooming (m).</summary>
        public const float ParkAside = 4f;

        /// <summary>
        /// Where the snowmobile is at <paramref name="seconds"/>: riding in from <see cref="From"/> after
        /// <paramref name="runStartSeconds"/>, parked beside the groomer's spot while the groomer is out, riding back
        /// home once the groomer is home at <paramref name="groomerHomeAtSeconds"/>, then in its own spot. A driver of
        /// their own garage who was already there never leaves the spot.
        /// </summary>
        public DriverPlace PlaceAt(double seconds, double runStartSeconds, double groomerHomeAtSeconds)
        {
            var arrive = runStartSeconds + RideInSeconds;
            if (RideInSeconds > 0 && seconds < arrive)
            {
                var t = (float)math.saturate((seconds - runStartSeconds) / RideInSeconds);
                return new DriverPlace(math.lerp(From, GroomerHome, t), HeadingOf(From, GroomerHome), true, false);
            }

            if (!AtAnotherGarage && RideBackSeconds <= 0)
            {
                return RideInSeconds > 0
                    ? new DriverPlace(GroomerHome + new float2(ParkAside, 0f), HeadingOf(From, GroomerHome), false, false)
                    : new DriverPlace(MechanicHome, 0f, false, true);
            }

            var back = math.max(groomerHomeAtSeconds, arrive);
            if (seconds < back)
            {
                return new DriverPlace(GroomerHome + new float2(ParkAside, 0f), HeadingOf(From, GroomerHome), false, false);
            }

            if (seconds < back + RideBackSeconds)
            {
                var t = (float)math.saturate((seconds - back) / RideBackSeconds);
                return new DriverPlace(math.lerp(GroomerHome, MechanicHome, t), HeadingOf(GroomerHome, MechanicHome), true, false);
            }

            return new DriverPlace(MechanicHome, 0f, false, true);
        }

        private static float HeadingOf(float2 a, float2 b)
        {
            var d = b - a;
            return math.lengthsq(d) > 1e-8f ? math.degrees(math.atan2(d.x, d.y)) : 0f;
        }

        /// <summary>The planner's slot for the groomer: ready after the ride in, home in time for the ride back.</summary>
        public GroomerSlot SlotFor(Groomer groomer, double startSeconds, double endSeconds) =>
            new GroomerSlot(groomer.GarageId, groomer.Index, groomer.Kind, groomer.Home, startSeconds + RideInSeconds, endSeconds - RideBackSeconds);
    }

    /// <summary>
    /// Matches free mechanics to groomers at 19:00 (game-play-mechanic-pool design §2). Pure: the same input gives the
    /// same drivers. Pass 1: per garage in id order, its own free mechanics (id order) take its groomers, winch first.
    /// Pass 2: the remaining free mechanics (id order) take the remaining groomers, winch first, then by garage id and
    /// index. Each groomer has at most one driver and each mechanic drives at most one groomer.
    /// </summary>
    public static class GroomerDriverAssigner
    {
        /// <summary>Snowmobile speed: 30 km/h in metres per game second (the mechanics' speed).</summary>
        public const double RideMetresPerSecond = 30.0 / 3.6;

        public static List<GroomerDriver> Assign(IEnumerable<Groomer> fleet, IEnumerable<FreeMechanic> free)
        {
            var groomers = new List<Groomer>(fleet ?? Array.Empty<Groomer>());
            groomers.Sort(Order);
            var mechanics = new List<FreeMechanic>(free ?? Array.Empty<FreeMechanic>());
            mechanics.Sort((a, b) => a.Id.CompareTo(b.Id));
            var drivers = new List<GroomerDriver>();
            var driven = new HashSet<(int, int)>();
            var busy = new HashSet<int>();

            var garages = new SortedSet<int>();
            foreach (var g in groomers)
            {
                garages.Add(g.GarageId);
            }

            foreach (var garage in garages)
            {
                var own = mechanics.FindAll(m => m.HomeGarageId == garage);
                var k = 0;
                foreach (var g in groomers)
                {
                    if (g.GarageId != garage || k >= own.Count)
                    {
                        continue;
                    }

                    Add(drivers, driven, busy, g, own[k++]);
                }
            }

            var rest = new List<Groomer>(groomers.FindAll(g => !driven.Contains((g.GarageId, g.Index))));
            rest.Sort((a, b) => a.Kind != b.Kind ? (a.Kind == GroomerKind.Winch ? -1 : 1)
                : a.GarageId != b.GarageId ? a.GarageId.CompareTo(b.GarageId) : a.Index.CompareTo(b.Index));
            var r = 0;
            foreach (var m in mechanics)
            {
                if (busy.Contains(m.Id))
                {
                    continue;
                }

                if (r >= rest.Count)
                {
                    break;
                }

                Add(drivers, driven, busy, rest[r++], m);
            }

            drivers.Sort((a, b) => a.GarageId != b.GarageId ? a.GarageId.CompareTo(b.GarageId) : a.Index.CompareTo(b.Index));
            return drivers;
        }

        /// <summary>Game seconds to ride straight from <paramref name="a"/> to <paramref name="b"/> at 30 km/h.</summary>
        public static double Ride(float2 a, float2 b) => math.distance(a, b) / RideMetresPerSecond;

        /// <summary>Garage id, then winch first, then index.</summary>
        private static int Order(Groomer a, Groomer b)
        {
            if (a.GarageId != b.GarageId)
            {
                return a.GarageId.CompareTo(b.GarageId);
            }

            if (a.Kind != b.Kind)
            {
                return a.Kind == GroomerKind.Winch ? -1 : 1;
            }

            return a.Index.CompareTo(b.Index);
        }

        private static void Add(List<GroomerDriver> drivers, HashSet<(int, int)> driven, HashSet<int> busy, Groomer g, FreeMechanic m)
        {
            var own = m.HomeGarageId == g.GarageId;
            var rideIn = own && m.AtHome ? 0.0 : Ride(m.Position, g.Home);
            var rideBack = own ? 0.0 : Ride(g.Home, m.Home);
            drivers.Add(new GroomerDriver(m.Id, m.HomeGarageId, g.GarageId, g.Index, m.Position, g.Home, m.Home, rideIn, rideBack));
            driven.Add((g.GarageId, g.Index));
            busy.Add(m.Id);
        }
    }
}

namespace Mogul.Simulation.Grooming
{
    /// <summary>Where a groomer driver's snowmobile is at a moment of the night (for drawing; game-play-mechanic-pool task 3.3).</summary>
    public readonly struct DriverPlace
    {
        public DriverPlace(Unity.Mathematics.float2 position, float heading, bool riding, bool atHome)
        {
            Position = position;
            Heading = heading;
            Riding = riding;
            AtHome = atHome;
        }

        /// <summary>The snowmobile's place (map X/Z).</summary>
        public Unity.Mathematics.float2 Position { get; }

        /// <summary>Degrees clockwise from +Z.</summary>
        public float Heading { get; }

        /// <summary>On the snowmobile, riding to the groomer's garage or back home.</summary>
        public bool Riding { get; }

        /// <summary>The snowmobile stands in its own spot at the home garage (drawn as the garage's parked vehicle).</summary>
        public bool AtHome { get; }
    }

}
