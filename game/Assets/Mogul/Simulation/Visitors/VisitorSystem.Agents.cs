using System;
using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// The agents (design §4, visitor-day-routine and visitor-movement specs): arrivals, going out, walking, queues,
    /// rides, skiing, slope choice, the 16:00 homeward rule, evening venues, the night and departures, and stuck
    /// detection. Decisions draw from the agent stream; visitors are handled in id order.
    /// </summary>
    public sealed partial class VisitorSystem
    {
        private const byte ToNode = 0;
        private const byte ToHome = 1;
        private const byte ToVenue = 2;

        /// <summary>
        /// Gliding on skis or board through a slope zone: from a lift exit onto the piste, or from a slope's official end
        /// point to a lift's queue entrance (game-play-piste-lift-connections design §8). Moves at the glide speed and is
        /// drawn skiing; on arrival it is the same as walking to a node.
        /// </summary>
        public const byte Glide = 10;

        /// <summary>
        /// Walking to (or standing at) a node the visitor was put on, not one they chose (game-play-visitor-lift-choice-queues
        /// design D2): not counted as heading for a lift; at a lift base they choose their lift on arrival.
        /// </summary>
        private const byte ToNearest = 11;

        /// <summary>Whether a visitor is gliding through a zone on skis or board (drawn in the skiing pose).</summary>
        public static bool IsGliding(Visitor v) => v != null && v.State == VisitorState.Walking && v.WalkPurpose == Glide;

        /// <summary>The glide speed (m/s), never below 1 m/s so old tuning assets without it still move.</summary>
        private float GlideSpeed => Tuning.GlideSpeed > 1f ? Tuning.GlideSpeed : 4f;

        /// <summary>Seconds between retries of a visitor with no way on.</summary>
        private const double RetrySeconds = 30.0;

        /// <summary>A stable key for a node of any network build: kind, place kind and lift, zone or place id.</summary>
        public static long KeyOf(NetworkNode node) =>
            node == null ? -1L : ((long)node.Kind << 40) | ((long)node.PlaceKind << 32) | (uint)node.RefId;

        private static string StuckPlaceName(NetworkNode node) => node == null ? "an unknown place"
            : node.Kind == NetworkNodeKind.LiftExit ? "the top of " + node.Name
            : node.Kind == NetworkNodeKind.LiftBase ? "the bottom of " + node.Name
            : node.Name;

        // --- groups ----------------------------------------------------------------------------------------------

        private void UpdateGroups(IVisitorWorld world, long now)
        {
            var hour = HourOf(now);
            var day = DayOf(now);
            List<int> leaving = null;
            List<int> turnedAway = null;
            foreach (var group in Registry.Groups)
            {
                if (!group.HasArrived)
                {
                    if (group.ArriveAt <= now)
                    {
                        // A day visitor group whose car has not picked a lot yet (game-play-main-road-cars design D4) waits
                        // for it in a game, where the cars choose; without cars it takes the first lot with room on
                        // arrival or is turned away.
                        if (group.Kind == VisitorKind.DayVisitor && group.HomeKind == VisitorHomeKind.ParkingLot && group.HomeId < 0)
                        {
                            if (CarsChooseLots)
                            {
                                continue;
                            }

                            if (!TakeLotOnArrival(world, group))
                            {
                                (turnedAway ??= new List<int>()).Add(group.Id);
                                continue;
                            }
                        }

                        Arrive(world, group, now);
                    }

                    continue;
                }

                // Going out (stay guests at their start time, day visitors on arrival), only with a ski loop.
                if (!double.IsNaN(group.GoOutAt) && group.GoOutAt <= now)
                {
                    if (hour >= Tuning.LiftHours.CloseHour || hour >= Tuning.NightHour)
                    {
                        group.GoOutAt = double.NaN;
                    }
                    else if (_network.HasSkiLoop)
                    {
                        group.GoOutAt = double.NaN;
                        foreach (var id in group.Members)
                        {
                            var v = Registry.Find(id);
                            if (v.State == VisitorState.InAccommodation)
                            {
                                GoOut(v, now);
                            }
                        }
                    }
                }

                if (group.Kind == VisitorKind.DayVisitor)
                {
                    if (!double.IsNaN(group.LeaveAt) && now >= group.LeaveAt && AllHome(group))
                    {
                        // Back at the lot after 16:30: maybe one venue first (game-play-food-drink-catalogue-expansion design §5).
                        if (!TryDayVenueStop(world, group, now))
                        {
                            (leaving ??= new List<int>()).Add(group.Id);
                        }
                    }

                    continue;
                }

                // Evening: from the lifts' closing hour stay guests plan their venues; more valley bars near home mean more of
                // them go out and for more stops (game-play-food-drink-catalogue-expansion design §5).
                if (hour >= Tuning.LiftHours.CloseHour && hour < Tuning.NightHour && group.EveningPlannedDay != day)
                {
                    group.EveningPlannedDay = day;
                    foreach (var id in group.Members)
                    {
                        PlanEvening(world, group, Registry.Find(id), now);
                    }
                }

                foreach (var id in group.Members)
                {
                    var v = Registry.Find(id);
                    if (hour >= Tuning.NightHour || world.Venues.Count == 0)
                    {
                        continue;
                    }

                    // Leaving a venue is the venue step's (VisitorSystem.Venues.cs).
                    if (v.State == VisitorState.InAccommodation && v.VenuesLeft > 0 && v.WaitUntil <= now && hour >= Tuning.LiftHours.CloseHour)
                    {
                        GoToEveningVenue(world, v, now);
                    }
                }
            }

            if (turnedAway != null)
            {
                foreach (var g in turnedAway)
                {
                    CountTurnedAway(DayOf(now), Registry.FindGroup(g)?.Members.Count ?? 0);
                    RemoveGroup(g);
                }
            }

            if (leaving != null)
            {
                foreach (var g in leaving)
                {
                    LeaveResort(Registry.FindGroup(g), now);
                    RemoveGroup(g);
                }
            }
        }

        /// <summary>
        /// True in a game, where each day visitor car picks its lot when it enters the map (game-play-main-road-cars design
        /// D4). False without cars (tests of the visitor system alone): a group then takes a lot when it arrives.
        /// </summary>
        [field: Mogul.Simulation.Saving.NotSaved("Set by the session when it creates the visitor system.")]
        public bool CarsChooseLots { get; set; }

        /// <summary>Day visitors turned away today because no lot had room (counted by the cars in a game).</summary>
        public int TurnedAwayToday { get; set; }

        /// <summary>The day <see cref="TurnedAwayToday"/> counts.</summary>
        public long TurnedAwayDay { get; set; } = -1;

        /// <summary>Adds <paramref name="visitors"/> to the turned-away count of <paramref name="day"/>.</summary>
        public void CountTurnedAway(long day, int visitors)
        {
            if (TurnedAwayDay != day)
            {
                TurnedAwayDay = day;
                TurnedAwayToday = 0;
            }

            TurnedAwayToday += visitors;
        }

        /// <summary>Without cars: the first lot with visitor room for the whole group today.</summary>
        private bool TakeLotOnArrival(IVisitorWorld world, VisitorGroup group)
        {
            foreach (var lot in world.ParkingLots)
            {
                if (lot.Capacity - DayVisitorsAt(lot.Id, group.StayStartDay) >= group.Members.Count)
                {
                    group.HomeId = lot.Id;
                    return true;
                }
            }

            return false;
        }

        private bool AllHome(VisitorGroup group)
        {
            foreach (var id in group.Members)
            {
                if (Registry.Find(id).State != VisitorState.InAccommodation)
                {
                    return false;
                }
            }

            return true;
        }

        private void Arrive(IVisitorWorld world, VisitorGroup group, long now)
        {
            group.HasArrived = true;
            var home = HomePosition(world, group.HomeKind, group.HomeId);
            foreach (var id in group.Members)
            {
                var v = Registry.Find(id);
                v.State = VisitorState.InAccommodation;
                v.HomeKind = group.HomeKind; // the car may have picked the lot only now (game-play-main-road-cars D4)
                v.HomeId = group.HomeId;
                v.Position = v.PreviousPosition = home;
                v.Node = -1;
                v.Edge = -1;
                DailyVisitors.Record(id);
            }

            Pay(world, group, now);
            OnArrived(world, group, now);
            var day = DayOf(now);
            group.MorningPlannedDay = day;
            if (group.Kind == VisitorKind.DayVisitor)
            {
                group.GoOutAt = now;
            }
            else
            {
                group.GoOutAt = HourOf(now) >= Tuning.LateArrivalHour
                    ? double.NaN
                    : math.max(now, At(day, _agentRandom.NextFloat(Tuning.LiftHours.EarlyQueueHour, Tuning.GoOutLatestHour)));
            }

            GroupArrived?.Invoke(group);
        }

        /// <summary>
        /// A group whose car found no lot with room (game-play-main-road-cars design D4): it never arrives, its members are
        /// counted as turned away today and the group is removed.
        /// </summary>
        public void TurnAway(int groupId, long now)
        {
            var group = Registry.FindGroup(groupId);
            if (group == null || group.HasArrived)
            {
                return;
            }

            CountTurnedAway(DayOf(now), group.Members.Count);
            RemoveGroup(groupId);
        }

        private void RemoveGroup(int groupId)
        {
            var group = Registry.FindGroup(groupId);
            if (group == null)
            {
                return;
            }

            foreach (var id in group.Members)
            {
                var v = Registry.Find(id);
                if (v != null)
                {
                    LeaveCarrier(v);
                    LeaveQueue(v);
                    ClearStuck(v);
                    Feed.Forget(id);
                }
            }

            Registry.RemoveGroup(groupId);
        }

        // --- fixed times -----------------------------------------------------------------------------------------

        private void Depart(long time)
        {
            var day = DayOf(time);
            var gone = new List<int>();
            foreach (var group in Registry.Groups)
            {
                if (group.Kind == VisitorKind.StayGuest && group.HasArrived && group.DepartureDay <= day)
                {
                    gone.Add(group.Id);
                }
            }

            foreach (var g in gone)
            {
                LeaveResort(Registry.FindGroup(g), time);
                RemoveGroup(g);
            }
        }

        private void Homeward(IVisitorWorld world, long time)
        {
            foreach (var group in Registry.Groups)
            {
                group.GoOutAt = double.NaN;
            }

            // Visitors waiting with no way on look again now (the way home may exist).
            foreach (var v in Registry.All)
            {
                if (!double.IsNaN(v.NoWaySince))
                {
                    v.WaitUntil = time;
                }
            }
        }

        private void ReturnStuck(IVisitorWorld world, long time)
        {
            var day = DayOf(time);
            if (StatsDay != day)
            {
                StatsDay = day;
                StuckToday = 0;
            }

            foreach (var v in Registry.All)
            {
                if (v.State == VisitorState.Stuck)
                {
                    StuckToday++;
                    SendHome(world, v);
                }
            }
        }

        private void Night(IVisitorWorld world, long time)
        {
            var dayGroups = new List<int>();
            foreach (var group in Registry.Groups)
            {
                if (group.Kind == VisitorKind.DayVisitor)
                {
                    dayGroups.Add(group.Id);
                }
            }

            foreach (var g in dayGroups)
            {
                LeaveResort(Registry.FindGroup(g), time);
                RemoveGroup(g);
            }

            foreach (var v in Registry.All)
            {
                if (v.State != VisitorState.Expected)
                {
                    EndDay(v, time); // a stay guest's day ends with the night (visitor-ratings "Day rating")
                }

                v.VenuesLeft = 0;
                v.VenueStop = StopEvening;
                v.VenueVisitsToday = 0;
                v.StopSlopeId = -1;
                v.RetailId = -1;
                v.RetailPhase = 0;
                v.SalesPhase = 0;
                v.ToiletPhase = 0;
                v.LockerRoom = -1;
                HealOvernight(v);
                if (v.State != VisitorState.Expected && v.State != VisitorState.InAccommodation && !KeepOutAtNight(v))
                {
                    SendHome(world, v);
                }
            }

            NightMood();
            Queues.Clear();
            _rentalLines.Clear();
            _passLines.Clear();
            _toiletLines.Clear();
            Stuck.Clear();
            QueueStats.CloseDay();
        }

        /// <summary>Puts a visitor in their accommodation at once (18:00 stuck return, the night).</summary>
        private void SendHome(IVisitorWorld world, Visitor v)
        {
            LeaveCarrier(v);
            LeaveQueue(v);
            ClearStuck(v);
            v.State = VisitorState.InAccommodation;
            v.Position = v.PreviousPosition = HomePosition(world, v.HomeKind, v.HomeId);
            v.Node = v.Edge = -1;
            v.VenueId = -1;
            v.Route.Clear();
        }

        // --- network ---------------------------------------------------------------------------------------------

        [Mogul.Simulation.Saving.NotSaved("Only compares network builds within a run.")]
        private ResortNetwork _previousNetwork;

        private void OnNetworkChanged(long now)
        {
            var old = _previousNetwork;
            _previousNetwork = _network;
            if (old == null)
            {
                return;
            }

            var stuck = new List<Visitor>();
            foreach (var v in Registry.All)
            {
                v.Route.Clear();
                switch (v.State)
                {
                    case VisitorState.Riding:
                    case VisitorState.Skiing:
                    {
                        var e = old.Edge(v.Edge);
                        var mapped = e == null ? -1 : FindEdge(_network, e.Kind, e.RefId);
                        if (mapped < 0)
                        {
                            if (v.State == VisitorState.Riding && e != null && e.Kind == NetworkEdgeKind.Ride)
                            {
                                // The lift is gone: its riders are set down at its top station (lift-riding spec).
                                v.Position = old.Nodes[e.To].Position;
                                v.Carrier = v.LiftId = -1;
                                _virtualCarriers.Remove(e.RefId);
                            }

                            v.Edge = -1;
                            var skier = v.State == VisitorState.Skiing;
                            if (skier && SkiOnFromHere(v))
                            {
                                break; // their slope is gone: they ski on along a slope under them (stuck-routing design §4)
                            }

                            v.Node = skier ? NearestWayOn(v) : NearestNode(v.Position);
                            v.State = VisitorState.Walking;
                            v.WalkPurpose = ToNearest; // put down, not chosen: a lift base compares its neighbours on arrival
                            v.WalkTarget = v.Node >= 0 ? _network.Nodes[v.Node].Position : v.Position;
                        }
                        else
                        {
                            v.Edge = mapped;
                            v.Node = _network.Edges[mapped].To;
                        }

                        break;
                    }

                    case VisitorState.Walking when v.WalkPurpose == ToNode || v.WalkPurpose == Glide || v.WalkPurpose == ToNearest:
                    case VisitorState.Queueing:
                    case VisitorState.Stuck:
                        v.Node = MapNode(old, v.Node);
                        v.Edge = -1;
                        if (v.Node < 0 && v.State == VisitorState.Walking)
                        {
                            v.Node = NearestNode(v.Position);
                            v.WalkPurpose = ToNearest; // where they were going is gone: they choose again on arrival
                            v.WalkTarget = v.Node >= 0 ? _network.Nodes[v.Node].Position : v.Position;
                        }

                        break;
                }

                if (!double.IsNaN(v.NoWaySince) || v.State == VisitorState.Stuck)
                {
                    stuck.Add(v);
                }
            }

            // Queues of lifts that are gone empty out; their visitors decide again.
            var goneLifts = new List<int>();
            foreach (var pair in Queues)
            {
                if (!_network.Lifts.ContainsKey(pair.Key))
                {
                    goneLifts.Add(pair.Key);
                }
            }

            foreach (var lift in goneLifts)
            {
                foreach (var id in Queues[lift])
                {
                    var v = Registry.Find(id);
                    if (v != null)
                    {
                        v.State = VisitorState.Walking;
                        v.Node = NearestNode(v.Position);
                        v.WalkPurpose = ToNearest;
                        v.WalkTarget = v.Node >= 0 ? _network.Nodes[v.Node].Position : v.Position;
                    }
                }

                Queues.Remove(lift);
            }

            // Visitors with no way on try again at once: a new lift or slope may free them.
            foreach (var v in stuck)
            {
                v.WaitUntil = now;
            }
        }

        private int MapNode(ResortNetwork old, int index)
        {
            var node = old.Node(index);
            if (node == null)
            {
                return -1;
            }

            return node.Kind switch
            {
                NetworkNodeKind.LiftBase => _network.LiftBase(node.RefId),
                NetworkNodeKind.LiftExit => _network.LiftExit(node.RefId),
                NetworkNodeKind.Zone => _network.Zone(node.RefId),
                _ => _network.Place(node.PlaceKind, node.RefId),
            };
        }

        private static int FindEdge(ResortNetwork net, NetworkEdgeKind kind, int refId)
        {
            foreach (var e in net.Edges)
            {
                if (e.Kind == kind && e.RefId == refId)
                {
                    return e.Index;
                }
            }

            return -1;
        }

        /// <summary>
        /// A visitor set down mid-slope (game-play-visitor-stuck-routing design §4) skis on along an open slope whose strip
        /// holds them, from the nearest point of its run: one whose current colour below that point is within their
        /// skill, the nearest first; when every slope under them is above it, the easiest of those (design §6). True when they do.
        /// </summary>
        private bool SkiOnFromHere(Visitor v)
        {
            NetworkEdge best = null;
            var bestAlong = 0f;
            var bestDistance = float.MaxValue;
            var bestColour = int.MaxValue;
            foreach (var e in _network.Edges)
            {
                if (e.Kind != NetworkEdgeKind.Slope || e.StartAlong >= 0f || !_network.Slopes.TryGetValue(e.RefId, out var slope)
                    || _network.Nodes[e.From].RefId != slope.StartZoneId || IsSlopeClosed(e.RefId))
                {
                    continue; // a slope's own edge only, from its start zone
                }

                var (along, distance) = Nearest(slope, v.Position);
                if (distance > slope.HalfWidth || along < slope.OfficialStart || along >= slope.OfficialEnd)
                {
                    continue;
                }

                // Within skill counts as the easiest colour; above it the lower colour wins, then the nearer strip.
                var below = (int)_network.RunColourBelow(slope.Id, along);
                var colour = below <= (int)VisitorSkills.Hardest(v.Skill) ? -1 : below;
                if (colour > bestColour || (colour == bestColour && distance >= bestDistance))
                {
                    continue;
                }

                best = e;
                bestAlong = along;
                bestDistance = distance;
                bestColour = colour;
            }

            if (best == null)
            {
                return false;
            }

            StartRun(v, best);
            v.Along = bestAlong;
            return true;
        }

        /// <summary>The nearest zone or lift base with a way on at the visitor's skill; else the nearest node (design §4).</summary>
        private int NearestWayOn(Visitor v)
        {
            var best = -1;
            var bestD = float.MaxValue;
            foreach (var n in _network.Nodes)
            {
                if (n.Kind is not (NetworkNodeKind.Zone or NetworkNodeKind.LiftBase) || !_network.CanGetDown(n.Index, v.Skill))
                {
                    continue;
                }

                var d = math.distancesq(v.Position, n.Position);
                if (d < bestD)
                {
                    bestD = d;
                    best = n.Index;
                }
            }

            return best >= 0 ? best : NearestNode(v.Position);
        }

        private int NearestNode(float2 p)
        {
            var best = -1;
            var bestD = float.MaxValue;
            foreach (var n in _network.Nodes)
            {
                if (n.Kind == NetworkNodeKind.Building || n.Kind == NetworkNodeKind.ParkingLot)
                {
                    continue;
                }

                var d = math.distancesq(p, n.Position);
                if (d < bestD)
                {
                    bestD = d;
                    best = n.Index;
                }
            }

            return best;
        }

        private static float2 HomePosition(IVisitorWorld world, VisitorHomeKind kind, int id)
        {
            var list = kind == VisitorHomeKind.ParkingLot ? world.ParkingLots : world.Accommodations;
            foreach (var h in list)
            {
                if (h.Kind == kind && h.Id == id)
                {
                    return h.Position;
                }
            }

            return float2.zero;
        }

        private int HomeNode(Visitor v) => _network.Place(VisitorHomeKinds.PlaceKindOf(v.HomeKind), v.HomeId);

        // --- moving ----------------------------------------------------------------------------------------------

        /// <summary>
        /// Movement once per step (game-play-real-time-motion design §1): walking, skiing, riding and boarding advance by
        /// <paramref name="dt"/> motion seconds; decisions and timers use the step's end time <paramref name="now"/>.
        /// </summary>
        private void Move(IVisitorWorld world, long now, double dt)
        {
            var any = false;
            foreach (var v in Registry.All)
            {
                v.PreviousPosition = v.Position;
                any |= v.IsOutside;
            }

            if (dt <= 0.0)
            {
                return;
            }

            AdvanceMotion(dt);
            if (!any)
            {
                return;
            }

            CountRiders(world);
            Board(world, now);
            PlaceQueues((float)dt);
            foreach (var v in Registry.All)
            {
                if (v.IsOutside)
                {
                    StepVisitor(world, v, now, (float)dt);
                }
            }
        }

        private void StepVisitor(IVisitorWorld world, Visitor v, long t, float dt)
        {
            // A visitor with no way on retries now and then and is stuck after the wait.
            if (!double.IsNaN(v.NoWaySince))
            {
                if (t >= v.WaitUntil)
                {
                    v.WaitUntil = t + RetrySeconds;
                    Decide(world, v, t);
                }

                if (!double.IsNaN(v.NoWaySince) && v.State != VisitorState.Stuck && t - v.NoWaySince >= Tuning.StuckWaitSeconds)
                {
                    BecomeStuck(v, t);
                }

                return;
            }

            switch (v.State)
            {
                case VisitorState.Walking:
                {
                    var to = v.WalkTarget - v.Position;
                    var d = math.length(to);
                    var step = (v.WalkPurpose == Glide ? GlideSpeed : Tuning.WalkSpeed) * dt;
                    if (d > step)
                    {
                        v.Position += to / d * step;
                        break;
                    }

                    v.Position = v.WalkTarget;
                    if (v.WalkPurpose == Glide && _network.Edge(v.Edge) is { Kind: NetworkEdgeKind.Slope } onto && onto.From == v.Node)
                    {
                        StartRun(v, onto); // glided over from an overlapping zone: the run starts here
                        break;
                    }

                    v.Edge = -1;
                    if (v.WalkPurpose == ToHome)
                    {
                        v.State = VisitorState.InAccommodation;
                        v.Node = -1;
                        v.Route.Clear();
                    }
                    else if (v.WalkPurpose == ToRetail && v.RetailId >= 0)
                    {
                        if (v.RetailPhase == ToShopPhase)
                        {
                            ArriveAtShop(world, v, t);
                        }
                        else
                        {
                            ArriveAtRetail(v, t);
                        }
                    }
                    else if (v.WalkPurpose == ToSales && v.SalesPhase == 1)
                    {
                        ArriveAtSalesPoint(v, t);
                    }
                    else if (v.WalkPurpose == ToToilet && v.ToiletPhase == 1)
                    {
                        ArriveAtToilet(v, t);
                    }
                    else if (v.WalkPurpose == ToSchool)
                    {
                        ArriveAtSchool(world, v, t);
                    }
                    else if (v.WalkPurpose == ToGarden)
                    {
                        ArriveAtGarden(world, v, t);
                    }
                    else if (v.WalkPurpose == ToVenue)
                    {
                        ArriveAtVenue(world, v, t);
                    }
                    else if (v.WalkPurpose == ToClinic)
                    {
                        Admit(v, v.ClinicId, v.Position, t); // a minor walk-in (medical-treatment "Treatment time")
                    }
                    else if (v.Node >= 0 && _network.Nodes[v.Node].Kind is NetworkNodeKind.Building or NetworkNodeKind.ParkingLot
                             && v.Node == HomeNode(v))
                    {
                        if (!TryWalkToShop(world, v, t))
                        {
                            v.State = VisitorState.InAccommodation;
                            v.Node = -1;
                            v.Route.Clear();
                        }
                    }
                    else
                    {
                        Decide(world, v, t, v.WalkPurpose == ToNode || v.WalkPurpose == Glide);
                    }

                    break;
                }

                case VisitorState.Riding:
                    Ride(world, v, t);
                    break;

                case VisitorState.InLesson:
                    StepGardenPupil(world, v, t);
                    break;

                case VisitorState.Skiing:
                {
                    var e = _network.Edge(v.Edge);
                    if (e == null || !_network.Slopes.TryGetValue(e.RefId, out var slope))
                    {
                        v.Edge = -1;
                        Decide(world, v, t);
                        break;
                    }

                    var alongBefore = v.Along;
                    var speed = Tuning.SkiSpeed(PaceOf(v));
                    if (!VisitorSkills.CanSki(v.Skill, e.Colour))
                    {
                        // Above their skill: on down slowly, and say so once (game-play-visitor-stuck-routing design §6).
                        speed *= Tuning.TooDifficultPace;
                        ComplainTooDifficult(v, e.RefId, t);
                    }

                    if (v.Injury == InjurySeverity.Minor)
                    {
                        speed *= InjuryTuning.MinorPace; // the rest of the run at half speed (visitor-injuries "Minor injury")
                    }

                    v.Along += speed * dt;
                    if (v.PendingInjury != InjurySeverity.None && v.Along >= v.InjuryAt && ReachInjury(v, slope, e.RefId, t))
                    {
                        break; // a moderate injury: they lie here
                    }

                    if (v.Injury == InjurySeverity.None && TryMountainStop(world, v, slope, alongBefore, t))
                    {
                        break; // a lunch stop or a party (game-play-food-drink-catalogue-expansion design §4, §6)
                    }

                    if (v.Along >= slope.OfficialEnd)
                    {
                        // The run ends at the official end point; from there the visitor glides on (design §8).
                        OnRunFinished(v, e.RefId, e.Colour, t);
                        v.Edge = -1;
                        v.Node = e.To;
                        v.Position = slope.OfficialEndPoint;
                        if (v.Injury == InjurySeverity.Minor)
                        {
                            LeaveSlopeInjured(world, v, t);
                            break;
                        }

                        Decide(world, v, t);
                    }
                    else
                    {
                        var p = slope.PointAt(v.Along, out var dir);
                        v.Position = p + new float2(-dir.y, dir.x) * (v.Offset * slope.HalfWidth * Tuning.SkiSpread);
                    }

                    break;
                }
            }
        }

        /// <summary>
        /// Picks the visitor's next move at its node (design §4). <paramref name="chose"/>: the visitor walked here by their
        /// own choice (game-play-visitor-lift-choice-queues design D2), so at a lift base they join it without choosing again.
        /// </summary>
        private void Decide(IVisitorWorld world, Visitor v, double t, bool chose = false)
        {
            var node = _network.Node(v.Node);
            if (node == null)
            {
                NoWay(v, t);
                return;
            }

            if (node.Kind != NetworkNodeKind.Zone)
            {
                v.Position = node.Position; // in a zone the visitor stays where it arrived (an exit or an official end point)
            }
            if (DecideInLesson(world, v, node, t))
            {
                return;
            }

            var homeward = HourOf((long)t) >= Tuning.LiftHours.CloseHour || DayEnded(v, DayOf((long)t));
            if (!homeward && v.Kind == VisitorKind.DayVisitor)
            {
                var g = Registry.FindGroup(v.GroupId);
                homeward = g != null && !double.IsNaN(g.LeaveAt) && t >= g.LeaveAt;
            }

            if (homeward)
            {
                v.LockerRoom = -1; // heading home: the locker is emptied and free again (game-play-guest-amenities design §6)
                if (v.Route.Count == 0 && TryWalkToShop(world, v, (long)t))
                {
                    return;
                }

                if (v.Route.Count == 0 && !PlanHome(v))
                {
                    if (!SkiTooDifficult(v, node))
                    {
                        NoWay(v, t);
                    }

                    return;
                }

                FollowRoute(v);
                return;
            }

            // On the way to a lift by shuttle: at the stop, queue for the bus (game-play-parking-roads-shuttle 4.5).
            if (node.Kind == NetworkNodeKind.BusStop && v.Route.Count > 0 && _network.Edge(v.Route[0])?.From == v.Node)
            {
                FollowRoute(v);
                return;
            }

            // A toilet at a lift top or slope end below 35 comfort (game-play-guest-amenities design §5).
            if (TryWalkToToilet(world, v, node))
            {
                return;
            }

            // No pass for today yet: to a sales point first; without one today, home (design §3).
            if (node.Kind == NetworkNodeKind.LiftBase && SellsAtSalesPoints(world))
            {
                var today = DayOf((long)t);
                if (NeedsPass(v, today) && TryWalkToSalesPoint(world, v, (long)t))
                {
                    return;
                }

                if (WithoutPassToday(v, today))
                {
                    if (v.Route.Count == 0 && !PlanHome(v))
                    {
                        NoWay(v, t);
                        return;
                    }

                    FollowRoute(v);
                    return;
                }
            }

            switch (node.Kind)
            {
                case NetworkNodeKind.LiftBase:
                    if (!QueuesOpenAt(t))
                    {
                        break;
                    }

                    // A visitor who chose this lift joins its queue without choosing again (no back and forth); one who
                    // was put here (out of a pass office, rental, toilet or lesson, or a closed queue) compares it, with no
                    // walk, with the lift bases within the walk radius (game-play-visitor-lift-choice-queues design D2).
                    if (chose && LiftUsable(node.RefId, v.Skill))
                    {
                        Join(v, node.RefId);
                        Way(v);
                        return;
                    }

                    if (GoForLift(v, node))
                    {
                        return;
                    }

                    break;

                case NetworkNodeKind.LiftExit:
                case NetworkNodeKind.Zone:
                {
                    var choice = ChooseOnMountain(v, node);
                    if (choice >= 0)
                    {
                        Travel(v, _network.Edges[choice]);
                        Way(v);
                        return;
                    }

                    break;
                }

                default:
                {
                    var choice = NearestStart(v, node);
                    if (choice >= 0)
                    {
                        Travel(v, _network.Edges[choice]);
                        Way(v);
                        return;
                    }

                    break;
                }
            }

            // No way on during the day: walk home if there is a way, otherwise wait (and get stuck).
            if (PlanHome(v))
            {
                FollowRoute(v);
                return;
            }

            if (SkiTooDifficult(v, node))
            {
                return;
            }

            NoWay(v, t);
        }

        /// <summary>
        /// The last resort before getting stuck (game-play-visitor-stuck-routing design §6): with no slope within skill, no
        /// lift and no way home, the visitor skis the easiest open slope from here, at once. True when they do.
        /// </summary>
        private bool SkiTooDifficult(Visitor v, NetworkNode node)
        {
            var choice = TooDifficultSlope(v, node);
            if (choice < 0)
            {
                return false;
            }

            Travel(v, _network.Edges[choice]);
            Way(v);
            return true;
        }

        /// <summary>
        /// From a zone: the open slope above the visitor's skill whose end has a way on at its colour, the lowest colour
        /// first, else the lowest-coloured open slope. From a lift exit: the glide into a zone that has such a slope.
        /// </summary>
        private int TooDifficultSlope(Visitor v, NetworkNode node)
        {
            if (node.Kind == NetworkNodeKind.LiftExit)
            {
                foreach (var ei in node.Out)
                {
                    var e = _network.Edges[ei];
                    if (e.Kind == NetworkEdgeKind.Connect && _network.Nodes[e.To].Kind == NetworkNodeKind.Zone && TooDifficultSlope(v, _network.Nodes[e.To]) >= 0)
                    {
                        return ei;
                    }
                }

                return -1;
            }

            if (node.Kind != NetworkNodeKind.Zone)
            {
                return -1;
            }

            var best = -1;
            var bestColour = int.MaxValue;
            var bestWayOn = false;
            foreach (var ei in node.Out)
            {
                var e = _network.Edges[ei];
                if (e.Kind != NetworkEdgeKind.Slope || IsSlopeClosed(e.RefId) || VisitorSkills.CanSki(v.Skill, e.Colour))
                {
                    continue;
                }

                var wayOn = _network.EasiestWayDown[e.To] <= (int)e.Colour;
                if ((wayOn && !bestWayOn) || (wayOn == bestWayOn && (int)e.Colour < bestColour))
                {
                    best = ei;
                    bestColour = (int)e.Colour;
                    bestWayOn = wayOn;
                }
            }

            return best;
        }

        /// <summary>From a building or lot: the nearest allowed lift base or zone with a slope at the visitor's level.</summary>
        private int NearestStart(Visitor v, NetworkNode node) => BestStart(v, node, false);

        /// <summary>
        /// Takes the next edge of the planned route; a ride on it (a gondola riding down) is joined at its queue.
        /// </summary>
        private void FollowRoute(Visitor v)
        {
            var next = _network.Edges[v.Route[0]];
            v.Route.RemoveAt(0);
            if (next.Kind == NetworkEdgeKind.Ride)
            {
                Join(v, next.RefId);
                return;
            }

            if (next.Kind == NetworkEdgeKind.Bus)
            {
                TakeBus(v, next);
                return;
            }

            Travel(v, next);
            Way(v);
        }

        /// <summary>Whether <paramref name="liftId"/> is a gondola leg riding down (gondola design §6).</summary>
        private bool IsDownLeg(int liftId) => _network.Lifts.TryGetValue(liftId, out var lift) && lift.Down;

        /// <summary>Whether the visitor may take <paramref name="e"/> from <paramref name="node"/> towards a lift or a zone.</summary>
        private bool StartAllowed(Visitor v, NetworkNode node, NetworkEdge e, bool onMountain, bool allowDown)
        {
            if (onMountain ? e.Kind is not (NetworkEdgeKind.Connect or NetworkEdgeKind.Walk) : e.Kind != NetworkEdgeKind.Walk)
            {
                return false;
            }

            var to = _network.Nodes[e.To];
            if (to.Kind == NetworkNodeKind.LiftBase)
            {
                return (allowDown || !IsDownLeg(to.RefId)) && LiftUsable(to.RefId, v.Skill);
            }

            return to.Kind == NetworkNodeKind.Zone && (onMountain
                ? node.Kind == NetworkNodeKind.LiftExit && (HasSkiableSlope(v, to) || HasAllowedLift(v, to))
                : HasSkiableSlope(v, to));
        }

        /// <summary>
        /// Where to go from a zone, lift exit, building or lot (game-play-lift-queues design §3). Whether to walk to a zone or
        /// to a lift follows the old nearest rule (the nearest allowed lift against the nearest zone). Among the lifts the
        /// visitor takes the lowest walk time plus wait (queue and those already walking there); lifts at the long-queue
        /// wait or more, or Stopped, only when every lift is; ties go to the shorter walk, then the lower lift id.
        /// </summary>
        private int BestStart(Visitor v, NetworkNode node, bool onMountain)
        {
            // A gondola riding down only when there is nothing else (gondola design §6): it is the way down, not a lift to pick.
            var best = BestStart(v, node, onMountain, false);
            return best >= 0 ? best : BestStart(v, node, onMountain, true);
        }

        private int BestStart(Visitor v, NetworkNode node, bool onMountain, bool allowDown)
        {
            var nearestZone = -1;
            var nearestZoneLength = float.MaxValue;
            var nearestLiftLength = float.MaxValue;
            var anyShort = false;
            foreach (var ei in node.Out)
            {
                var e = _network.Edges[ei];
                if (!StartAllowed(v, node, e, onMountain, allowDown))
                {
                    continue;
                }

                if (_network.Nodes[e.To].Kind != NetworkNodeKind.LiftBase)
                {
                    if (e.Length < nearestZoneLength)
                    {
                        nearestZone = ei;
                        nearestZoneLength = e.Length;
                    }

                    continue;
                }

                nearestLiftLength = math.min(nearestLiftLength, e.Length);
                anyShort |= !IsLongWait(WaitAt(_network.Nodes[e.To]));
            }

            if (nearestZone >= 0 && nearestZoneLength < nearestLiftLength)
            {
                return nearestZone;
            }

            var best = -1;
            var bestCost = double.MaxValue;
            var bestLength = float.MaxValue;
            var bestRef = int.MaxValue;
            var speed = math.max(0.1f, Tuning.WalkSpeed);
            foreach (var ei in node.Out)
            {
                var e = _network.Edges[ei];
                var to = _network.Nodes[e.To];
                if (to.Kind != NetworkNodeKind.LiftBase || !StartAllowed(v, node, e, onMountain, allowDown))
                {
                    continue;
                }

                var wait = WaitAt(to);
                if (anyShort && IsLongWait(wait))
                {
                    continue;
                }

                var cost = e.Length / speed + (!LiftQueueStats.IsNumber(wait) ? StoppedCostSeconds : wait * 60.0);
                if (cost < bestCost - 1e-6
                    || (math.abs(cost - bestCost) <= 1e-6 && (e.Length < bestLength || (e.Length == bestLength && to.RefId < bestRef))))
                {
                    best = ei;
                    bestCost = cost;
                    bestLength = e.Length;
                    bestRef = to.RefId;
                }
            }

            if (best >= 0)
            {
                HeadFor(bestRef);
            }

            return best;
        }

        private bool HasSkiableSlope(Visitor v, NetworkNode zone)
        {
            foreach (var ei in zone.Out)
            {
                var e = _network.Edges[ei];
                if (e.Kind == NetworkEdgeKind.Slope && SlopeAllowed(v, e))
                {
                    return true;
                }
            }

            return false;
        }

        private bool SlopeAllowed(Visitor v, NetworkEdge e) =>
            !IsSlopeClosed(e.RefId) &&
            VisitorSkills.CanSki(v.Skill, e.Colour) && _network.CanGetDown(e.To, v.Skill);

        /// <summary>
        /// At a lift exit or zone: a slope the visitor can ski (enjoyed colours weigh more), else the nearest allowed
        /// lift through a connection or walk, else (a lift exit) the connection into its zone.
        /// </summary>
        private int ChooseOnMountain(Visitor v, NetworkNode node)
        {
            var total = 0f;
            foreach (var ei in node.Out)
            {
                var e = _network.Edges[ei];
                if (e.Kind == NetworkEdgeKind.Slope && SlopeAllowed(v, e))
                {
                    total += VisitorSkills.Enjoys(v.Skill, e.Colour) ? Tuning.EnjoyedColourWeight : 1f;
                }
            }

            if (total > 0f)
            {
                var roll = _agentRandom.NextFloat() * total;
                var last = -1;
                foreach (var ei in node.Out)
                {
                    var e = _network.Edges[ei];
                    if (e.Kind != NetworkEdgeKind.Slope || !SlopeAllowed(v, e))
                    {
                        continue;
                    }

                    last = ei;
                    roll -= VisitorSkills.Enjoys(v.Skill, e.Colour) ? Tuning.EnjoyedColourWeight : 1f;
                    if (roll < 0f)
                    {
                        return ei;
                    }
                }

                return last;
            }

            return BestStart(v, node, true);
        }

        private bool HasAllowedLift(Visitor v, NetworkNode zone)
        {
            foreach (var ei in zone.Out)
            {
                var to = _network.Nodes[_network.Edges[ei].To];
                if (to.Kind == NetworkNodeKind.LiftBase && LiftUsable(to.RefId, v.Skill))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The shortest way home over slopes the visitor can ski, connections, walks and gondolas riding down (no rides up).</summary>
        private bool PlanHome(Visitor v)
        {
            v.Route.Clear();
            var home = HomeNode(v);
            if (home < 0 || v.Node < 0)
            {
                return false;
            }

            if (home == v.Node)
            {
                return false;
            }

            var n = _network.Nodes.Count;
            var dist = new float[n];
            var via = new int[n];
            var done = new bool[n];
            for (var i = 0; i < n; i++)
            {
                dist[i] = float.MaxValue;
                via[i] = -1;
            }

            dist[v.Node] = 0f;
            while (true)
            {
                var u = -1;
                for (var i = 0; i < n; i++)
                {
                    if (!done[i] && dist[i] < float.MaxValue && (u < 0 || dist[i] < dist[u]))
                    {
                        u = i;
                    }
                }

                if (u < 0 || u == home)
                {
                    break;
                }

                done[u] = true;
                foreach (var ei in _network.Nodes[u].Out)
                {
                    var e = _network.Edges[ei];
                    if ((e.Kind == NetworkEdgeKind.Ride && !IsDownLeg(e.RefId))
                        || (e.Kind == NetworkEdgeKind.Slope && (!VisitorSkills.CanSki(v.Skill, e.Colour) || IsSlopeClosed(e.RefId))))
                    {
                        continue;
                    }

                    // Walks end at buildings only when the building is home.
                    var to = _network.Nodes[e.To];
                    if ((to.Kind == NetworkNodeKind.Building || to.Kind == NetworkNodeKind.ParkingLot) && e.To != home)
                    {
                        continue;
                    }

                    var d = dist[u] + e.Cost; // seconds: walking time, or the bus time (design D6)
                    if (d < dist[e.To])
                    {
                        dist[e.To] = d;
                        via[e.To] = ei;
                    }
                }
            }

            if (via[home] < 0)
            {
                return false;
            }

            for (var at = home; at != v.Node; at = _network.Edges[via[at]].From)
            {
                v.Route.Insert(0, via[at]);
            }

            return true;
        }

        private void Travel(Visitor v, NetworkEdge e)
        {
            Way(v);
            v.Edge = e.Index;
            v.Along = 0f;
            v.Node = e.To;
            if (e.Kind == NetworkEdgeKind.Slope && GlidesOnto(e, out var start))
            {
                // A slope starting in an overlapping zone: glide to its official start point first (stuck-routing design §3).
                v.Node = e.From;
                v.State = VisitorState.Walking;
                v.WalkPurpose = Glide;
                v.WalkTarget = start;
            }
            else if (e.Kind == NetworkEdgeKind.Slope)
            {
                StartRun(v, e);
            }
            else if (e.Kind == NetworkEdgeKind.Ride)
            {
                v.State = VisitorState.Riding;
            }
            else if (e.Kind == NetworkEdgeKind.Connect && GlideTarget(e, out var target))
            {
                v.State = VisitorState.Walking;
                v.WalkPurpose = Glide;
                v.WalkTarget = target;
            }
            else
            {
                v.State = VisitorState.Walking;
                v.WalkPurpose = ToNode;
                v.WalkTarget = _network.Nodes[e.To].Position;
            }
        }

        /// <summary>Starts skiing slope edge <paramref name="e"/>: from its official start, or partway down for a junction-style way on.</summary>
        private void StartRun(Visitor v, NetworkEdge e)
        {
            v.State = VisitorState.Skiing;
            v.Edge = e.Index;
            v.Node = e.To;
            // From a junction zone the skier joins the host partway down (game-play-slope-merging design D4).
            v.Along = e.StartAlong >= 0f ? e.StartAlong : _network.Slopes.TryGetValue(e.RefId, out var slope) ? slope.OfficialStart : 0f;
            RollInjury(v, e); // one injury roll per run (game-play-ski-patrol-rescue design §3)
        }

        /// <summary>
        /// Whether slope edge <paramref name="e"/> leaves from a zone that only overlaps the slope's start zone, so the
        /// skier glides to its official start point <paramref name="start"/> first (game-play-visitor-stuck-routing design §3).
        /// </summary>
        private bool GlidesOnto(NetworkEdge e, out float2 start)
        {
            start = default;
            var from = _network.Nodes[e.From];
            if (e.StartAlong >= 0f || from.Kind != NetworkNodeKind.Zone || !_network.Slopes.TryGetValue(e.RefId, out var slope)
                || slope.StartZoneId == from.RefId)
            {
                return false;
            }

            start = slope.OfficialStartPoint;
            return true;
        }

        /// <summary>
        /// Where a glide along connection <paramref name="e"/> ends (game-play-piste-lift-connections design §8): from a lift
        /// exit, the nearest official start point of the slopes leaving the zone; into a lift base, its queue entrance.
        /// Connections that touch no zone (gondola stations) are walked.
        /// </summary>
        private bool GlideTarget(NetworkEdge e, out float2 target)
        {
            var from = _network.Nodes[e.From];
            var to = _network.Nodes[e.To];
            target = to.Position;
            if (from.Kind == NetworkNodeKind.Zone && to.Kind == NetworkNodeKind.LiftBase)
            {
                return true;
            }

            if (from.Kind != NetworkNodeKind.LiftExit || to.Kind != NetworkNodeKind.Zone)
            {
                return false;
            }

            var best = float.MaxValue;
            foreach (var slope in _network.Slopes.Values)
            {
                if (slope.StartZoneId == to.RefId)
                {
                    var p = slope.OfficialStartPoint;
                    var d = math.distancesq(from.Position, p);
                    if (d < best)
                    {
                        best = d;
                        target = p;
                    }
                }
            }

            return true;
        }

        private void Join(Visitor v, int liftId)
        {
            Way(v);
            if (!Queues.TryGetValue(liftId, out var queue))
            {
                Queues[liftId] = queue = new List<int>();
            }

            v.State = VisitorState.Queueing;
            v.Edge = -1;
            v.QueuedAt = MotionSeconds;
            queue.Add(v.Id);
        }

        private void LeaveQueue(Visitor v)
        {
            if (v.State != VisitorState.Queueing)
            {
                return;
            }

            foreach (var queue in Queues.Values)
            {
                if (queue.Remove(v.Id))
                {
                    return;
                }
            }
        }

        /// <summary>The visitor found a way: clears any wait and stuck state.</summary>
        private void Way(Visitor v)
        {
            if (!double.IsNaN(v.NoWaySince))
            {
                ClearStuck(v);
            }
        }

        private void NoWay(Visitor v, double t)
        {
            if (double.IsNaN(v.NoWaySince))
            {
                v.NoWaySince = t;
                v.WaitUntil = t + RetrySeconds;
                v.State = VisitorState.Walking;
                v.WalkPurpose = ToNode;
                v.WalkTarget = v.Position;
                v.Edge = -1;
            }
        }

        private void BecomeStuck(Visitor v, double t)
        {
            v.State = VisitorState.Stuck;
            var node = _network.Node(v.Node);
            var name = StuckPlaceName(node);
            Raise(Stuck.Add(KeyOf(node), name, node?.Position ?? v.Position, t, NextNotificationId));
            if (node != null)
            {
                OnStuck(v, node, (long)t);
            }
        }

        private void ClearStuck(Visitor v)
        {
            if (v.State == VisitorState.Stuck)
            {
                var node = _network.Node(v.Node);
                Stuck.Remove(KeyOf(node), StuckPlaceName(node));
                v.State = VisitorState.Walking;
            }

            v.NoWaySince = double.NaN;
        }

        /// <summary>
        /// Puts a visitor at network node <paramref name="node"/> of the world's network and lets it decide (tests and
        /// development tools).
        /// </summary>
        public void DropAt(IVisitorWorld world, int visitorId, int node, long now)
        {
            _world = world;
            SyncNetwork(world, now);
            var v = Registry.Find(visitorId);
            if (v == null || _network.Node(node) == null)
            {
                return;
            }

            LeaveCarrier(v);
            LeaveQueue(v);
            ClearStuck(v);
            v.Route.Clear();
            v.Node = node;
            v.Edge = -1;
            v.State = VisitorState.Walking;
            v.Position = v.PreviousPosition = _network.Nodes[node].Position;
            Decide(world, v, now);
        }

        /// <summary>
        /// A visitor comes out of a building at <paramref name="position"/> and goes on to the lifts, as after a pass, a
        /// rental or a toilet (game-play-visitor-lift-choice-queues design D1; tests and development tools).
        /// </summary>
        public void ComeOutAt(IVisitorWorld world, int visitorId, float2 position, long now)
        {
            _world = world;
            SyncNetwork(world, now);
            var v = Registry.Find(visitorId);
            if (v == null)
            {
                return;
            }

            LeaveCarrier(v);
            LeaveQueue(v);
            ClearStuck(v);
            v.Route.Clear();
            v.Edge = -1;
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToNode;
            v.Position = v.PreviousPosition = position;
            v.Node = NearestNode(position);
            _headingFresh = false; // the visitor no longer heads where they were going
            Decide(world, v, now);
        }

        private void SyncNetwork(IVisitorWorld world, long now)
        {
            if (!ReferenceEquals(world.Network ?? ResortNetwork.Empty, _network))
            {
                _network = world.Network ?? ResortNetwork.Empty;
                OnNetworkChanged(now);
            }
        }

        // --- out and about ---------------------------------------------------------------------------------------

        private void GoOut(Visitor v, double t)
        {
            var home = HomeNode(v);
            if (home < 0)
            {
                return;
            }

            v.Node = home;
            if (v.Injury == InjurySeverity.Moderate)
            {
                v.Node = -1;
                return; // a moderate injury ends the skiing for the rest of the stay
            }

            if (_world != null && SellsAtSalesPoints(_world) && WithoutPassToday(v, DayOf((long)t)))
            {
                v.Node = -1;
                return; // gave up on a pass today: no skiing until tomorrow
            }

            v.Comfort = 100f;
            if (_world != null && TryWalkToRental(_world, v, (long)t))
            {
                return;
            }

            // The shuttle first (game-play-parking-roads-shuttle 8.2): a visitor who goes by bus buys the pass at the lift's
            // sales point when they get there, instead of walking all the way to one first.
            v.Route.Clear();
            var walk = NearestStart(v, _network.Nodes[home]);
            var choice = WithBus(v, _network.Nodes[home], walk);
            if (choice == walk)
            {
                v.Route.Clear();
                if (_world != null && TryWalkToPassOrAfter(_world, v, (long)t))
                {
                    return;
                }
            }

            v.State = VisitorState.Walking;
            if (choice < 0)
            {
                v.State = VisitorState.InAccommodation;
                v.Node = -1;
                return;
            }

            Travel(v, _network.Edges[choice]);
        }

        private void WalkHome(IVisitorWorld world, Visitor v)
        {
            v.VenueId = -1;
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToHome;
            v.WalkTarget = HomePosition(world, v.HomeKind, v.HomeId);
            v.Node = v.Edge = -1;
        }
    }
}
