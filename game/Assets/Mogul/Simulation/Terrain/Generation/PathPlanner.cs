using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>
    /// Least-cost routes over a coarse planning grid laid on a height field (Dijkstra, 16 directions).
    /// Used for the easy corridor, the service road and the paths. Deterministic: ties resolve by
    /// insertion order.
    /// </summary>
    public sealed class PathPlanner
    {
        /// <summary>Cost of one step; return <see cref="float.PositiveInfinity"/> to forbid it.</summary>
        public delegate float StepCost(float2 from, float2 to, float length, float altitudeFrom, float altitudeTo);

        private static readonly int2[] Directions =
        {
            new int2(1, 0), new int2(2, 1), new int2(1, 1), new int2(1, 2),
            new int2(0, 1), new int2(-1, 2), new int2(-1, 1), new int2(-2, 1),
            new int2(-1, 0), new int2(-2, -1), new int2(-1, -1), new int2(-1, -2),
            new int2(0, -1), new int2(1, -2), new int2(1, -1), new int2(2, -1),
        };

        private readonly float[] _altitudes;

        public PathPlanner(HeightField field, float spacing)
        {
            Spacing = spacing;
            Size = (int)math.floor(field.WidthMetres / spacing) + 1;
            _altitudes = new float[Size * Size];
            for (var z = 0; z < Size; z++)
            {
                for (var x = 0; x < Size; x++)
                {
                    _altitudes[z * Size + x] = field.AltitudeAt(x * spacing, z * spacing);
                }
            }
        }

        public float Spacing { get; }

        public int Size { get; }

        public float2 ToWorld(int2 cell) => new float2(cell.x, cell.y) * Spacing;

        public int2 ToCell(float2 world) =>
            math.clamp((int2)math.round(world / Spacing), 0, Size - 1);

        public float AltitudeAt(int2 cell) => _altitudes[cell.y * Size + cell.x];

        /// <summary>
        /// Finds the cheapest route from <paramref name="start"/> to the first cell that satisfies
        /// <paramref name="isGoal"/>. Returns world points from start to goal, or an empty list.
        /// </summary>
        /// <param name="turnPenalty">
        /// Extra cost (in metres) per 22.5° of change in heading beyond the first. With a penalty the search tracks the
        /// heading per cell, which turns tight zig-zags into long legs with few hairpins.
        /// </param>
        /// <param name="maxTurnSteps">
        /// Largest heading change per step, in 22.5° steps (needs a turn penalty). Limiting it to 4 (90°)
        /// makes every hairpin take a full sideways step, so its two legs are at least one cell apart.
        /// </param>
        public List<float2> Find(float2 start, Func<int2, float, bool> isGoal, StepCost cost, Func<int2, bool> passable = null, float turnPenalty = 0f, int maxTurnSteps = 8)
        {
            var headings = turnPenalty > 0f ? Directions.Length : 1;
            var count = Size * Size * headings;
            var best = new float[count];
            var from = new int[count];
            for (var i = 0; i < count; i++)
            {
                best[i] = float.PositiveInfinity;
                from[i] = -1;
            }

            var startCell = ToCell(start);
            var heap = new MinHeap(4096);
            for (var h = 0; h < headings; h++)
            {
                var state = (startCell.y * Size + startCell.x) * headings + h;
                best[state] = 0f;
                heap.Push(0f, state);
            }

            var goal = -1;
            while (heap.Count > 0)
            {
                var (dist, state) = heap.Pop();
                if (dist > best[state])
                {
                    continue;
                }

                var index = state / headings;
                var heading = state % headings;
                var cell = new int2(index % Size, index / Size);
                var altitude = _altitudes[index];
                if (isGoal(cell, altitude))
                {
                    goal = state;
                    break;
                }

                var p = ToWorld(cell);
                for (var di = 0; di < Directions.Length; di++)
                {
                    var next = cell + Directions[di];
                    if (next.x < 0 || next.y < 0 || next.x >= Size || next.y >= Size)
                    {
                        continue;
                    }

                    if (passable != null && !passable(next))
                    {
                        continue;
                    }

                    var nextIndex = next.y * Size + next.x;
                    var q = ToWorld(next);
                    var step = cost(p, q, math.length(q - p), altitude, _altitudes[nextIndex]);
                    if (float.IsInfinity(step) || float.IsNaN(step))
                    {
                        continue;
                    }

                    var nextState = nextIndex * headings + (headings > 1 ? di : 0);
                    if (headings > 1 && from[state] >= 0)
                    {
                        var turn = math.abs(di - heading);
                        if (math.min(turn, Directions.Length - turn) > maxTurnSteps)
                        {
                            continue;
                        }

                        // Neighbouring headings are free: following a contour between two grid headings alternates them.
                        step += turnPenalty * math.max(0, math.min(turn, Directions.Length - turn) - 1);
                    }

                    var candidate = dist + step;
                    if (candidate < best[nextState])
                    {
                        best[nextState] = candidate;
                        from[nextState] = state;
                        heap.Push(candidate, nextState);
                    }
                }
            }

            var route = new List<float2>();
            for (var s = goal; s >= 0; s = from[s])
            {
                var i = s / headings;
                route.Add(ToWorld(new int2(i % Size, i / Size)));
            }

            route.Reverse();
            return route;
        }

        private sealed class MinHeap
        {
            private float[] _keys;
            private int[] _values;

            public MinHeap(int capacity)
            {
                _keys = new float[capacity];
                _values = new int[capacity];
            }

            public int Count { get; private set; }

            public void Push(float key, int value)
            {
                if (Count == _keys.Length)
                {
                    Array.Resize(ref _keys, Count * 2);
                    Array.Resize(ref _values, Count * 2);
                }

                var i = Count++;
                while (i > 0)
                {
                    var parent = (i - 1) / 2;
                    if (_keys[parent] <= key)
                    {
                        break;
                    }

                    _keys[i] = _keys[parent];
                    _values[i] = _values[parent];
                    i = parent;
                }

                _keys[i] = key;
                _values[i] = value;
            }

            public (float key, int value) Pop()
            {
                var top = (_keys[0], _values[0]);
                var lastKey = _keys[--Count];
                var lastValue = _values[Count];
                var i = 0;
                while (true)
                {
                    var child = i * 2 + 1;
                    if (child >= Count)
                    {
                        break;
                    }

                    if (child + 1 < Count && _keys[child + 1] < _keys[child])
                    {
                        child++;
                    }

                    if (_keys[child] >= lastKey)
                    {
                        break;
                    }

                    _keys[i] = _keys[child];
                    _values[i] = _values[child];
                    i = child;
                }

                _keys[i] = lastKey;
                _values[i] = lastValue;
                return top;
            }
        }
    }
}
