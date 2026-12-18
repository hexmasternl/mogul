using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>A bus stop as the network sees it.</summary>
    public readonly struct NetworkStop
    {
        public NetworkStop(int id, float2 position, string name)
        {
            Id = id;
            Position = position;
            Name = name;
        }

        public int Id { get; }
        public float2 Position { get; }
        public string Name { get; }
    }

    /// <summary>A ride on a shuttle line from one stop to another, with its expected time (design D6).</summary>
    public readonly struct NetworkBusEdge
    {
        public NetworkBusEdge(int lineId, int fromStop, int toStop, float seconds, float length)
        {
            LineId = lineId;
            FromStop = fromStop;
            ToStop = toStop;
            Seconds = seconds;
            Length = length;
        }

        public int LineId { get; }
        public int FromStop { get; }
        public int ToStop { get; }
        public float Seconds { get; }
        public float Length { get; }
    }

    /// <summary>
    /// The shuttle in the resort network (game-play-parking-roads-shuttle design D6): a node per stop, walks between
    /// stops and the places and lift bases within 150 m (in or out of the valley), and a bus edge per ordered pair of
    /// stops on a line, costed in seconds.
    /// </summary>
    public static class ShuttleNetwork
    {
        public const float WalkToStopM = 150f;

        internal static void Add(ResortNetwork net, IReadOnlyList<NetworkStop> stops, IReadOnlyList<NetworkBusEdge> buses,
            List<int> placeNodes, List<int> walkable)
        {
            if (stops == null || stops.Count == 0)
            {
                return;
            }

            var stopNodes = new List<int>();
            foreach (var s in stops)
            {
                stopNodes.Add(net.AddNode(NetworkNodeKind.BusStop, s.Id, s.Position, s.Name));
            }

            foreach (var s in stopNodes)
            {
                var ps = net.Nodes[s].Position;
                foreach (var list in new[] { placeNodes, walkable })
                {
                    foreach (var w in list)
                    {
                        if (net.Nodes[w].Kind == NetworkNodeKind.Zone)
                        {
                            continue;
                        }

                        var length = math.distance(ps, net.Nodes[w].Position);
                        if (length <= WalkToStopM)
                        {
                            net.AddEdge(NetworkEdgeKind.Walk, w, s, -1, PisteColour.Green, length);
                            net.AddEdge(NetworkEdgeKind.Walk, s, w, -1, PisteColour.Green, length);
                        }
                    }
                }
            }

            foreach (var b in buses ?? System.Array.Empty<NetworkBusEdge>())
            {
                var from = net.BusStop(b.FromStop);
                var to = net.BusStop(b.ToStop);
                if (from >= 0 && to >= 0 && from != to)
                {
                    net.AddEdge(NetworkEdgeKind.Bus, from, to, b.LineId, PisteColour.Green, b.Length, b.Seconds);
                }
            }
        }
    }
}
