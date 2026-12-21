using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Slopes;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    public enum NetworkNodeKind
    {
        /// <summary>A lift's base-station entrance, where its queue is.</summary>
        LiftBase,

        /// <summary>Where riders step off at the top.</summary>
        LiftExit,

        /// <summary>A slope zone (start, end or junction: zones are shared).</summary>
        Zone,

        /// <summary>An apartment, hotel or venue entrance.</summary>
        Building,

        ParkingLot,

        /// <summary>A shuttle bus stop (game-play-parking-roads-shuttle).</summary>
        BusStop,
    }

    public enum NetworkEdgeKind
    {
        /// <summary>Riding a lift from its base to its exit.</summary>
        Ride,

        /// <summary>Skiing a slope downhill from its official start point to its official end point (its length is the run).</summary>
        Slope,

        /// <summary>
        /// A lift exit inside a zone, or a zone holding a lift's entrance: a glide on skis between the exit and the official
        /// start point, or the official end point and the queue entrance (game-play-piste-lift-connections design §8).
        /// </summary>
        Connect,

        /// <summary>Walking between places in the valley or within the walk radius.</summary>
        Walk,

        /// <summary>Riding a shuttle line from one stop to another (RefId: the line; design D6).</summary>
        Bus,
    }

    public enum NetworkPlaceKind
    {
        Apartment,
        Hotel,
        Venue,
        ParkingLot,
        Lodging,
    }

    /// <summary>A lift as the network sees it.</summary>
    public readonly struct NetworkLift
    {
        public NetworkLift(int id, string name, float2 entrance, float2 exit, float capacityPerHour, float speed, NetworkLiftKind kind = NetworkLiftKind.Tow,
            int groupId = -1, int fromStation = 0, int toStation = 1, bool down = false)
        {
            GroupId = groupId;
            FromStation = fromStation;
            ToStation = toStation;
            Down = down;
            Id = id;
            Name = name;
            Entrance = entrance;
            Exit = exit;
            CapacityPerHour = capacityPerHour;
            Speed = speed;
            Kind = kind;
        }

        public int Id { get; }
        public string Name { get; }
        public float2 Entrance { get; }
        public float2 Exit { get; }
        public float CapacityPerHour { get; }
        public float Speed { get; }

        /// <summary>The lift family, for the size of its queue area (game-play-lift-queues).</summary>
        public NetworkLiftKind Kind { get; }

        /// <summary>The physical lift a gondola leg belongs to (gondola design §6); −1 for every other lift.</summary>
        public int GroupId { get; }

        /// <summary>The station the leg starts at (0 the base).</summary>
        public int FromStation { get; }

        /// <summary>The station the leg ends at.</summary>
        public int ToStation { get; }

        /// <summary>A gondola leg that carries riders down: a way down, chosen only when nothing else is left.</summary>
        public bool Down { get; }
    }

    /// <summary>Tow lift, fixed-grip chairlift, detachable chairlift, gondola leg or cable car.</summary>
    public enum NetworkLiftKind
    {
        Tow = 0,
        Chair = 1,
        Detachable = 2,

        /// <summary>One leg of a gondola (gondola design §6).</summary>
        Gondola = 3,

        /// <summary>A cable car: riders board in whole cabin loads (cable car design §5).</summary>
        CableCar = 4,
    }

    /// <summary>A building or parking lot visitors walk to and from.</summary>
    public readonly struct NetworkPlace
    {
        public NetworkPlace(NetworkPlaceKind kind, int id, float2 position, string name)
        {
            Kind = kind;
            Id = id;
            Position = position;
            Name = name;
        }

        public NetworkPlaceKind Kind { get; }
        public int Id { get; }
        public float2 Position { get; }
        public string Name { get; }
    }

    /// <summary>A zone as the network reads it from the slope code.</summary>
    public readonly struct SourceZone
    {
        public SourceZone(int id, float2 centre, float radius, int hostSlopeId = 0, float hostDistance = 0f, PisteColour wayOnColour = PisteColour.Green)
        {
            Id = id;
            Centre = centre;
            Radius = radius;
            HostSlopeId = hostSlopeId;
            HostDistance = hostDistance;
            WayOnColour = wayOnColour;
        }

        public int Id { get; }
        public float2 Centre { get; }
        public float Radius { get; }

        /// <summary>The slope a junction zone lies on (0: an ordinary zone; game-play-slope-merging design D4).</summary>
        public int HostSlopeId { get; }

        /// <summary>Metres along the host's run where the junction lies.</summary>
        public float HostDistance { get; }

        /// <summary>The colour visitors judge the host below the junction by (its current colour there, with moguls).</summary>
        public PisteColour WayOnColour { get; }

        public bool Contains(float2 p) => math.distancesq(p, Centre) <= Radius * Radius;
    }

    /// <summary>A slope as the network reads it: colour, zones and its centre line with distances.</summary>
    public sealed class SourceSlope
    {
        public SourceSlope(int id, PisteColour colour, int startZoneId, int endZoneId, IReadOnlyList<float2> centreLine, float halfWidth)
        {
            Id = id;
            Colour = colour;
            StartZoneId = startZoneId;
            EndZoneId = endZoneId;
            CentreLine = centreLine;
            HalfWidth = halfWidth;
            var d = new float[centreLine.Count];
            for (var i = 1; i < d.Length; i++)
            {
                d[i] = d[i - 1] + math.distance(centreLine[i - 1], centreLine[i]);
            }

            Distances = d;
        }

        public int Id { get; }
        public PisteColour Colour { get; }
        public int StartZoneId { get; }
        public int EndZoneId { get; }
        public IReadOnlyList<float2> CentreLine { get; }
        public float[] Distances { get; }
        public float HalfWidth { get; }
        public float Length => Distances.Length > 0 ? Distances[Distances.Length - 1] : 0f;

        /// <summary>
        /// Distance along the centre line of the official start point, where the line leaves the start zone
        /// (game-play-piste-lift-connections design §1); set by the network builder, 0 until then.
        /// </summary>
        public float OfficialStart { get; internal set; }

        /// <summary>Distance along the centre line of the official end point, where the line enters the end zone; the length until set.</summary>
        public float OfficialEnd
        {
            get => _officialEnd < 0f ? Length : _officialEnd;
            internal set => _officialEnd = value;
        }

        private float _officialEnd = -1f;

        /// <summary>The run skied: the centre line between the official points.</summary>
        public float Run => math.max(0f, OfficialEnd - OfficialStart);

        public float2 OfficialStartPoint => PointAt(OfficialStart, out _);

        public float2 OfficialEndPoint => PointAt(OfficialEnd, out _);

        /// <summary>The centre-line point <paramref name="along"/> metres from the start, and the direction there.</summary>
        public float2 PointAt(float along, out float2 direction)
        {
            direction = new float2(0f, 1f);
            if (CentreLine.Count == 0)
            {
                return float2.zero;
            }

            if (CentreLine.Count == 1)
            {
                return CentreLine[0];
            }

            var i = Array.BinarySearch(Distances, along);
            if (i < 0)
            {
                i = ~i;
            }

            i = math.clamp(i, 1, Distances.Length - 1);
            var a = CentreLine[i - 1];
            var b = CentreLine[i];
            var span = Distances[i] - Distances[i - 1];
            var t = span > 1e-4f ? math.saturate((along - Distances[i - 1]) / span) : 0f;
            direction = math.normalizesafe(b - a, direction);
            return math.lerp(a, b, t);
        }
    }

    /// <summary>The single place the visitor simulation reads slope data from (design §2).</summary>
    public interface ISlopeSource
    {
        IReadOnlyList<SourceZone> Zones { get; }

        IReadOnlyList<SourceSlope> Slopes { get; }

        /// <summary>
        /// The current colour (moguls included) of slope <paramref name="slopeId"/>'s run from <paramref name="runDistance"/>
        /// m along it down to its official end point: the colour visitors judge a way on along it from there by
        /// (game-play-visitor-stuck-routing design §2).
        /// </summary>
        PisteColour RunColourBelow(int slopeId, float runDistance);
    }

    /// <summary>Reads the game's <see cref="SlopeNetwork"/> as an <see cref="ISlopeSource"/>.</summary>
    public sealed class SlopeNetworkSource : ISlopeSource
    {
        /// <param name="colourOf">The colour visitors judge a slope by (its current colour with moguls, slope-grooming); the built colour when null.</param>
        /// <param name="currentOf">
        /// The colour a stretch of colour c on slope id skis as now (moguls, slope-grooming), for the host below a junction;
        /// c itself when null.
        /// </param>
        public SlopeNetworkSource(SlopeNetwork network, System.Func<Slope, PisteColour> colourOf = null,
            System.Func<int, PisteColour, PisteColour> currentOf = null)
        {
            _network = network;
            _currentOf = currentOf;
            var zones = new List<SourceZone>();
            var slopes = new List<SourceSlope>();
            if (network != null)
            {
                foreach (var z in network.Zones)
                {
                    if (network.WayOnFrom(z.Id, out var host, out var distance))
                    {
                        var below = network.RunColourBelow(host, distance);
                        zones.Add(new SourceZone(z.Id, z.Centre, z.Diameter * 0.5f, host.Id, distance, currentOf?.Invoke(host.Id, below) ?? below));
                    }
                    else
                    {
                        zones.Add(new SourceZone(z.Id, z.Centre, z.Diameter * 0.5f));
                    }
                }

                foreach (var s in network.Slopes)
                {
                    slopes.Add(new SourceSlope(s.Id, colourOf?.Invoke(s) ?? s.Colour, s.StartZoneId, s.EndZoneId, s.Profile.Points, s.HalfWidth));
                }
            }

            Zones = zones;
            Slopes = slopes;
        }

        private readonly SlopeNetwork _network;
        private readonly System.Func<int, PisteColour, PisteColour> _currentOf;

        public IReadOnlyList<SourceZone> Zones { get; }

        public IReadOnlyList<SourceSlope> Slopes { get; }

        public PisteColour RunColourBelow(int slopeId, float runDistance)
        {
            var slope = _network?.FindSlope(slopeId);
            if (slope == null)
            {
                return PisteColour.Green;
            }

            var below = _network.RunColourBelow(slope, math.max(0f, runDistance));
            return _currentOf?.Invoke(slopeId, below) ?? below;
        }
    }

    public sealed class NetworkNode
    {
        public int Index;
        public NetworkNodeKind Kind;

        /// <summary>The lift, zone or place id.</summary>
        public int RefId;

        public NetworkPlaceKind PlaceKind;
        public float2 Position;
        public string Name;
        public readonly List<int> Out = new List<int>();
    }

    public sealed class NetworkEdge
    {
        public int Index;
        public NetworkEdgeKind Kind;
        public int From;
        public int To;

        /// <summary>The lift or slope id (−1 for connections and walks).</summary>
        public int RefId = -1;

        /// <summary>The slope's colour (green for everything else).</summary>
        public PisteColour Colour;

        /// <summary>
        /// For a slope edge from a junction zone (game-play-slope-merging design D4): where on the host's centre line the
        /// skier joins it (m along); −1 for an ordinary slope edge, skied from its official start.
        /// </summary>
        public float StartAlong = -1f;

        public float Length;

        /// <summary>The route cost in seconds (design D6): length over the walking speed, or the bus time for a bus edge.</summary>
        public float Cost;
    }

    /// <summary>
    /// The graph visitors move on (design §2): lift bases, lift exits, zones, buildings and parking lots, joined by
    /// rides, slopes, connections and walks. <see cref="EasiestWayDown"/> holds, per node, the hardest colour on the
    /// easiest way down (−1: nothing to ski, int.MaxValue: no way down); <see cref="HasSkiLoop"/> is cached.
    /// </summary>
    public sealed class ResortNetwork
    {
        public const int NoWayDown = int.MaxValue;

        public static readonly ResortNetwork Empty = new ResortNetwork();

        public List<NetworkNode> Nodes { get; } = new List<NetworkNode>();

        public List<NetworkEdge> Edges { get; } = new List<NetworkEdge>();

        public Dictionary<int, NetworkLift> Lifts { get; } = new Dictionary<int, NetworkLift>();

        public Dictionary<int, SourceSlope> Slopes { get; } = new Dictionary<int, SourceSlope>();

        public Dictionary<int, SourceZone> Zones { get; } = new Dictionary<int, SourceZone>();

        /// <summary>
        /// Per node, the lowest level with a way on (game-play-visitor-stuck-routing design §1): −1 without skiing, a
        /// <see cref="PisteColour"/> value, or <see cref="NoWayDown"/>. A lift counts only at the levels its top has a way on.
        /// </summary>
        public int[] EasiestWayDown { get; internal set; } = Array.Empty<int>();

        public bool HasSkiLoop { get; internal set; }

        /// <summary>The slope source the network was built from (null for an empty network).</summary>
        internal ISlopeSource Source { get; set; }

        /// <summary>
        /// The current colour of slope <paramref name="slopeId"/> below <paramref name="along"/> m along its centre line
        /// (game-play-visitor-stuck-routing design §4): what a skier set down there judges it by.
        /// </summary>
        public PisteColour RunColourBelow(int slopeId, float along)
        {
            if (!Slopes.TryGetValue(slopeId, out var slope))
            {
                return PisteColour.Green;
            }

            return Source != null ? Source.RunColourBelow(slopeId, math.max(0f, along - slope.OfficialStart)) : slope.Colour;
        }

        private readonly Dictionary<(NetworkNodeKind, int), int> _byRef = new Dictionary<(NetworkNodeKind, int), int>();
        private readonly Dictionary<(NetworkPlaceKind, int), int> _places = new Dictionary<(NetworkPlaceKind, int), int>();

        public NetworkNode Node(int index) => index >= 0 && index < Nodes.Count ? Nodes[index] : null;

        public NetworkEdge Edge(int index) => index >= 0 && index < Edges.Count ? Edges[index] : null;

        public int LiftBase(int liftId) => _byRef.TryGetValue((NetworkNodeKind.LiftBase, liftId), out var n) ? n : -1;

        public int LiftExit(int liftId) => _byRef.TryGetValue((NetworkNodeKind.LiftExit, liftId), out var n) ? n : -1;

        public int Zone(int zoneId) => _byRef.TryGetValue((NetworkNodeKind.Zone, zoneId), out var n) ? n : -1;

        /// <summary>The node of a bus stop (-1 when none).</summary>
        public int BusStop(int stopId) => _byRef.TryGetValue((NetworkNodeKind.BusStop, stopId), out var n) ? n : -1;

        /// <summary>Walking speed the edge costs are built with (m/s).</summary>
        public float WalkSpeed { get; internal set; } = 1.2f;

        public int Place(NetworkPlaceKind kind, int id) => _places.TryGetValue((kind, id), out var n) ? n : -1;

        /// <summary>Whether a visitor of <paramref name="skill"/> can get down from <paramref name="node"/>.</summary>
        public bool CanGetDown(int node, VisitorSkill skill) =>
            node >= 0 && node < EasiestWayDown.Length && EasiestWayDown[node] <= (int)VisitorSkills.Hardest(skill);

        /// <summary>A lift is allowed when the way down from its exit is within the skill (design §2).</summary>
        public bool LiftAllowed(int liftId, VisitorSkill skill) => CanGetDown(LiftExit(liftId), skill);

        internal int AddNode(NetworkNodeKind kind, int refId, float2 position, string name, NetworkPlaceKind placeKind = default)
        {
            var node = new NetworkNode { Index = Nodes.Count, Kind = kind, RefId = refId, Position = position, Name = name, PlaceKind = placeKind };
            Nodes.Add(node);
            if (kind == NetworkNodeKind.Building || kind == NetworkNodeKind.ParkingLot)
            {
                _places[(placeKind, refId)] = node.Index;
            }
            else
            {
                _byRef[(kind, refId)] = node.Index;
            }

            return node.Index;
        }

        internal int AddEdge(NetworkEdgeKind kind, int from, int to, int refId, PisteColour colour, float length, float cost = -1f)
        {
            var edge = new NetworkEdge { Index = Edges.Count, Kind = kind, From = from, To = to, RefId = refId, Colour = colour, Length = length,
                Cost = cost >= 0f ? cost : length / WalkSpeed };
            Edges.Add(edge);
            Nodes[from].Out.Add(edge.Index);
            return edge.Index;
        }
    }

    /// <summary>
    /// Builds the <see cref="ResortNetwork"/> (design §2) from the lifts, the slope source and the places. A lift exit
    /// connects to a zone that contains it; a zone connects to a lift whose entrance it contains; walks join places,
    /// lift bases and zones that are both in the valley or within the walk radius. The only code reading slopes.
    /// </summary>
    public static class ResortNetworkBuilder
    {
        /// <summary>The official points of a slope from its centre line and zones (the same rule as the slope tool's).</summary>
        private static void SetOfficialPoints(SourceSlope slope, SourceZone start, SourceZone end)
        {
            if (slope.CentreLine.Count < 2)
            {
                return;
            }

            var sections = SlopeSections.Of(slope.CentreLine, start.Centre, start.Radius, end.Centre, end.Radius);
            slope.OfficialStart = sections.OfficialStart;
            slope.OfficialEnd = sections.OfficialEnd;
        }

        /// <summary>
        /// The glide from a lift exit in <paramref name="zone"/> onto the piste: to the nearest official start point of
        /// the slopes leaving the zone (the zone's centre when none does).
        /// </summary>
        private static float GlideFromExit(ResortNetwork net, SourceZone zone, float2 exit)
        {
            var best = float.MaxValue;
            foreach (var slope in net.Slopes.Values)
            {
                if (slope.StartZoneId == zone.Id)
                {
                    best = math.min(best, math.distance(exit, slope.OfficialStartPoint));
                }
            }

            return best < float.MaxValue ? best : math.distance(exit, zone.Centre);
        }

        /// <summary>The glide from the nearest official end point of the slopes into <paramref name="zone"/> to a lift's queue entrance.</summary>
        private static float GlideToEntrance(ResortNetwork net, SourceZone zone, float2 entrance)
        {
            var best = float.MaxValue;
            foreach (var slope in net.Slopes.Values)
            {
                if (slope.EndZoneId == zone.Id)
                {
                    best = math.min(best, math.distance(slope.OfficialEndPoint, entrance));
                }
            }

            return best < float.MaxValue ? best : math.distance(entrance, zone.Centre);
        }

        public static ResortNetwork Build(IReadOnlyList<NetworkLift> lifts, ISlopeSource slopes, IReadOnlyList<NetworkPlace> places,
            Func<float2, bool> inValley = null, VisitorTuning tuning = null, IReadOnlyList<NetworkStop> stops = null,
            IReadOnlyList<NetworkBusEdge> buses = null)
        {
            tuning ??= VisitorTuning.CreateDefault();
            var net = new ResortNetwork { WalkSpeed = math.max(0.1f, tuning.WalkSpeed), Source = slopes };
            var walkable = new List<int>();
            foreach (var lift in lifts ?? Array.Empty<NetworkLift>())
            {
                net.Lifts[lift.Id] = lift;
                var b = net.AddNode(NetworkNodeKind.LiftBase, lift.Id, lift.Entrance, lift.Name);
                var e = net.AddNode(NetworkNodeKind.LiftExit, lift.Id, lift.Exit, lift.Name);
                net.AddEdge(NetworkEdgeKind.Ride, b, e, lift.Id, PisteColour.Green, math.distance(lift.Entrance, lift.Exit));
                walkable.Add(b);
            }

            if (slopes != null)
            {
                foreach (var zone in slopes.Zones)
                {
                    net.Zones[zone.Id] = zone;
                    walkable.Add(net.AddNode(NetworkNodeKind.Zone, zone.Id, zone.Centre, "Zone " + zone.Id));
                }

                foreach (var slope in slopes.Slopes)
                {
                    var from = net.Zone(slope.StartZoneId);
                    var to = net.Zone(slope.EndZoneId);
                    if (from < 0 || to < 0)
                    {
                        continue;
                    }

                    net.Slopes[slope.Id] = slope;
                    SetOfficialPoints(slope, net.Zones[slope.StartZoneId], net.Zones[slope.EndZoneId]);
                    net.AddEdge(NetworkEdgeKind.Slope, from, to, slope.Id, slope.Colour, slope.Run);
                }

                // A junction zone hands skiers over to its host: they ski on along the host from the junction down to the
                // host's end zone, judged by the host's colour below the junction (game-play-slope-merging design D4).
                foreach (var zone in slopes.Zones)
                {
                    if (zone.HostSlopeId == 0 || !net.Slopes.TryGetValue(zone.HostSlopeId, out var host))
                    {
                        continue;
                    }

                    var from = net.Zone(zone.Id);
                    var to = net.Zone(host.EndZoneId);
                    if (from < 0 || to < 0 || from == to)
                    {
                        continue;
                    }

                    var startAlong = math.clamp(host.OfficialStart + zone.HostDistance, host.OfficialStart, host.OfficialEnd);
                    var edge = net.AddEdge(NetworkEdgeKind.Slope, from, to, host.Id, zone.WayOnColour, math.max(0f, host.OfficialEnd - startAlong));
                    net.Edges[edge].StartAlong = startAlong;
                }

                AddWaysOnAlongRuns(net, slopes);

                foreach (var lift in lifts ?? Array.Empty<NetworkLift>())
                {
                    foreach (var zone in slopes.Zones)
                    {
                        var z = net.Zone(zone.Id);
                        if (zone.Contains(lift.Exit))
                        {
                            net.AddEdge(NetworkEdgeKind.Connect, net.LiftExit(lift.Id), z, -1, PisteColour.Green, GlideFromExit(net, zone, lift.Exit));
                        }

                        if (zone.Contains(lift.Entrance))
                        {
                            net.AddEdge(NetworkEdgeKind.Connect, z, net.LiftBase(lift.Id), -1, PisteColour.Green, GlideToEntrance(net, zone, lift.Entrance));
                        }
                    }
                }

                LinkOverlappingZones(net, lifts, slopes);
            }

            // A gondola station that lies in no zone: riders who get off there can board again at once, in either
            // direction (gondola design §6), so a top station without slopes still has its way down.
            foreach (var arrive in lifts ?? Array.Empty<NetworkLift>())
            {
                if (arrive.GroupId < 0 || InAnyZone(slopes, arrive.Exit))
                {
                    continue;
                }

                foreach (var leave in lifts)
                {
                    if (leave.GroupId == arrive.GroupId && leave.FromStation == arrive.ToStation)
                    {
                        net.AddEdge(NetworkEdgeKind.Connect, net.LiftExit(arrive.Id), net.LiftBase(leave.Id), -1, PisteColour.Green,
                            math.distance(arrive.Exit, leave.Entrance));
                    }
                }
            }

            var placeNodes = new List<int>();
            foreach (var place in places ?? Array.Empty<NetworkPlace>())
            {
                var kind = place.Kind == NetworkPlaceKind.ParkingLot ? NetworkNodeKind.ParkingLot : NetworkNodeKind.Building;
                placeNodes.Add(net.AddNode(kind, place.Id, place.Position, place.Name, place.Kind));
            }

            // Walks: places to and from lift bases and zones, and between lift bases and zones.
            // A zone up the mountain never walks down (that would be a way down without skiing): walks from or to a
            // zone need both ends in the valley. Lift bases and places also walk within the walk radius.
            bool CanWalk(int a, int b)
            {
                var pa = net.Nodes[a].Position;
                var pb = net.Nodes[b].Position;
                var zone = net.Nodes[a].Kind == NetworkNodeKind.Zone || net.Nodes[b].Kind == NetworkNodeKind.Zone;
                if (!zone && math.distance(pa, pb) <= tuning.WalkRadius)
                {
                    return true;
                }

                return inValley == null || (inValley(pa) && inValley(pb));
            }

            foreach (var p in placeNodes)
            {
                foreach (var w in walkable)
                {
                    if (CanWalk(p, w))
                    {
                        var length = math.distance(net.Nodes[p].Position, net.Nodes[w].Position);
                        net.AddEdge(NetworkEdgeKind.Walk, p, w, -1, PisteColour.Green, length);
                        net.AddEdge(NetworkEdgeKind.Walk, w, p, -1, PisteColour.Green, length);
                    }
                }
            }

            for (var i = 0; i < walkable.Count; i++)
            {
                for (var j = 0; j < walkable.Count; j++)
                {
                    var a = walkable[i];
                    var b = walkable[j];
                    // Zones walk to lift bases (not up to other zones: walking never replaces a slope or a ride).
                    if (a != b && net.Nodes[a].Kind == NetworkNodeKind.Zone && net.Nodes[b].Kind == NetworkNodeKind.LiftBase && CanWalk(a, b)
                        && !HasEdge(net, a, b))
                    {
                        net.AddEdge(NetworkEdgeKind.Walk, a, b, -1, PisteColour.Green, math.distance(net.Nodes[a].Position, net.Nodes[b].Position));
                    }
                }
            }

            ShuttleNetwork.Add(net, stops, buses, placeNodes, walkable);
            ComputeEasiestWayDown(net);
            net.HasSkiLoop = ComputeLoop(net);
            return net;
        }

        /// <summary>A zone on another slope's run stops this far above that slope's official end point to count as on it (m).</summary>
        private const float AboveOfficialEnd = 10f;

        /// <summary>Whether two zones' circles overlap (game-play-visitor-stuck-routing design §3).</summary>
        internal static bool Overlap(SourceZone a, SourceZone b) => math.distance(a.Centre, b.Centre) < a.Radius + b.Radius;

        /// <summary>
        /// A zone on another slope's run (game-play-visitor-stuck-routing design §2): an ordinary zone that slope S's centre
        /// line passes through between S's official start and 10 m above its official end, where S neither starts nor
        /// ends and S's start zone doesn't overlap it, gets a slope edge on along S from where the line leaves the zone,
        /// judged by S's current colour below that point, like a junction zone's way on.
        /// </summary>
        private static void AddWaysOnAlongRuns(ResortNetwork net, ISlopeSource source)
        {
            foreach (var zone in source.Zones)
            {
                if (zone.HostSlopeId != 0)
                {
                    continue; // a junction keeps its own way on
                }

                var from = net.Zone(zone.Id);
                foreach (var slope in source.Slopes)
                {
                    if (!net.Slopes.ContainsKey(slope.Id) || slope.StartZoneId == zone.Id || slope.EndZoneId == zone.Id
                        || !net.Zones.TryGetValue(slope.StartZoneId, out var start) || Overlap(start, zone)
                        || !LeavesZone(slope, zone, slope.OfficialStart, slope.OfficialEnd - AboveOfficialEnd, out var exit))
                    {
                        continue;
                    }

                    var to = net.Zone(slope.EndZoneId);
                    if (from < 0 || to < 0 || from == to)
                    {
                        continue;
                    }

                    var startAlong = math.clamp(exit, slope.OfficialStart, slope.OfficialEnd);
                    var colour = source.RunColourBelow(slope.Id, startAlong - slope.OfficialStart);
                    var edge = net.AddEdge(NetworkEdgeKind.Slope, from, to, slope.Id, colour, math.max(0f, slope.OfficialEnd - startAlong));
                    net.Edges[edge].StartAlong = startAlong;
                }
            }
        }

        /// <summary>
        /// Overlapping zones are one place (game-play-visitor-stuck-routing design §3): zone A gets a connection to every
        /// lift whose entrance lies in an overlapping zone B, and a slope edge (glided to its official start first) for
        /// every slope that starts in B. Built from B's own slopes and lifts only, so zones don't chain.
        /// </summary>
        private static void LinkOverlappingZones(ResortNetwork net, IReadOnlyList<NetworkLift> lifts, ISlopeSource source)
        {
            foreach (var a in source.Zones)
            {
                var from = net.Zone(a.Id);
                foreach (var b in source.Zones)
                {
                    if (b.Id == a.Id || !Overlap(a, b))
                    {
                        continue;
                    }

                    foreach (var lift in lifts ?? Array.Empty<NetworkLift>())
                    {
                        var to = net.LiftBase(lift.Id);
                        if (b.Contains(lift.Entrance) && !HasEdge(net, from, to))
                        {
                            net.AddEdge(NetworkEdgeKind.Connect, from, to, -1, PisteColour.Green, GlideToEntrance(net, a, lift.Entrance));
                        }
                    }

                    foreach (var slope in source.Slopes)
                    {
                        var to = net.Zone(slope.EndZoneId);
                        if (slope.StartZoneId != b.Id || !net.Slopes.ContainsKey(slope.Id) || slope.EndZoneId == a.Id || to < 0
                            || HasSlopeEdge(net, from, slope.Id))
                        {
                            continue;
                        }

                        net.AddEdge(NetworkEdgeKind.Slope, from, to, slope.Id, slope.Colour, slope.Run);
                    }
                }
            }
        }

        private static bool HasSlopeEdge(ResortNetwork net, int from, int slopeId)
        {
            foreach (var e in net.Nodes[from].Out)
            {
                if (net.Edges[e].Kind == NetworkEdgeKind.Slope && net.Edges[e].RefId == slopeId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether <paramref name="slope"/>'s centre line is inside <paramref name="zone"/> somewhere between
        /// <paramref name="from"/> and <paramref name="to"/> m along it; <paramref name="exit"/> is where it leaves the zone after that.
        /// </summary>
        internal static bool LeavesZone(SourceSlope slope, SourceZone zone, float from, float to, out float exit)
        {
            exit = 0f;
            var line = slope.CentreLine;
            var r2 = zone.Radius * zone.Radius;
            var inside = false;
            var inFrom = 0f;
            var inTo = 0f;
            for (var i = 0; i + 1 < line.Count; i++)
            {
                var a = line[i] - zone.Centre;
                var ab = line[i + 1] - line[i];
                var qa = math.lengthsq(ab);
                var qb = 2f * math.dot(a, ab);
                var qc = math.lengthsq(a) - r2;
                float t0, t1;
                if (qa < 1e-8f)
                {
                    if (qc > 0f)
                    {
                        continue;
                    }

                    t0 = 0f;
                    t1 = 1f;
                }
                else
                {
                    var disc = qb * qb - 4f * qa * qc;
                    if (disc < 0f)
                    {
                        continue;
                    }

                    var root = math.sqrt(disc);
                    t0 = math.max(0f, (-qb - root) / (2f * qa));
                    t1 = math.min(1f, (-qb + root) / (2f * qa));
                    if (t0 > t1)
                    {
                        continue;
                    }
                }

                var d0 = slope.Distances[i];
                var span = slope.Distances[i + 1] - d0;
                var enter = d0 + t0 * span;
                var leave = d0 + t1 * span;
                if (inside && enter <= inTo + 1e-3f)
                {
                    inTo = leave; // the same pass through the zone goes on
                    continue;
                }

                if (inside && inFrom <= to && inTo >= from)
                {
                    exit = inTo;
                    return true;
                }

                inside = true;
                inFrom = enter;
                inTo = leave;
            }

            if (inside && inFrom <= to && inTo >= from)
            {
                exit = inTo;
                return true;
            }

            return false;
        }

        private static bool InAnyZone(ISlopeSource slopes, float2 p)
        {
            if (slopes == null)
            {
                return false;
            }

            foreach (var zone in slopes.Zones)
            {
                if (zone.Contains(p))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasEdge(ResortNetwork net, int from, int to)
        {
            foreach (var e in net.Nodes[from].Out)
            {
                if (net.Edges[e].To == to)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The way-on table (game-play-visitor-stuck-routing design §1): for each level (no slope, then green to black)
        /// which nodes have a way on, and per node the lowest such level (−1 without a slope, a colour, or
        /// <see cref="ResortNetwork.NoWayDown"/>). Places and bus stops have a way on; lift bases start with one and lose
        /// it when their ride's exit has none at that level and they walk nowhere that has one, so a lift whose top only
        /// leads to harder slopes is no way on, while loops on the mountain stay usable (simulator.md §7).
        /// </summary>
        private static void ComputeEasiestWayDown(ResortNetwork net)
        {
            var n = net.Nodes.Count;
            var value = new int[n];
            for (var i = 0; i < n; i++)
            {
                value[i] = ResortNetwork.NoWayDown;
            }

            var has = new bool[n];
            var alive = new bool[n];
            for (var level = -1; level <= (int)PisteColour.Black; level++)
            {
                for (var i = 0; i < n; i++)
                {
                    alive[i] = net.Nodes[i].Kind == NetworkNodeKind.LiftBase;
                }

                for (var removed = true; removed;)
                {
                    Spread(net, level, alive, has);
                    removed = false;
                    foreach (var node in net.Nodes)
                    {
                        if (alive[node.Index] && !LeadsOn(net, node, level, has))
                        {
                            alive[node.Index] = false;
                            removed = true;
                        }
                    }
                }

                for (var i = 0; i < n; i++)
                {
                    if (has[i] && value[i] == ResortNetwork.NoWayDown)
                    {
                        value[i] = level;
                    }
                }
            }

            net.EasiestWayDown = value;
        }

        /// <summary>Whether a slope edge of <paramref name="e"/>'s colour may be skied at <paramref name="level"/> (−1: none).</summary>
        private static bool Within(NetworkEdge e, int level) => e.Kind != NetworkEdgeKind.Slope || (int)e.Colour <= level;

        /// <summary>Spreads "has a way on" backwards from the places, bus stops and the lift bases still alive.</summary>
        private static void Spread(ResortNetwork net, int level, bool[] alive, bool[] has)
        {
            foreach (var node in net.Nodes)
            {
                has[node.Index] = node.Kind is NetworkNodeKind.Building or NetworkNodeKind.ParkingLot or NetworkNodeKind.BusStop || alive[node.Index];
            }

            for (var changed = true; changed;)
            {
                changed = false;
                foreach (var node in net.Nodes)
                {
                    if (has[node.Index] || (node.Kind != NetworkNodeKind.Zone && node.Kind != NetworkNodeKind.LiftExit))
                    {
                        continue;
                    }

                    foreach (var ei in node.Out)
                    {
                        var e = net.Edges[ei];
                        if (e.Kind != NetworkEdgeKind.Ride && Within(e, level) && has[e.To])
                        {
                            has[node.Index] = changed = true;
                            break;
                        }
                    }
                }
            }
        }

        /// <summary>A lift base leads on when its ride's exit, or a node it walks or connects to, has a way on.</summary>
        private static bool LeadsOn(ResortNetwork net, NetworkNode node, int level, bool[] has)
        {
            foreach (var ei in node.Out)
            {
                var e = net.Edges[ei];
                if (e.To != node.Index && Within(e, level) && has[e.To])
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Some lift exit connects to a zone, and some slope's end zone connects to a lift base (design §2).</summary>
        private static bool ComputeLoop(ResortNetwork net)
        {
            var exitToZone = false;
            var slopeEndToBase = false;
            var endZones = new HashSet<int>();
            foreach (var e in net.Edges)
            {
                if (e.Kind == NetworkEdgeKind.Slope)
                {
                    endZones.Add(e.To);
                }
            }

            foreach (var e in net.Edges)
            {
                if (e.Kind != NetworkEdgeKind.Connect)
                {
                    continue;
                }

                if (net.Nodes[e.From].Kind == NetworkNodeKind.LiftExit)
                {
                    exitToZone |= HasSlopeFrom(net, e.To);
                }
                else if (net.Nodes[e.To].Kind == NetworkNodeKind.LiftBase && endZones.Contains(e.From))
                {
                    slopeEndToBase = true;
                }
            }

            return exitToZone && slopeEndToBase;
        }

        private static bool HasSlopeFrom(ResortNetwork net, int zone)
        {
            foreach (var e in net.Nodes[zone].Out)
            {
                if (net.Edges[e].Kind == NetworkEdgeKind.Slope)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
