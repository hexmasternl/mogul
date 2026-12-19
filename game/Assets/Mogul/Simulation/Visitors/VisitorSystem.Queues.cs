using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Lift queues as the player sees them (game-play-lift-queues): the wait statistics after boarding each step and the
    /// long-queue warning.
    /// </summary>
    public sealed partial class VisitorSystem
    {
        [Mogul.Simulation.Saving.NotSaved("Scratch list for one step.")]
        private readonly List<int> _liftIds = new List<int>();

        /// <summary>The network's lift ids in ascending order, as of the last queue update (statistics: lift minutes).</summary>
        public IReadOnlyList<int> LiftIds => _liftIds;

        /// <summary>The visitors queueing at lift <paramref name="liftId"/> plus those riding it now.</summary>
        public int PeopleAtLift(int liftId)
        {
            var n = Queues.TryGetValue(liftId, out var queue) ? queue.Count : 0;
            for (var i = 1; i < Registry.Capacity; i++)
            {
                var v = Registry.Find(i);
                if (v != null && v.State == VisitorState.Riding && v.LiftId == liftId)
                {
                    n++;
                }
            }

            return n;
        }

        /// <summary>The capacity (people per motion hour) a lift's wait is estimated with: its capacity at its line speed.</summary>
        public float CapacityOf(in NetworkLift lift) => lift.CapacityPerHour > 0f ? lift.CapacityPerHour : Tuning.DefaultLiftCapacity;

        /// <summary>
        /// After boarding (design §1): every lift's wait from its queue and capacity, Stopped when it does not board or
        /// before the lifts open; then the peaks and the long-queue spells. Lifts by id.
        /// </summary>
        private void UpdateQueueStats(IVisitorWorld world, long now)
        {
            _headingFresh = false; // visitors moved: rebuilt on the next choice
            _liftIds.Clear();
            _liftIds.AddRange(_network.Lifts.Keys);
            _liftIds.Sort();
            QueueStats.Keep(_network.Lifts.ContainsKey);
            var open = HourOf(now) >= Tuning.LiftHours.OpenHour;
            _stoppedLifts.Clear();
            _boardingNow.Clear();
            foreach (var id in _liftIds)
            {
                var lift = _network.Lifts[id];
                var count = Queues.TryGetValue(id, out var queue) ? queue.Count : 0;
                var boarding = !IsLiftClosed(id) && (CarriersOf(world, id)?.Boarding ?? false);
                if (!boarding)
                {
                    _stoppedLifts.Add(id);
                }
                else
                {
                    _boardingNow.Add(id);
                }

                // Closed for a lift stopped only by the hours (before opening; after closing once empty), a number while it
                // runs or empties, Stopped for faults and works (lift-queues "Closed wait"). Without a session the hours
                // alone decide: Closed before opening.
                var state = OperatingStateOf(id);
                var running = open && boarding;
                var closedForHours = LiftOperatingStates.IsPlayerClosure(state) // closed by the player: Closed, also winding down
                    || !running && (state == LiftOperatingState.ClosedForHours || state == LiftOperatingState.Open && !open && !IsLiftClosed(id));
                Raise(QueueStats.Update(id, lift.Name, lift.Entrance, count, CapacityOf(lift), running, now, Tuning, NextNotificationId, closedForHours));
            }

            NoteBoardingLifts(_boardingNow, now);
        }

        /// <summary>
        /// The lifts open (game-play-lift-opening-hours design D4): everyone already queueing has their wait counted from
        /// now, so the time spent waiting before opening counts neither for mood nor for the day's average wait.
        /// </summary>
        private void CountWaitsFromOpening()
        {
            foreach (var queue in Queues.Values)
            {
                foreach (var id in queue)
                {
                    var v = Registry.Find(id);
                    if (v != null && v.QueuedAt < MotionSeconds)
                    {
                        v.QueuedAt = MotionSeconds;
                    }
                }
            }
        }

        [Mogul.Simulation.Saving.NotSaved("Scratch list for one step.")]
        private readonly List<int> _boardingNow = new List<int>();

        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the lifts after every step.")]
        private readonly HashSet<int> _stoppedLifts = new HashSet<int>();

        // --- lift choice (design §3) -------------------------------------------------------------------------------

        /// <summary>What a Stopped lift costs in the choice: more than any wait a running lift shows.</summary>
        private const double StoppedCostSeconds = 1e6;

        /// <summary>
        /// The wait at <paramref name="node"/> for the lift choice: a lift base's wait from its queue now (so visitors deciding
        /// in one step see each other), Stopped when the lift itself did not run at the last update (broken down, closed,
        /// switched off); 0 for anything else. Before the lifts open, visitors still head for the lift they will queue at.
        /// </summary>
        private int WaitAt(NetworkNode node)
        {
            if (node.Kind != NetworkNodeKind.LiftBase || !_network.Lifts.TryGetValue(node.RefId, out var lift))
            {
                return 0;
            }

            if (_stoppedLifts.Contains(node.RefId) && !IsClosedForHours(node.RefId))
            {
                return LiftQueueStats.Stopped; // a lift closed only by the hours compares by its queue and capacity (design D3)
            }

            var people = (Queues.TryGetValue(node.RefId, out var queue) ? queue.Count : 0) + HeadingTo(node.RefId);
            return LiftQueueStats.Estimate(people, CapacityOf(lift));
        }

        [Mogul.Simulation.Saving.NotSaved("A cache rebuilt from the walking visitors on first use in each step.")]
        private readonly Dictionary<int, int> _heading = new Dictionary<int, int>();

        [Mogul.Simulation.Saving.NotSaved("Whether _heading matches the visitors in this step.")]
        private bool _headingFresh;

        /// <summary>
        /// Visitors already walking to lift <paramref name="liftId"/>'s queue: counted with its queue for the choice, so a
        /// crowd arriving at once spreads over the lifts instead of all picking the one that is empty now.
        /// </summary>
        private int HeadingTo(int liftId)
        {
            if (!_headingFresh)
            {
                _heading.Clear();
                foreach (var v in Registry.All)
                {
                    var to = v.State == VisitorState.Walking && (v.WalkPurpose == ToNode || v.WalkPurpose == Glide) ? _network.Node(v.Node) : null;
                    if (to != null && to.Kind == NetworkNodeKind.LiftBase)
                    {
                        _heading.TryGetValue(to.RefId, out var n);
                        _heading[to.RefId] = n + 1;
                    }
                }

                _headingFresh = true;
            }

            return _heading.TryGetValue(liftId, out var count) ? count : 0;
        }

        /// <summary>A visitor chose to walk to lift <paramref name="liftId"/>: counted at once for those choosing after them.</summary>
        private void HeadFor(int liftId)
        {
            if (_headingFresh)
            {
                _heading.TryGetValue(liftId, out var n);
                _heading[liftId] = n + 1;
            }
        }

        /// <summary>A wait visitors avoid while they have another choice: the long-queue wait or more, or Stopped.</summary>
        private bool IsLongWait(int wait) => !LiftQueueStats.IsNumber(wait) || wait >= Tuning.LongQueueMinutes;

        // --- lift choice from a position (game-play-visitor-lift-choice-queues design D1, D3) -----------------------

        /// <summary>The straight-line radius (m) within which a visitor compares lift bases: the walk radius.</summary>
        private float NearbyLiftRadius => Tuning.WalkRadius > 0f ? Tuning.WalkRadius : 300f;

        [Mogul.Simulation.Saving.NotSaved("Scratch map for one choice.")]
        private readonly Dictionary<int, float> _nearbyLifts = new Dictionary<int, float>();

        /// <summary>
        /// The lift choice from the visitor's position at <paramref name="node"/> (design D1): the node's own walks (to a
        /// zone or a lift base) plus every lift base the visitor may use within the walk radius, straight line, a base the
        /// visitor stands at with no walk. Same cost, long-queue rule, tie-break and gondola down-leg rule as
        /// <see cref="BestStart(Visitor, NetworkNode, bool)"/>. Returns a walk edge into a zone (≥ 0), or −1 with
        /// <paramref name="liftId"/> the chosen lift (−1 when there is none).
        /// </summary>
        private int ChooseNearby(Visitor v, NetworkNode node, out int liftId)
        {
            var edge = ChooseNearby(v, node, false, out liftId);
            return edge >= 0 || liftId >= 0 ? edge : ChooseNearby(v, node, true, out liftId);
        }

        private int ChooseNearby(Visitor v, NetworkNode node, bool allowDown, out int liftId)
        {
            liftId = -1;
            _nearbyLifts.Clear();
            var nearestZone = -1;
            var nearestZoneLength = float.MaxValue;
            foreach (var ei in node.Out)
            {
                var e = _network.Edges[ei];
                if (!StartAllowed(v, node, e, false, allowDown))
                {
                    continue;
                }

                var to = _network.Nodes[e.To];
                if (to.Kind == NetworkNodeKind.LiftBase)
                {
                    AddNearby(to.RefId, e.Length);
                }
                else if (e.Length < nearestZoneLength)
                {
                    nearestZone = ei;
                    nearestZoneLength = e.Length;
                }
            }

            var radius = NearbyLiftRadius;
            foreach (var id in _network.Lifts.Keys)
            {
                if ((!allowDown && IsDownLeg(id)) || !LiftUsable(id, v.Skill))
                {
                    continue;
                }

                var at = _network.Node(_network.LiftBase(id));
                if (at == null)
                {
                    continue;
                }

                var d = at.Index == node.Index ? 0f : math.distance(v.Position, at.Position);
                if (d <= radius)
                {
                    AddNearby(id, d);
                }
            }

            var nearestLiftLength = float.MaxValue;
            var anyShort = false;
            foreach (var pair in _nearbyLifts)
            {
                nearestLiftLength = math.min(nearestLiftLength, pair.Value);
                anyShort |= !IsLongWait(WaitAt(_network.Nodes[_network.LiftBase(pair.Key)]));
            }

            if (nearestZone >= 0 && nearestZoneLength < nearestLiftLength)
            {
                return nearestZone;
            }

            var bestCost = double.MaxValue;
            var bestLength = float.MaxValue;
            var speed = math.max(0.1f, Tuning.WalkSpeed);
            foreach (var pair in _nearbyLifts)
            {
                var wait = WaitAt(_network.Nodes[_network.LiftBase(pair.Key)]);
                if (anyShort && IsLongWait(wait))
                {
                    continue;
                }

                var cost = pair.Value / speed + (!LiftQueueStats.IsNumber(wait) ? StoppedCostSeconds : wait * 60.0);
                if (cost < bestCost - 1e-6
                    || (math.abs(cost - bestCost) <= 1e-6 && (pair.Value < bestLength || (pair.Value == bestLength && pair.Key < liftId))))
                {
                    liftId = pair.Key;
                    bestCost = cost;
                    bestLength = pair.Value;
                }
            }

            return -1;
        }

        private void AddNearby(int liftId, float length)
        {
            if (!_nearbyLifts.TryGetValue(liftId, out var known) || length < known)
            {
                _nearbyLifts[liftId] = length;
            }
        }

        /// <summary>
        /// Goes for the lift chosen by <see cref="ChooseNearby(Visitor, NetworkNode, out int)"/> from <paramref name="node"/>:
        /// joins the queue of the lift the visitor stands at, walks to another base (counted at once with
        /// <see cref="HeadFor"/>), or walks into a zone. False when there is no lift or zone to go to.
        /// </summary>
        private bool GoForLift(Visitor v, NetworkNode node)
        {
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToNearest; // standing here, not heading for this base: not counted in its wait
            var edge = ChooseNearby(v, node, out var liftId);
            if (edge >= 0)
            {
                Travel(v, _network.Edges[edge]);
                Way(v);
                return true;
            }

            if (liftId < 0)
            {
                return false;
            }

            var at = _network.LiftBase(liftId);
            if (at == node.Index)
            {
                Join(v, liftId);
                return true;
            }

            HeadFor(liftId);
            Way(v);
            v.State = VisitorState.Walking;
            v.Edge = -1;
            v.Node = at;
            v.WalkPurpose = ToNode;
            v.WalkTarget = _network.Nodes[at].Position;
            return true;
        }
    }
}
