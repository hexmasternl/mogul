using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Riding on carriers (game-play-real-time-motion design §2, lift-riding spec): lifts board the front of their queue
    /// onto the carriers that cross the loading point, riders move with their carrier and get off when it reaches the
    /// unloading point. Lifts by id, queue order, carriers in crossing order, riders in id order.
    /// </summary>
    public sealed partial class VisitorSystem
    {
        [Mogul.Simulation.Saving.NotSaved("Rebuilt from the network; the carriers follow the saved motion clock and rider counts come from the riders.")]
        private readonly Dictionary<int, VirtualLiftCarriers> _virtualCarriers = new Dictionary<int, VirtualLiftCarriers>();

        [Mogul.Simulation.Saving.NotSaved("Set on the first step: carrier rider counts are rebuilt from the riders once.")]
        private bool _ridersCounted;

        [Mogul.Simulation.Saving.NotSaved("Scratch list for one step.")]
        private readonly List<int> _crossed = new List<int>();

        [Mogul.Simulation.Saving.NotSaved("Scratch list for one step.")]
        private readonly List<Visitor> _boarding = new List<Visitor>();

        /// <summary>The carriers of lift <paramref name="liftId"/>: the world's model, else a virtual line; null for no such lift.</summary>
        public ILiftCarriers CarriersOf(IVisitorWorld world, int liftId)
        {
            var real = world?.Carriers(liftId);
            if (real != null)
            {
                return real;
            }

            if (!_network.Lifts.TryGetValue(liftId, out var lift))
            {
                return null;
            }

            var ride = FindEdge(_network, NetworkEdgeKind.Ride, liftId);
            var length = ride >= 0 ? _network.Edges[ride].Length : math.distance(lift.Entrance, lift.Exit);
            if (_virtualCarriers.TryGetValue(liftId, out var line) && line.Lift.Equals(lift) && math.abs(line.UpLength - math.max(1f, length)) < 1e-3)
            {
                return line;
            }

            line = new VirtualLiftCarriers(lift, length, Tuning);
            line.SetTime(_motionBefore, MotionSeconds);
            _virtualCarriers[liftId] = line;
            foreach (var v in Registry.All)
            {
                if (v.State == VisitorState.Riding && v.LiftId == liftId && v.Carrier >= 0)
                {
                    if (v.Carrier < line.CarrierCount && line.FreePlaces(v.Carrier) > 0)
                    {
                        line.SetRiders(v.Carrier, line.RidersOn(v.Carrier) + 1);
                    }
                    else
                    {
                        v.Carrier = -1; // put on a carrier again on its next step
                    }
                }
            }

            return line;
        }

        [Mogul.Simulation.Saving.NotSaved("The motion clock before the current step; equals MotionSeconds between steps.")]
        private double _motionBefore;

        /// <summary>Advances the motion clock and the virtual carriers by <paramref name="dt"/> motion seconds.</summary>
        private void AdvanceMotion(double dt)
        {
            _motionBefore = MotionSeconds;
            MotionSeconds += dt;
            foreach (var line in _virtualCarriers.Values)
            {
                line.SetTime(_motionBefore, MotionSeconds);
            }
        }

        /// <summary>Carrier rider counts follow the riders (after a load they are rebuilt from them, never saved twice).</summary>
        private void CountRiders(IVisitorWorld world)
        {
            if (_ridersCounted)
            {
                return;
            }

            _ridersCounted = true;
            var counts = new SortedDictionary<long, int>();
            foreach (var v in Registry.All)
            {
                if (v.State == VisitorState.Riding && v.Carrier >= 0 && v.LiftId >= 0)
                {
                    var key = ((long)v.LiftId << 32) | (uint)v.Carrier;
                    counts.TryGetValue(key, out var n);
                    counts[key] = n + 1;
                }
            }

            foreach (var pair in counts)
            {
                var carriers = CarriersOf(world, (int)(pair.Key >> 32));
                var carrier = (int)(pair.Key & 0xFFFFFFFF);
                if (carriers != null && carrier < carriers.CarrierCount)
                {
                    carriers.SetRiders(carrier, pair.Value);
                }
            }
        }

        /// <summary>
        /// Each running, open lift with a queue boards the front of its queue onto the carriers that crossed its loading
        /// point in this step, up to their free places (lift-riding spec).
        /// </summary>
        private void Board(IVisitorWorld world, long now)
        {
            if (HourOf(now) < Tuning.LiftHours.OpenHour)
            {
                return;
            }

            foreach (var pair in Queues)
            {
                var queue = pair.Value;
                if (queue.Count == 0 || !_network.Lifts.ContainsKey(pair.Key) || IsLiftClosed(pair.Key))
                {
                    continue;
                }

                var carriers = CarriersOf(world, pair.Key);
                var ride = FindEdge(_network, NetworkEdgeKind.Ride, pair.Key);
                if (carriers == null || !carriers.Boarding || ride < 0)
                {
                    continue;
                }

                _crossed.Clear();
                carriers.CrossedLoading(_crossed);
                foreach (var c in _crossed)
                {
                    var free = carriers.FreePlaces(c);
                    if (free <= 0)
                    {
                        continue;
                    }

                    _boarding.Clear();
                    if (carriers is IGroupBoarding)
                    {
                        TakeWholeGroups(queue, free);
                    }
                    else
                    {
                        while (_boarding.Count < free && queue.Count > 0)
                        {
                            var v = Registry.Find(queue[0]);
                            queue.RemoveAt(0);
                            if (v != null)
                            {
                                _boarding.Add(v);
                            }
                        }
                    }

                    if (_boarding.Count == 0)
                    {
                        break;
                    }

                    if (!carriers.SetRiders(c, carriers.RidersOn(c) + _boarding.Count))
                    {
                        queue.InsertRange(0, _boarding.ConvertAll(v => v.Id));
                        continue;
                    }

                    foreach (var v in _boarding)
                    {
                        v.State = VisitorState.Riding;
                        v.Edge = ride;
                        v.Node = _network.Edges[ride].To;
                        v.Along = 0f;
                        v.LiftId = pair.Key;
                        v.Carrier = c;
                        v.Position = carriers.Position(c);
                        QueueStats.RecordBoarding(MotionSeconds - v.QueuedAt);
                        OnBoarded(v, pair.Key, MotionSeconds - v.QueuedAt, now);
                        LiftBoarded?.Invoke(v.Id);
                        LiftRide?.Invoke(pair.Key);
                        LiftBoardedAfter?.Invoke(pair.Key, MotionSeconds - v.QueuedAt);
                    }
                }
            }
        }

        /// <summary>
        /// Takes the queue front into <see cref="_boarding"/> in order, a group (its members standing together in the
        /// queue) at a time, until the next group would not fit in <paramref name="free"/> places (cable-car-operation
        /// "Riders board in cabin loads").
        /// </summary>
        private void TakeWholeGroups(List<int> queue, int free)
        {
            while (queue.Count > 0)
            {
                var first = Registry.Find(queue[0]);
                if (first == null)
                {
                    queue.RemoveAt(0);
                    continue;
                }

                var n = 1;
                if (first.GroupId > 0)
                {
                    while (n < queue.Count)
                    {
                        var next = Registry.Find(queue[n]);
                        if (next == null || next.GroupId != first.GroupId)
                        {
                            break;
                        }

                        n++;
                    }
                }

                if (_boarding.Count + n > free)
                {
                    return;
                }

                for (var i = 0; i < n; i++)
                {
                    _boarding.Add(Registry.Find(queue[i]));
                }

                queue.RemoveRange(0, n);
            }
        }

        /// <summary>A rider moves with their carrier and gets off at the unloading point onto the lift's exit node.</summary>
        private void Ride(IVisitorWorld world, Visitor v, long now)
        {
            var e = _network.Edge(v.Edge);
            var carriers = e == null || e.Kind != NetworkEdgeKind.Ride ? null : CarriersOf(world, e.RefId);
            if (carriers == null)
            {
                v.Edge = -1;
                v.Carrier = v.LiftId = -1;
                Decide(world, v, now);
                return;
            }

            v.LiftId = e.RefId;
            if (v.Carrier < 0 || v.Carrier >= carriers.CarrierCount)
            {
                // A rider from an older save: the nearest carrier with a free place at or behind their place on the up
                // side, else the top station (design §4).
                v.Carrier = NearestCarrierBehind(carriers, e.Length > 0f ? v.Along / e.Length * carriers.UpLength : 0.0);
                if (v.Carrier < 0)
                {
                    GetOff(world, v, e, now);
                    return;
                }

                carriers.SetRiders(v.Carrier, carriers.RidersOn(v.Carrier) + 1);
            }
            else if (carriers.PassedUnloading(v.Carrier))
            {
                carriers.SetRiders(v.Carrier, 0);
                GetOff(world, v, e, now);
                return;
            }

            v.Position = carriers.Position(v.Carrier);
            v.Along = (float)math.clamp(carriers.UpDistance(v.Carrier) / carriers.UpLength * e.Length, 0.0, e.Length);
        }

        private static int NearestCarrierBehind(ILiftCarriers carriers, double upDistance)
        {
            var best = -1;
            var bestDistance = double.MinValue;
            for (var c = 0; c < carriers.CarrierCount; c++)
            {
                var d = carriers.UpDistance(c);
                if (d >= 0.0 && d < carriers.UpLength && d <= upDistance + 1e-6 && d > bestDistance && carriers.FreePlaces(c) > 0)
                {
                    best = c;
                    bestDistance = d;
                }
            }

            return best;
        }

        private void GetOff(IVisitorWorld world, Visitor v, NetworkEdge e, long now)
        {
            v.Position = _network.Lifts.TryGetValue(e.RefId, out var lift) ? lift.Exit : _network.Nodes[e.To].Position;
            v.Edge = -1;
            v.Node = e.To;
            v.Carrier = v.LiftId = -1;
            Decide(world, v, now);
        }

        [Mogul.Simulation.Saving.NotSaved("The world of the current step.")]
        private IVisitorWorld _world;

        /// <summary>A rider leaves their carrier other than at the top (sent home, gone, dropped by a tool): frees the place.</summary>
        private void LeaveCarrier(Visitor v)
        {
            var world = _world;
            if (v.State == VisitorState.Riding && v.Carrier >= 0 && v.LiftId >= 0)
            {
                var carriers = CarriersOf(world, v.LiftId);
                if (carriers != null && v.Carrier < carriers.CarrierCount)
                {
                    carriers.SetRiders(v.Carrier, math.max(0, carriers.RidersOn(v.Carrier) - 1));
                }
            }

            v.Carrier = v.LiftId = -1;
        }
    }
}
