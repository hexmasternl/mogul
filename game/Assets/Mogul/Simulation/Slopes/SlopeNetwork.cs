using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>
    /// The built slopes as a network (slope-network spec, docs/simulator.md §4): zones are the nodes, slopes the
    /// edges from start zone to end zone, and each zone knows the lifts it connects to. Routing code (visitor
    /// spawning) asks it which slopes leave a lift's top and which lifts can be entered in a zone.
    /// </summary>
    public sealed class SlopeNetwork
    {
        private readonly List<SlopeZone> _zones = new List<SlopeZone>();
        private readonly List<Slope> _slopes = new List<Slope>();
        private readonly Dictionary<int, (SlopeProfile Profile, SlopeSections Sections)> _sections = new Dictionary<int, (SlopeProfile, SlopeSections)>();

        /// <summary>The id the next zone gets; a restored game sets it so ids continue.</summary>
        public int NextZoneId { get; internal set; } = 1;

        /// <summary>The id the next slope gets; a restored game sets it so ids continue.</summary>
        public int NextSlopeId { get; internal set; } = 1;

        public IReadOnlyList<SlopeZone> Zones => _zones;

        public IReadOnlyList<Slope> Slopes => _slopes;

        /// <summary>Bumped whenever a slope is added or removed, so readers can tell cheaply that the slope set changed.</summary>
        public int SlopesVersion { get; private set; }

        /// <summary>Raised after a slope or zone was added, or connections were recomputed.</summary>
        public event Action Changed;

        public SlopeZone FindZone(int id) => _zones.Find(z => z.Id == id);

        public Slope FindSlope(int id) => _slopes.Find(s => s.Id == id);

        /// <summary>The slope whose strip contains map point <paramref name="point"/> (the lowest id when strips overlap); null when none.</summary>
        public Slope SlopeAt(float2 point)
        {
            Slope best = null;
            foreach (var s in _slopes)
            {
                if ((best == null || s.Id < best.Id) && s.Outline.Contains(point))
                {
                    best = s;
                }
            }

            return best;
        }

        /// <summary>
        /// A built slope's official points and sections (game-play-piste-lift-connections design §1): computed from
        /// its centre line and its zones, never saved. Cached per slope until the slope's profile changes.
        /// </summary>
        public SlopeSections SectionsOf(Slope slope)
        {
            if (slope == null)
            {
                throw new ArgumentNullException(nameof(slope));
            }

            if (_sections.TryGetValue(slope.Id, out var cached) && ReferenceEquals(cached.Profile, slope.Profile))
            {
                return cached.Sections;
            }

            var start = FindZone(slope.StartZoneId);
            var end = FindZone(slope.EndZoneId);
            var points = slope.Profile.Points;
            var sections = SlopeSections.Of(points, start?.Centre ?? points[0], start?.Radius ?? 0f, end?.Centre ?? points[points.Length - 1],
                end?.Radius ?? 0f);
            _sections[slope.Id] = (slope.Profile, sections);
            return sections;
        }

        /// <summary>The zone whose circle holds <paramref name="point"/> (the one with the nearest centre), or null.</summary>
        public SlopeZone ZoneAt(float2 point)
        {
            SlopeZone best = null;
            var bestDistance = float.MaxValue;
            foreach (var zone in _zones)
            {
                var d = math.distancesq(zone.Centre, point);
                if (zone.Contains(point) && d < bestDistance)
                {
                    best = zone;
                    bestDistance = d;
                }
            }

            return best;
        }

        /// <summary>
        /// The first built slope whose middle section comes within <paramref name="clearance"/> of <paramref name="rect"/>
        /// (lifts built later respect slopes; game-play-piste-lift-connections design §6), or null. Zones and end
        /// sections never count. <paramref name="along"/> is where on that slope's centre line the breach is.
        /// </summary>
        public Slope MiddleBreach(in Mogul.Simulation.Lifts.OrientedRect rect, float clearance, out float along)
        {
            foreach (var slope in _slopes)
            {
                var sections = SectionsOf(slope);
                if (sections.MiddleLength <= 0f)
                {
                    continue;
                }

                var at = slope.Outline.FirstOverlap(rect, clearance, sections.MiddleStart, sections.MiddleEnd);
                if (at >= 0f)
                {
                    along = at;
                    return slope;
                }
            }

            along = -1f;
            return null;
        }

        /// <summary>Whether <paramref name="rect"/> comes within <paramref name="clearance"/> of any built slope's middle section.</summary>
        public bool BreachesMiddle(in Mogul.Simulation.Lifts.OrientedRect rect, float clearance) => MiddleBreach(rect, clearance, out _) != null;

        /// <summary>Adds a new zone and returns it.</summary>
        public SlopeZone AddZone(float2 centre, float diameter)
        {
            var zone = new SlopeZone(NextZoneId++, centre, diameter);
            _zones.Add(zone);
            return zone;
        }

        /// <summary>
        /// Adds a junction zone on built slope <paramref name="host"/> (slope-junctions "Merge point and junction zone"):
        /// centred on the host's centre line <paramref name="hostDistance"/> m along its run, with the host's width rounded
        /// up to 10 m (40–160 m) as diameter.
        /// </summary>
        public SlopeZone AddJunctionZone(Slope host, float hostDistance)
        {
            if (host == null)
            {
                throw new ArgumentNullException(nameof(host));
            }

            var run = SectionsOf(host);
            var distance = math.clamp(hostDistance, 0f, run.Run);
            var zone = new SlopeZone(NextZoneId++, host.Profile.PointAt(run.OfficialStart + distance), SlopeLimits.JunctionDiameter(host.Width), host.Id,
                distance);
            _zones.Add(zone);
            ColoursChanged();
            return zone;
        }

        /// <summary>Restores a saved zone with its id (and its host when it is a junction zone).</summary>
        internal SlopeZone RestoreZone(int id, float2 centre, float diameter, int hostSlopeId = 0, float hostDistance = 0f)
        {
            var zone = new SlopeZone(id, centre, diameter, hostSlopeId, hostDistance);
            _zones.Add(zone);
            NextZoneId = math.max(NextZoneId, id + 1);
            ColoursChanged();
            return zone;
        }

        /// <summary>The point on the host's centre line a junction zone lies at; the zone's centre for an ordinary zone or a missing host.</summary>
        public float2 HostPointOf(SlopeZone zone)
        {
            var host = zone != null && zone.IsJunction ? FindSlope(zone.HostSlopeId) : null;
            if (host == null)
            {
                return zone?.Centre ?? float2.zero;
            }

            return host.Profile.PointAt(HostAlong(host, zone.HostDistance));
        }

        /// <summary>Distance along <paramref name="host"/>'s centre line (from its start zone centre) of a point <paramref name="runDistance"/> m along its run.</summary>
        public float HostAlong(Slope host, float runDistance)
        {
            var sections = SectionsOf(host);
            return math.clamp(sections.OfficialStart + runDistance, sections.OfficialStart, sections.OfficialEnd);
        }

        /// <summary>
        /// The way on from zone <paramref name="zoneId"/> (slope-junctions "Junctions in the network"): its host slope and the
        /// distance along the host's run at which it is entered. False for an ordinary zone or one whose host is gone.
        /// </summary>
        public bool WayOnFrom(int zoneId, out Slope host, out float distance)
        {
            var zone = FindZone(zoneId);
            host = zone != null && zone.IsJunction ? FindSlope(zone.HostSlopeId) : null;
            distance = host != null ? zone.HostDistance : 0f;
            return host != null;
        }

        /// <summary>The way on from the end of <paramref name="slope"/>: its host and entry distance, when it is merged.</summary>
        public bool WayOnAfter(Slope slope, out Slope host, out float distance)
        {
            if (slope == null)
            {
                host = null;
                distance = 0f;
                return false;
            }

            return WayOnFrom(slope.EndZoneId, out host, out distance);
        }

        /// <summary>The slopes merged into <paramref name="hostId"/>: those ending in one of its junction zones, in id order.</summary>
        public List<Slope> SlopesMergedInto(int hostId)
        {
            var result = new List<Slope>();
            foreach (var slope in _slopes)
            {
                var zone = FindZone(slope.EndZoneId);
                if (zone != null && zone.HostSlopeId == hostId && slope.Id != hostId)
                {
                    result.Add(slope);
                }
            }

            result.Sort((a, b) => a.Id.CompareTo(b.Id));
            return result;
        }

        /// <summary>The junction zones lying on <paramref name="hostId"/>, from the top of its run down.</summary>
        public List<SlopeZone> JunctionZonesOn(int hostId)
        {
            var result = _zones.FindAll(z => z.HostSlopeId == hostId);
            result.Sort((a, b) => a.HostDistance.CompareTo(b.HostDistance));
            return result;
        }

        /// <summary>Adds a slope between two zones of this network.</summary>
        public void AddSlope(Slope slope)
        {
            if (slope == null)
            {
                throw new ArgumentNullException(nameof(slope));
            }

            if (FindZone(slope.StartZoneId) == null || FindZone(slope.EndZoneId) == null)
            {
                throw new ArgumentException("A slope must start and end in zones of the network.", nameof(slope));
            }

            _slopes.Add(slope);
            slope.Network = this;
            ColoursChanged();
            SlopesVersion++;
            NextSlopeId = math.max(NextSlopeId, slope.Id + 1);
        }

        /// <summary>
        /// Removes slope <paramref name="id"/> and every zone of it no other slope uses (game-play-demolish-move-structures
        /// design §6). Its id is not given out again. False when there is no such slope.
        /// </summary>
        internal bool RemoveSlope(int id)
        {
            var slope = FindSlope(id);
            if (slope == null)
            {
                return false;
            }

            _slopes.Remove(slope);
            slope.Network = null;

            // A demolished host leaves its junction zones as ordinary end zones: the slopes merged into it become dead
            // ends with their own steepness colour (game-play-slope-merging design D7).
            foreach (var zone in _zones)
            {
                if (zone.HostSlopeId == id)
                {
                    zone.ClearHost();
                }
            }

            ColoursChanged();
            SlopesVersion++;
            _sections.Remove(id);
            foreach (var zoneId in new[] { slope.StartZoneId, slope.EndZoneId })
            {
                if (!_slopes.Exists(s => s.StartZoneId == zoneId || s.EndZoneId == zoneId))
                {
                    _zones.RemoveAll(z => z.Id == zoneId);
                }
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Removes every zone and slope (a game being restored).</summary>
        internal void Clear()
        {
            _zones.Clear();
            foreach (var slope in _slopes)
            {
                slope.Network = null;
            }

            _slopes.Clear();
            ColoursChanged();
            SlopesVersion++;
            _sections.Clear();
            NextZoneId = 1;
            NextSlopeId = 1;
        }

        /// <summary>The slopes that start in a zone.</summary>
        public List<Slope> SlopesFrom(int zoneId) => _slopes.FindAll(s => s.StartZoneId == zoneId);

        /// <summary>The slopes that end in a zone.</summary>
        public List<Slope> SlopesInto(int zoneId) => _slopes.FindAll(s => s.EndZoneId == zoneId);

        /// <summary>The slopes that start in a zone holding the top-station exit of lift <paramref name="liftId"/>.</summary>
        public List<Slope> SlopesFromLift(int liftId)
        {
            var result = new List<Slope>();
            foreach (var slope in _slopes)
            {
                var zone = FindZone(slope.StartZoneId);
                if (zone != null && Contains(zone.ExitLifts, liftId))
                {
                    result.Add(slope);
                }
            }

            return result;
        }

        /// <summary>The slopes that end in a zone holding the base-station entrance of lift <paramref name="liftId"/>.</summary>
        public List<Slope> SlopesToLift(int liftId)
        {
            var result = new List<Slope>();
            foreach (var slope in _slopes)
            {
                var zone = FindZone(slope.EndZoneId);
                if (zone != null && Contains(zone.EntranceLifts, liftId))
                {
                    result.Add(slope);
                }
            }

            return result;
        }

        /// <summary>The lifts that can be entered in a zone (empty for an unknown zone).</summary>
        public IReadOnlyList<int> LiftsEnterableAt(int zoneId) => FindZone(zoneId)?.EntranceLifts ?? (IReadOnlyList<int>)Array.Empty<int>();

        /// <summary>
        /// Connects every zone to the lifts whose top exit or base entrance lies inside it (design §4). Called when
        /// a lift or slope is built and after loading; connections are never the saved source of truth.
        /// </summary>
        public void Connect(IReadOnlyList<LiftEnds> lifts)
        {
            var exits = new List<int>();
            var entrances = new List<int>();
            foreach (var zone in _zones)
            {
                exits.Clear();
                entrances.Clear();
                foreach (var lift in lifts)
                {
                    if (zone.Contains(lift.Exit))
                    {
                        exits.Add(lift.LiftId);
                    }

                    if (zone.Contains(lift.Entrance))
                    {
                        entrances.Add(lift.LiftId);
                    }
                }

                zone.SetConnections(exits, entrances);
            }

            Changed?.Invoke();
        }

        /// <summary>Drops the derived colours after the zones, slopes or a slope's ground changed.</summary>
        internal void ColoursChanged()
        {
            _colourVersion++;
            _colours.Clear();
        }

        private int _colourVersion;
        private readonly Dictionary<int, PisteColour> _colours = new Dictionary<int, PisteColour>();

        /// <summary>Bumped whenever derived colours may have changed (zones, slopes, hosts or ground).</summary>
        public int ColourVersion => _colourVersion;

        /// <summary>
        /// A slope's colour (game-play-slope-merging design D3): the harder of its steepness colour and, when it ends in a
        /// junction zone, the way-on colour from that junction. Cached until the network changes.
        /// </summary>
        public PisteColour ColourOf(Slope slope)
        {
            if (slope == null)
            {
                throw new ArgumentNullException(nameof(slope));
            }

            if (_colours.TryGetValue(slope.Id, out var cached))
            {
                return cached;
            }

            var colour = slope.SteepnessColour;
            if (WayOnAfter(slope, out var host, out var distance) && host != slope)
            {
                var wayOn = WayOnColour(host, distance);
                if (wayOn > colour)
                {
                    colour = wayOn;
                }
            }

            _colours[slope.Id] = colour;
            return colour;
        }

        /// <summary>Whether <paramref name="slope"/>'s colour is harder than its steepness colour because of its way on.</summary>
        public bool IsRaised(Slope slope) => slope != null && ColourOf(slope) > slope.SteepnessColour;

        /// <summary>
        /// The way-on colour from <paramref name="runDistance"/> m along <paramref name="host"/>'s run (slope-junctions
        /// "Way-on colour"): the steepest segment of the host from there to its official end point, followed through the
        /// host's own way on when the host itself ends in a junction zone.
        /// </summary>
        public PisteColour WayOnColour(Slope host, float runDistance) => WayOnColour(host, runDistance, 0);

        private PisteColour WayOnColour(Slope host, float runDistance, int depth)
        {
            var colour = RunColourBelow(host, runDistance);

            // Slopes run downhill, so chains end; the depth cap guards against a malformed save.
            if (depth < 32 && WayOnAfter(host, out var next, out var nextDistance) && next != host)
            {
                var further = WayOnColour(next, nextDistance, depth + 1);
                if (further > colour)
                {
                    colour = further;
                }
            }

            return colour;
        }

        /// <summary>
        /// The steepest segment's colour of <paramref name="host"/>'s run from <paramref name="runDistance"/> m along it to its
        /// official end point, without the host's own way on.
        /// </summary>
        public PisteColour RunColourBelow(Slope host, float runDistance)
        {
            var sections = SectionsOf(host);
            var from = HostAlong(host, runDistance);
            var colour = PisteColour.Green;
            var any = false;
            foreach (var segment in host.Profile.Segments)
            {
                // Segments the junction lies in or below count; the official end ends the way on.
                if (segment.End > from && segment.Start < sections.OfficialEnd)
                {
                    any = true;
                    if (segment.Colour > colour)
                    {
                        colour = segment.Colour;
                    }
                }
            }

            if (!any)
            {
                colour = SegmentAt(host.Profile, from).Colour;
            }

            return colour;
        }

        private static SlopeSegment SegmentAt(SlopeProfile profile, float along)
        {
            foreach (var segment in profile.Segments)
            {
                if (along <= segment.End)
                {
                    return segment;
                }
            }

            return profile.Segments[profile.Segments.Length - 1];
        }

        private static bool Contains(IReadOnlyList<int> ids, int id)
        {
            for (var i = 0; i < ids.Count; i++)
            {
                if (ids[i] == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
