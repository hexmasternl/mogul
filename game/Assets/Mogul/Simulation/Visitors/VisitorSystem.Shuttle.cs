using System;
using Mogul.Simulation.Infrastructure;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// Visitors on the shuttle bus (game-play-parking-roads-shuttle task 4.5, design D6): from home, a visitor takes the
    /// bus when walking to a stop, the expected wait and ride and the walk on to a lift take less time than walking to
    /// the best lift; at the stop they queue for the line, ride hidden and walk on from the stop where they get off.
    /// </summary>
    public sealed partial class VisitorSystem : IShuttleRiders
    {
        /// <summary>Queues a visitor at a stop for a line: (visitor, line, from stop, to stop) → accepted.</summary>
        public Func<int, int, int, int, bool> WaitForBus { get; set; }

        public bool BoardedBus(int visitorId)
        {
            var v = Registry.Find(visitorId);
            if (v == null || v.State != VisitorState.AtBusStop)
            {
                return false;
            }

            v.State = VisitorState.OnBus;
            return true;
        }

        public void LeftBus(int visitorId, int stopId)
        {
            var v = Registry.Find(visitorId);
            if (v == null || (v.State != VisitorState.OnBus && v.State != VisitorState.AtBusStop))
            {
                return;
            }

            var node = _network.BusStop(stopId);
            if (node < 0)
            {
                node = NearestNode(v.Position);
            }

            v.Route.Clear();
            v.Edge = -1;
            v.Node = node;
            if (node >= 0)
            {
                v.Position = _network.Nodes[node].Position;
            }

            v.PreviousPosition = v.Position;
            v.State = VisitorState.Walking;
            v.WalkPurpose = ToNode;
            v.WalkTarget = v.Position;
        }

        /// <summary>Joins the stop's queue for the bus edge's line; false when the line no longer takes them.</summary>
        private bool TakeBus(Visitor v, NetworkEdge bus)
        {
            var from = _network.Nodes[bus.From];
            var to = _network.Nodes[bus.To];
            v.Route.Clear();
            v.Node = bus.From;
            v.Edge = -1;
            if (WaitForBus == null || !WaitForBus(v.Id, bus.RefId, from.RefId, to.RefId))
            {
                v.State = VisitorState.Walking;
                v.WalkPurpose = ToNode;
                v.WalkTarget = v.Position;
                return false;
            }

            v.Position = from.Position;
            v.State = VisitorState.AtBusStop;
            return true;
        }

        /// <summary>
        /// The bus alternative to <paramref name="walkChoice"/> from a home node: walk to a stop, ride, walk to an allowed
        /// lift base, when that is quicker in seconds (or the only way). Sets the route after the first walk.
        /// </summary>
        private int WithBus(Visitor v, NetworkNode node, int walkChoice)
        {
            var walkCost = walkChoice >= 0 ? _network.Edges[walkChoice].Cost : float.MaxValue;
            var bestCost = walkCost;
            int first = -1, ride = -1, last = -1;
            foreach (var e1 in node.Out)
            {
                var walk1 = _network.Edges[e1];
                var stop = _network.Nodes[walk1.To];
                if (walk1.Kind != NetworkEdgeKind.Walk || stop.Kind != NetworkNodeKind.BusStop)
                {
                    continue;
                }

                foreach (var eb in stop.Out)
                {
                    var bus = _network.Edges[eb];
                    if (bus.Kind != NetworkEdgeKind.Bus)
                    {
                        continue;
                    }

                    var other = _network.Nodes[bus.To];
                    foreach (var e2 in other.Out)
                    {
                        var walk2 = _network.Edges[e2];
                        if (_network.Nodes[walk2.To].Kind != NetworkNodeKind.LiftBase || !StartAllowed(v, other, walk2, false, false))
                        {
                            continue;
                        }

                        var cost = walk1.Cost + bus.Cost + walk2.Cost;
                        if (cost < bestCost - 1e-3f)
                        {
                            bestCost = cost;
                            first = e1;
                            ride = eb;
                            last = e2;
                        }
                    }
                }
            }

            if (first < 0)
            {
                return walkChoice;
            }

            v.Route.Clear();
            v.Route.Add(ride);
            v.Route.Add(last);
            return first;
        }
    }
}
