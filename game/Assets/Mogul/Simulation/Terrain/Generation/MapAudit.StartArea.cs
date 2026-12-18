using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    public static partial class MapAudit
    {
        public const string BuildableStartArea = "Buildable start area";

        /// <summary>The start area of a new game ("Foot of the mountain" in the play-area settings): x min/max, z min/max.</summary>
        public static readonly float4 StartArea = new float4(1448f, 2648f, 150f, 1350f);

        /// <summary>Steepest ground that still counts as buildable (the tow lift limit).</summary>
        public const float BuildableDegrees = 30f;

        /// <summary>Ground steeper than this forms the steep rock patches that are measured.</summary>
        public const float SteepPatchDegrees = 35f;

        public const float MinBuildableShare = 0.85f;
        public const float MaxSteepPatchArea = 2500f;

        /// <summary>
        /// Spec base-terrain, "Buildable start area": share of the start area at 30° or flatter and the
        /// largest 8-connected patch steeper than 35° inside it.
        /// </summary>
        public static AuditCheck CheckBuildableStartArea(AuditSamples s) => CheckBuildableStartArea(s, StartArea);

        public static AuditCheck CheckBuildableStartArea(AuditSamples s, float4 area)
        {
            var result = MeasureStartArea(s, area);
            var ok = result.Share >= MinBuildableShare && result.LargestPatch <= MaxSteepPatchArea;
            return new AuditCheck(BuildableStartArea, ok,
                $"{result.Share:P1} at ≤ {BuildableDegrees:0}° (≥ {MinBuildableShare:P0}), largest patch > {SteepPatchDegrees:0}° " +
                $"{result.LargestPatch:0} m² (≤ {MaxSteepPatchArea:0}){result.LargestAt}");
        }

        public readonly struct StartAreaMeasure
        {
            public StartAreaMeasure(float share, float largestPatch, string largestAt)
            {
                Share = share;
                LargestPatch = largestPatch;
                LargestAt = largestAt;
            }

            /// <summary>Share of the area at 30° or flatter (0–1).</summary>
            public float Share { get; }

            /// <summary>Area of the largest connected patch steeper than 35°, in m².</summary>
            public float LargestPatch { get; }

            /// <summary>Where the largest patch lies (empty when there is none).</summary>
            public string LargestAt { get; }
        }

        public static StartAreaMeasure MeasureStartArea(AuditSamples s, float4 area)
        {
            bool Inside(int index)
            {
                var p = s.Position(index);
                return p.x >= area.x && p.x <= area.y && p.y >= area.z && p.y <= area.w;
            }

            int count = 0, buildable = 0;
            var visited = new bool[s.Count];
            var largest = 0;
            var largestAt = "";
            var stack = new Stack<int>();
            for (var i = 0; i < s.Count; i++)
            {
                if (!Inside(i))
                {
                    continue;
                }

                count++;
                if (s.Steepness[i] <= BuildableDegrees)
                {
                    buildable++;
                }

                if (visited[i] || s.Steepness[i] <= SteepPatchDegrees)
                {
                    continue;
                }

                // Flood fill one 8-connected steep patch.
                var size = 0;
                var min = new float2(float.MaxValue);
                var max = new float2(float.MinValue);
                visited[i] = true;
                stack.Push(i);
                while (stack.Count > 0)
                {
                    var j = stack.Pop();
                    size++;
                    var p = s.Position(j);
                    min = math.min(min, p);
                    max = math.max(max, p);
                    foreach (var n in s.Neighbours(j))
                    {
                        if (!visited[n] && Inside(n) && s.Steepness[n] > SteepPatchDegrees)
                        {
                            visited[n] = true;
                            stack.Push(n);
                        }
                    }
                }

                if (size > largest)
                {
                    largest = size;
                    largestAt = $" at x {min.x:0}–{max.x:0}, z {min.y:0}–{max.y:0}";
                }
            }

            var share = count == 0 ? 0f : (float)buildable / count;
            return new StartAreaMeasure(share, largest * s.CellArea, largestAt);
        }
    }
}
