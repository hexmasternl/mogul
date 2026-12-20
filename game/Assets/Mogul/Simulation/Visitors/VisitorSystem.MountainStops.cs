using System.Collections.Generic;
using Mogul.Simulation.Services.FoodAndDrink;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Stops on the way down (game-play-food-drink-catalogue-expansion design §4, §6): the mountain lunch stop (11:30–14:00,
    /// once a day, a mountain or slopeside venue within 30 m of the slope, 30–60 minutes) and the slopeside party (16:00 to
    /// 18:30 on a party slope of a connected venue, leaving between max(arrival + 45 min, 17:00) and 19:00). A skier who
    /// passes the point of the slope nearest the venue may stop; after the stop they ski on from the same slope, and a
    /// partygoer whose slope is gone walks down to their home.
    /// </summary>
    public sealed partial class VisitorSystem
    {
        private readonly struct SlopeStop
        {
            public SlopeStop(int venueId, float along, bool party)
            {
                VenueId = venueId;
                Along = along;
                Party = party;
            }

            public int VenueId { get; }

            public float Along { get; }

            public bool Party { get; }
        }

        [Mogul.Simulation.Saving.NotSaved("Derived from the network and the venues; rebuilt when either changes.")]
        private readonly Dictionary<int, List<SlopeStop>> _slopeStops = new Dictionary<int, List<SlopeStop>>();

        [Mogul.Simulation.Saving.NotSaved("The network the slope stops were built for.")]
        private ResortNetwork _stopsNetwork;

        [Mogul.Simulation.Saving.NotSaved("A signature of the venues the slope stops were built for.")]
        private long _stopsVenues = long.MinValue;

        private void RefreshSlopeStops(IVisitorWorld world)
        {
            long signature = 17;
            unchecked
            {
                foreach (var venue in world.Venues)
                {
                    signature = signature * 31 + venue.Id;
                    signature = signature * 31 + (venue.Connected ? 1 : 0);
                    signature = signature * 31 + venue.PartySlopes.Count;
                }
            }

            if (_stopsNetwork == _network && _stopsVenues == signature)
            {
                return;
            }

            _stopsNetwork = _network;
            _stopsVenues = signature;
            _slopeStops.Clear();
            foreach (var venue in world.Venues)
            {
                if (!venue.HasDesign || venue.IsValley)
                {
                    continue;
                }

                var reach = Tuning.LunchReachM + math.cmax(venue.Design.FullFootprint) * 0.5f;
                foreach (var pair in _network.Slopes)
                {
                    var slope = pair.Value;
                    var party = venue.IsSlopeside && Contains(venue.PartySlopes, slope.Id);
                    var (along, distance) = Nearest(slope, venue.Position);
                    if (!party && distance - slope.HalfWidth > reach)
                    {
                        continue;
                    }

                    along = math.clamp(along, slope.OfficialStart, math.max(slope.OfficialStart, slope.OfficialEnd - 0.5f));
                    if (!_slopeStops.TryGetValue(slope.Id, out var list))
                    {
                        _slopeStops[slope.Id] = list = new List<SlopeStop>();
                    }

                    list.Add(new SlopeStop(venue.Id, along, party));
                }
            }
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

        /// <summary>The distance along <paramref name="slope"/>'s centre line nearest <paramref name="p"/>, and how far away it is.</summary>
        private static (float Along, float Distance) Nearest(SourceSlope slope, float2 p)
        {
            var line = slope.CentreLine;
            var bestAlong = 0f;
            var best = float.MaxValue;
            for (var i = 0; i + 1 < line.Count; i++)
            {
                var a = line[i];
                var ab = line[i + 1] - a;
                var len2 = math.lengthsq(ab);
                var u = len2 > 1e-6f ? math.saturate(math.dot(p - a, ab) / len2) : 0f;
                var d = math.distance(p, a + ab * u);
                if (d < best)
                {
                    best = d;
                    bestAlong = slope.Distances[i] + u * (slope.Distances[i + 1] - slope.Distances[i]);
                }
            }

            return (bestAlong, best);
        }

        /// <summary>
        /// A skier moved from <paramref name="before"/> to <c>v.Along</c> on slope <paramref name="slope"/>: when they passed a
        /// stop and the stop rules let them, they leave the slope for the venue. True when they did.
        /// </summary>
        private bool TryMountainStop(IVisitorWorld world, Visitor v, SourceSlope slope, float before, long t)
        {
            if (world == null || world.Venues.Count == 0)
            {
                return false;
            }

            RefreshSlopeStops(world);
            if (!_slopeStops.TryGetValue(slope.Id, out var stops))
            {
                return false;
            }

            var hour = HourOf(t);
            var day = DayOf(t);
            foreach (var stop in stops)
            {
                if (before >= stop.Along || v.Along < stop.Along || !_venueById.TryGetValue(stop.VenueId, out var venue))
                {
                    continue;
                }

                if (!VenueAdmits(venue, t) || !HasSeat(venue) || venue.SpendTaler > SpendCap(Registry.FindGroup(v.GroupId)?.Budget))
                {
                    continue;
                }

                byte kind;
                if (stop.Party && VenueHours.IsPartyTime(venue.Design, hour))
                {
                    if (!venue.Connected || _agentRandom.NextFloat() >= Tuning.PartyChance)
                    {
                        continue;
                    }

                    kind = StopParty;
                }
                else if (hour >= VenueHours.LunchFrom && hour < VenueHours.LunchTo && v.LunchDay != day
                         && (venue.Design.PlacementClass == VenuePlacementClass.Mountain || hour < VenueHours.PartyOpens))
                {
                    if (_agentRandom.NextFloat() >= Tuning.LunchChance)
                    {
                        continue;
                    }

                    kind = StopLunch;
                    v.LunchDay = day;
                }
                else
                {
                    continue;
                }

                if (kind == StopParty && v.Kind == VisitorKind.DayVisitor)
                {
                    var group = Registry.FindGroup(v.GroupId);
                    if (group != null)
                    {
                        group.VenueStopDay = day; // a partygoer drives off after coming down, without a valley stop
                    }
                }

                v.StopSlopeId = slope.Id;
                v.Along = stop.Along;
                v.Route.Clear();
                WalkToVenue(v, venue, kind);
                return true;
            }

            return false;
        }

        /// <summary>The time a partygoer who arrived at <paramref name="t"/> leaves: between max(arrival + 45 min, 17:00) and 19:00.</summary>
        private double PartyLeaveTime(long t)
        {
            var day = DayOf(t);
            var lo = math.max(t + Tuning.PartyMinMinutes * 60.0, At(day, 17.0));
            var hi = (double)At(day, VenueHours.PartyCloses);
            if (lo > hi)
            {
                lo = hi;
            }

            return lo + _agentRandom.NextFloat() * (hi - lo);
        }

        /// <summary>
        /// After a lunch or party stop: back on the slope they left, at the stop, skiing on. Without that slope a partygoer
        /// walks down to their home and a luncher skis on along a slope under them or walks to the nearest place with a way on.
        /// </summary>
        private void LeaveMountainVenue(IVisitorWorld world, Visitor v, long now)
        {
            var wasParty = v.VenueStop == StopParty;
            v.VenueId = -1;
            v.VenueStop = StopEvening;
            v.VenuesLeft = 0;
            var edge = v.StopSlopeId >= 0 ? FindEdge(_network, NetworkEdgeKind.Slope, v.StopSlopeId) : -1;
            v.StopSlopeId = -1;
            if (edge >= 0 && _network.Slopes.TryGetValue(_network.Edges[edge].RefId, out var slope))
            {
                var e = _network.Edges[edge];
                v.State = VisitorState.Skiing;
                v.Edge = edge;
                v.Node = e.To;
                v.Along = math.clamp(v.Along, slope.OfficialStart, slope.OfficialEnd);
                v.Position = slope.PointAt(v.Along, out _);
                v.Route.Clear();
                return;
            }

            if (wasParty)
            {
                WalkHome(world, v);
                return;
            }

            // The slope is gone: ski on along one under them, else to the nearest place with a way on (stuck-routing design §4).
            v.Route.Clear();
            if (SkiOnFromHere(v))
            {
                return;
            }

            var node = NearestWayOn(v);
            if (node < 0)
            {
                WalkHome(world, v);
                return;
            }

            v.Node = node;
            v.Edge = -1;
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToNearest; // not a lift they chose: at a lift base they choose on arrival (lift-choice design D2)
            v.WalkTarget = _network.Nodes[node].Position;
        }
    }
}
