using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Infrastructure
{
    /// <summary>A road as built: its points in order (metres on the ground plane). The main road is <see cref="Fixed"/>.</summary>
    public sealed class Road
    {
        public Road(int id, IReadOnlyList<float2> points, bool isFixed)
        {
            Id = id;
            Points = new List<float2>(points ?? throw new ArgumentNullException(nameof(points)));
            Fixed = isFixed;
        }

        public int Id { get; }

        public IReadOnlyList<float2> Points { get; }

        /// <summary>The main road (and an older save's stub connector): free, never removed and laid again on load.</summary>
        public bool Fixed { get; }

        public float Length
        {
            get
            {
                var sum = 0f;
                for (var i = 1; i < Points.Count; i++)
                {
                    sum += math.distance(Points[i - 1], Points[i]);
                }

                return sum;
            }
        }
    }

    /// <summary>A junction or bend of the road graph.</summary>
    public sealed class RoadNode
    {
        public int Index;
        public float2 Position;
        public readonly List<int> Edges = new List<int>();
    }

    /// <summary>A straight 6 m wide stretch between two nodes.</summary>
    public sealed class RoadEdge
    {
        public int Index;
        public int A;
        public int B;
        public int RoadId;
        public float Length;

        public int Other(int node) => node == A ? B : A;
    }

    /// <summary>
    /// The road graph (game-play-parking-roads-shuttle design D1): every built road as polylines, joined where a road
    /// starts or ends on another road and where two roads cross. The graph is rebuilt from the road list whenever a road
    /// is added, so it is the same after a save and load. Routes are shortest by length.
    /// </summary>
    public sealed class RoadNetwork
    {
        /// <summary>Every road is this wide (m).</summary>
        public const float Width = 6f;

        /// <summary>Points closer than this (m) are one node; a point this close to an edge lies on it.</summary>
        public const float SnapM = 1f;

        private readonly List<Road> _roads = new List<Road>();
        private readonly List<RoadNode> _nodes = new List<RoadNode>();
        private readonly List<RoadEdge> _edges = new List<RoadEdge>();
        private bool[] _reachable = Array.Empty<bool>();
        private int _nextId = 1;

        public IReadOnlyList<Road> Roads => _roads;

        public IReadOnlyList<RoadNode> Nodes => _nodes;

        public IReadOnlyList<RoadEdge> Edges => _edges;

        /// <summary>The id of the main road (the fixed road laid by <see cref="SetFixed"/>).</summary>
        public const int MainRoadId = 0;

        /// <summary>The id of an older save's valley road stub, kept as a fixed connector (design D3).</summary>
        public const int LegacyStubId = -1;

        private readonly List<int> _mapEdgeNodes = new List<int>();

        /// <summary>The main road's first node, its west end (-1 without a main road).</summary>
        public int MapEdgeNode { get; private set; } = -1;

        /// <summary>The map-edge point of the main road's west end (zero without one).</summary>
        public float2 MapEdgePoint => MapEdgeNode >= 0 ? _nodes[MapEdgeNode].Position : float2.zero;

        /// <summary>The nodes where vehicles enter and leave the map: both ends of the main road (design D2).</summary>
        public IReadOnlyList<int> MapEdgeNodes => _mapEdgeNodes;

        /// <summary>The map-edge point of end <paramref name="end"/> (0 west, 1 south; the west end when there is no such end).</summary>
        public float2 MapEdgePointOf(int end) =>
            end >= 0 && end < _mapEdgeNodes.Count && _mapEdgeNodes[end] >= 0 ? _nodes[_mapEdgeNodes[end]].Position : MapEdgePoint;

        /// <summary>The main road (null without one).</summary>
        public Road MainRoad => _roads.Find(r => r.Fixed && r.Id != LegacyStubId);

        /// <summary>Raised after any road was added or the roads were cleared.</summary>
        public event Action Changed;

        internal int NextId
        {
            get => _nextId;
            set => _nextId = value;
        }

        public bool HasFixedRoad => _roads.Exists(r => r.Fixed);

        public float TotalPlayerLength
        {
            get
            {
                var sum = 0f;
                foreach (var r in _roads)
                {
                    if (!r.Fixed)
                    {
                        sum += r.Length;
                    }
                }

                return sum;
            }
        }

        public Road Add(IReadOnlyList<float2> points, bool isFixed = false) => Restore(_nextId, points, isFixed);

        public Road Restore(int id, IReadOnlyList<float2> points, bool isFixed = false)
        {
            if (points == null || points.Count < 2)
            {
                throw new ArgumentException("A road needs at least two points.", nameof(points));
            }

            var road = new Road(id, points, isFixed);
            if (isFixed)
            {
                _roads.Insert(0, road);
            }
            else
            {
                _roads.Add(road);
            }

            _nextId = math.max(_nextId, id + 1);
            Rebuild();
            return road;
        }

        /// <summary>Lays the main road along <paramref name="points"/>, replacing any earlier one (game-play-main-road-cars D1, D2).</summary>
        public Road SetFixed(IReadOnlyList<float2> points)
        {
            _roads.RemoveAll(r => r.Fixed && r.Id != LegacyStubId);
            return Restore(0, points, true);
        }

        public void Clear()
        {
            _roads.Clear();
            _nextId = 1;
            Rebuild();
        }

        /// <summary>Builds the graph again from the roads: splits segments where roads touch or cross.</summary>
        private void Rebuild()
        {
            _nodes.Clear();
            _edges.Clear();
            var segs = new List<(float2 A, float2 B, int Road)>();
            foreach (var r in _roads)
            {
                for (var i = 1; i < r.Points.Count; i++)
                {
                    if (math.distance(r.Points[i - 1], r.Points[i]) > 1e-3f)
                    {
                        segs.Add((r.Points[i - 1], r.Points[i], r.Id));
                    }
                }
            }

            for (var s = 0; s < segs.Count; s++)
            {
                var (a, b, road) = segs[s];
                var ts = new List<float> { 0f, 1f };
                for (var o = 0; o < segs.Count; o++)
                {
                    if (o == s)
                    {
                        continue;
                    }

                    var (c, d, _) = segs[o];
                    if (Intersect(a, b, c, d, out var t, out _))
                    {
                        ts.Add(t);
                    }

                    AddProjection(a, b, c, ts);
                    AddProjection(a, b, d, ts);
                }

                ts.Sort();
                var len = math.distance(a, b);
                var prev = NodeAt(a);
                foreach (var t in ts)
                {
                    var n = NodeAt(math.lerp(a, b, t));
                    if (n != prev && t * len > 0f)
                    {
                        AddEdge(prev, n, road);
                        prev = n;
                    }
                }
            }

            MapEdgeNode = -1;
            _mapEdgeNodes.Clear();
            var main = MainRoad;
            if (main != null)
            {
                MapEdgeNode = FindNode(main.Points[0]);
                _mapEdgeNodes.Add(MapEdgeNode);
                var other = FindNode(main.Points[main.Points.Count - 1]);
                if (other >= 0 && other != MapEdgeNode)
                {
                    _mapEdgeNodes.Add(other);
                }
            }

            // Reachable from either end of the main road (game-play-main-road-cars design D2).
            _reachable = new bool[_nodes.Count];
            var stack = new Stack<int>();
            foreach (var edgeNode in _mapEdgeNodes)
            {
                if (edgeNode >= 0 && !_reachable[edgeNode])
                {
                    _reachable[edgeNode] = true;
                    stack.Push(edgeNode);
                }
            }

            {
                while (stack.Count > 0)
                {
                    var n = stack.Pop();
                    foreach (var e in _nodes[n].Edges)
                    {
                        var m = _edges[e].Other(n);
                        if (!_reachable[m])
                        {
                            _reachable[m] = true;
                            stack.Push(m);
                        }
                    }
                }
            }

            Changed?.Invoke();
        }

        private static void AddProjection(float2 a, float2 b, float2 p, List<float> ts)
        {
            var ab = b - a;
            var t = math.dot(p - a, ab) / math.max(1e-6f, math.lengthsq(ab));
            if (t > 0f && t < 1f && math.distance(a + ab * t, p) <= SnapM)
            {
                ts.Add(t);
            }
        }

        private void AddEdge(int a, int b, int road)
        {
            foreach (var e in _nodes[a].Edges)
            {
                if (_edges[e].Other(a) == b)
                {
                    return;
                }
            }

            var edge = new RoadEdge { Index = _edges.Count, A = a, B = b, RoadId = road, Length = math.distance(_nodes[a].Position, _nodes[b].Position) };
            _edges.Add(edge);
            _nodes[a].Edges.Add(edge.Index);
            _nodes[b].Edges.Add(edge.Index);
        }

        private int FindNode(float2 p)
        {
            for (var i = 0; i < _nodes.Count; i++)
            {
                if (math.distance(_nodes[i].Position, p) <= SnapM)
                {
                    return i;
                }
            }

            return -1;
        }

        private int NodeAt(float2 p)
        {
            var found = FindNode(p);
            if (found >= 0)
            {
                return found;
            }

            _nodes.Add(new RoadNode { Index = _nodes.Count, Position = p });
            return _nodes.Count - 1;
        }

        /// <summary>Proper crossing of segments ab and cd (t along ab, u along cd, both strictly inside).</summary>
        public static bool Intersect(float2 a, float2 b, float2 c, float2 d, out float t, out float u)
        {
            var r = b - a;
            var s = d - c;
            var den = r.x * s.y - r.y * s.x;
            t = u = 0f;
            if (math.abs(den) < 1e-6f)
            {
                return false;
            }

            var q = c - a;
            t = (q.x * s.y - q.y * s.x) / den;
            u = (q.x * r.y - q.y * r.x) / den;
            return t > 1e-4f && t < 1f - 1e-4f && u > 1e-4f && u < 1f - 1e-4f;
        }

        /// <summary>The nearest point on any road edge to <paramref name="p"/> (false when there are no edges).</summary>
        public bool Nearest(float2 p, out float2 point, out int edge, out float distance, bool reachableOnly = false)
        {
            point = default;
            edge = -1;
            distance = float.MaxValue;
            foreach (var e in _edges)
            {
                if (reachableOnly && !_reachable[e.A])
                {
                    continue;
                }

                var q = ClosestOnSegment(_nodes[e.A].Position, _nodes[e.B].Position, p);
                var d = math.distance(p, q);
                if (d < distance)
                {
                    distance = d;
                    point = q;
                    edge = e.Index;
                }
            }

            return edge >= 0;
        }

        public static float2 ClosestOnSegment(float2 a, float2 b, float2 p)
        {
            var ab = b - a;
            var t = math.saturate(math.dot(p - a, ab) / math.max(1e-6f, math.lengthsq(ab)));
            return a + ab * t;
        }

        /// <summary>Distance (m) from <paramref name="p"/> to the nearest road (MaxValue without roads).</summary>
        public float DistanceTo(float2 p, bool reachableOnly = false) => Nearest(p, out _, out _, out var d, reachableOnly) ? d : float.MaxValue;

        /// <summary>Whether a point lies on a road (within half its width plus the snap distance).</summary>
        public bool IsOnRoad(float2 p) => DistanceTo(p) <= Width * 0.5f + SnapM;

        /// <summary>Whether the road nearest to <paramref name="p"/> within <paramref name="withinM"/> is reachable from the map edge.</summary>
        public bool IsReachable(float2 p, float withinM) => DistanceTo(p, true) <= withinM;

        public bool IsNodeReachable(int node) => node >= 0 && node < _reachable.Length && _reachable[node];

        /// <summary>
        /// The shortest road route from the road point nearest <paramref name="from"/> to the one nearest
        /// <paramref name="to"/>, as a polyline that starts and ends at those road points; null when no road joins them.
        /// </summary>
        public List<float2> Route(float2 from, float2 to)
        {
            if (!Nearest(from, out var pa, out var ea, out _) || !Nearest(to, out var pb, out var eb, out _))
            {
                return null;
            }

            if (ea == eb)
            {
                return new List<float2> { pa, pb };
            }

            var n = _nodes.Count;
            var dist = new float[n];
            var prev = new int[n];
            for (var i = 0; i < n; i++)
            {
                dist[i] = float.MaxValue;
                prev[i] = -1;
            }

            var edgeA = _edges[ea];
            dist[edgeA.A] = math.distance(pa, _nodes[edgeA.A].Position);
            dist[edgeA.B] = math.distance(pa, _nodes[edgeA.B].Position);
            var done = new bool[n];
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

                if (u < 0)
                {
                    break;
                }

                done[u] = true;
                foreach (var ei in _nodes[u].Edges)
                {
                    var e = _edges[ei];
                    var v = e.Other(u);
                    if (dist[u] + e.Length < dist[v])
                    {
                        dist[v] = dist[u] + e.Length;
                        prev[v] = u;
                    }
                }
            }

            var edgeB = _edges[eb];
            var endA = dist[edgeB.A] + math.distance(_nodes[edgeB.A].Position, pb);
            var endB = dist[edgeB.B] + math.distance(_nodes[edgeB.B].Position, pb);
            if (math.min(endA, endB) >= float.MaxValue * 0.5f)
            {
                return null;
            }

            var last = endA <= endB ? edgeB.A : edgeB.B;
            var chain = new List<float2> { pb };
            for (var x = last; x >= 0; x = prev[x])
            {
                chain.Add(_nodes[x].Position);
            }

            chain.Add(pa);
            chain.Reverse();
            return chain;
        }

        /// <summary>The length of a polyline (m).</summary>
        public static float LengthOf(IReadOnlyList<float2> line)
        {
            var sum = 0f;
            for (var i = 1; i < (line?.Count ?? 0); i++)
            {
                sum += math.distance(line[i - 1], line[i]);
            }

            return sum;
        }

        /// <summary>The point <paramref name="along"/> metres along a polyline (clamped to its ends).</summary>
        public static float2 PointAlong(IReadOnlyList<float2> line, float along)
        {
            if (line == null || line.Count == 0)
            {
                return float2.zero;
            }

            for (var i = 1; i < line.Count; i++)
            {
                var d = math.distance(line[i - 1], line[i]);
                if (along <= d)
                {
                    return math.lerp(line[i - 1], line[i], d > 0f ? math.max(0f, along) / d : 0f);
                }

                along -= d;
            }

            return line[line.Count - 1];
        }
    }
}
