using System.Collections.Generic;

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
                var closedForHours = !running && (state == LiftOperatingState.ClosedForHours || state == LiftOperatingState.Open && !open && !IsLiftClosed(id));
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
    }
}
