using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    public sealed class AuditCheck
    {
        public AuditCheck(string name, bool passed, string detail)
        {
            Name = name;
            Passed = passed;
            Detail = detail;
        }

        public string Name { get; }
        public bool Passed { get; }
        public string Detail { get; }

        public override string ToString() => $"{(Passed ? "PASS" : "FAIL")}  {Name}: {Detail}";
    }

    public sealed class AuditReport
    {
        public List<AuditCheck> Checks { get; } = new List<AuditCheck>();

        public bool Passed => Checks.All(c => c.Passed);

        public AuditCheck this[string name] =>
            Checks.FirstOrDefault(c => c.Name == name) ?? throw new KeyNotFoundException(name);

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.AppendLine(Passed ? "Base map audit: all checks pass" : "Base map audit: FAILED");
            foreach (var check in Checks)
            {
                sb.AppendLine(check.ToString());
            }

            return sb.ToString();
        }
    }

    /// <summary>
    /// Measures a base map against every number in the base-terrain and terrain-cover specs.
    /// Used by the generator window, by tests on the coarse generator output, and by a test on the
    /// committed map. Each check is also callable on its own.
    /// </summary>
    public static partial class MapAudit
    {
        public const string MapSize = "Map size";
        public const string ValleyReference = "Valley reference altitude";
        public const string Summit = "Summit altitude";
        public const string ValleyFlat = "Flat valley floor";
        public const string ValleyEmpty = "Valley is empty";
        public const string Apron = "Gentle apron";
        public const string SteepnessMix = "Steepness mix";
        public const string SteeperUpHigh = "Steeper higher up";
        public const string CliffDrop = "Cliffs and rock walls";
        public const string EasyCorridor = "Easy way down";

        public static AuditReport Run(GeneratedMap map) => Run(new AuditSamples(map.Heights, map.Regions), map.Cover);

        /// <summary>Every base-terrain and terrain-cover check.</summary>
        public static AuditReport Run(AuditSamples samples, MapCover cover)
        {
            var report = RunLandform(samples, cover.ObjectPositions());
            AddCoverChecks(report, samples, cover);
            return report;
        }

        /// <summary>The base-terrain checks only.</summary>
        public static AuditReport RunLandform(AuditSamples samples, IReadOnlyList<float2> objectPositions)
        {
            var report = new AuditReport();
            report.Checks.Add(CheckMapSize(samples));
            report.Checks.Add(CheckValleyReference(samples));
            report.Checks.Add(CheckSummit(samples));
            report.Checks.Add(CheckValleyFlat(samples));
            report.Checks.Add(CheckValleyEmpty(samples, objectPositions));
            report.Checks.Add(CheckApron(samples));
            report.Checks.Add(CheckSteepnessMix(samples));
            report.Checks.Add(CheckSteeperUpHigh(samples));
            report.Checks.Add(CheckCliffDrop(samples));
            report.Checks.Add(CheckEasyCorridor(samples));
            report.Checks.Add(CheckBuildableStartArea(samples));
            return report;
        }

        public static AuditCheck CheckMapSize(AuditSamples s)
        {
            var ok = math.abs(s.Field.WidthMetres - MapAltitude.MapSize) < 0.01f &&
                     math.abs(s.Field.DepthMetres - MapAltitude.MapSize) < 0.01f;
            return new AuditCheck(MapSize, ok, $"{s.Field.WidthMetres:0} × {s.Field.DepthMetres:0} m");
        }

        public static AuditCheck CheckValleyReference(AuditSamples s)
        {
            var x = MapAltitude.MapSize * 0.5f;
            var z = s.Regions.ValleyEdgeZ(x) * 0.5f;
            var altitude = s.Field.AltitudeAt(x, z);
            return new AuditCheck(ValleyReference, math.abs(altitude - s.Profile.ValleyFloor) <= 15f,
                $"{altitude:0.0} m at the valley centre ({s.Profile.ValleyFloor:0} ± 15)");
        }

        public static AuditCheck CheckSummit(AuditSamples s)
        {
            var best = float.MinValue;
            var at = float2.zero;
            var field = s.Field;
            for (var z = 0; z < field.SizeZ; z++)
            {
                for (var x = 0; x < field.SizeX; x++)
                {
                    if (field[x, z] > best)
                    {
                        best = field[x, z];
                        at = new float2(x, z) * field.Spacing;
                    }
                }
            }

            var onMountain = s.Regions.Classify(at.x, at.y) == MapRegion.Mountain;
            return new AuditCheck(Summit, math.abs(best - s.Profile.Summit) <= 10f && onMountain,
                $"{best:0.0} m at ({at.x:0}, {at.y:0}){(onMountain ? "" : ", not on the mountain")} ({s.Profile.Summit - 10f:0}–{s.Profile.Summit + 10f:0})");
        }

        public static AuditCheck CheckValleyFlat(AuditSamples s)
        {
            int count = 0, gentle = 0, tooSteep = 0, offLevel = 0;
            for (var i = 0; i < s.Count; i++)
            {
                if (s.Region[i] != MapRegion.Valley)
                {
                    continue;
                }

                count++;
                if (s.Steepness[i] <= 5f)
                {
                    gentle++;
                }

                if (s.Steepness[i] > 10f)
                {
                    tooSteep++;
                }

                if (math.abs(s.Altitude[i] - s.Profile.ValleyFloor) > 15f)
                {
                    offLevel++;
                }
            }

            var area = count * s.CellArea / 1e6f;
            var share = count == 0 ? 0f : (float)gentle / count;
            var ok = area >= 1.2f && share >= 0.9f && tooSteep == 0 && offLevel == 0;
            return new AuditCheck(ValleyFlat, ok,
                $"{area:0.00} km² (≥ 1.2), {share:P1} at ≤ 5° (≥ 90%), {tooSteep} samples > 10°, {offLevel} samples off {s.Profile.ValleyFloor:0} ± 15 m");
        }

        public static AuditCheck CheckValleyEmpty(AuditSamples s, IReadOnlyList<float2> objects)
        {
            var inside = objects.Count(p => s.Regions.Classify(p.x, p.y) == MapRegion.Valley);
            return new AuditCheck(ValleyEmpty, inside == 0, $"{inside} of {objects.Count} objects on the valley floor");
        }

        /// <summary>Columns across the apron where every sample in the first 300 m uphill is ≤ 10°; the widest run must be ≥ 400 m.</summary>
        public static AuditCheck CheckApron(AuditSamples s)
        {
            var bestRun = 0f;
            var run = 0f;
            var step = s.Spacing;
            for (var x = 0f; x <= MapAltitude.MapSize; x += step)
            {
                var ok = s.Regions.InsideSideMargins(x);
                if (ok)
                {
                    var edge = s.Regions.ValleyEdgeZ(x);
                    for (var d = 0f; d <= 300f && ok; d += step)
                    {
                        ok = s.Field.SteepnessAt(x, edge + d) <= 10f;
                    }
                }

                run = ok ? run + step : 0f;
                bestRun = math.max(bestRun, run);
            }

            return new AuditCheck(Apron, bestRun >= 400f, $"{bestRun:0} m wide run at ≤ 10° for 300 m uphill (≥ 400)");
        }

        public static AuditCheck CheckSteepnessMix(AuditSamples s)
        {
            int total = 0, under15 = 0, mid = 0, steep = 0, sheer = 0;
            for (var i = 0; i < s.Count; i++)
            {
                if (s.Region[i] != MapRegion.Mountain)
                {
                    continue;
                }

                total++;
                var v = s.Steepness[i];
                if (v < 15f)
                {
                    under15++;
                }
                else if (v < 30f)
                {
                    mid++;
                }
                else if (v <= 45f)
                {
                    steep++;
                }
                else
                {
                    sheer++;
                }
            }

            float Share(int n) => total == 0 ? 0f : (float)n / total;
            var ok = Share(under15) >= 0.15f && Share(mid) >= 0.30f && Share(steep) >= 0.15f && Share(sheer) >= 0.02f;
            if (!s.HoldsBaseSteepnessMix)
            {
                ok = true; // reported, not held: the base map's mix is not a rule for other maps (design §4)
            }

            return new AuditCheck(SteepnessMix, ok,
                $"<15°: {Share(under15):P1} (≥ 15%), 15–30°: {Share(mid):P1} (≥ 30%), 30–45°: {Share(steep):P1} (≥ 15%), >45°: {Share(sheer):P1} (≥ 2%){(s.HoldsBaseSteepnessMix ? "" : "; reported only, held on the base map")}");
        }

        public static AuditCheck CheckSteeperUpHigh(AuditSamples s)
        {
            int above = 0, aboveSteep = 0, below = 0, belowSteep = 0;
            for (var i = 0; i < s.Count; i++)
            {
                if (s.Region[i] != MapRegion.Mountain)
                {
                    continue;
                }

                var steep = s.Steepness[i] > 30f;
                if (s.Altitude[i] > s.Profile.Treeline)
                {
                    above++;
                    aboveSteep += steep ? 1 : 0;
                }
                else
                {
                    below++;
                    belowSteep += steep ? 1 : 0;
                }
            }

            var upper = above == 0 ? 0f : (float)aboveSteep / above;
            var lower = below == 0 ? 0f : (float)belowSteep / below;
            return new AuditCheck(SteeperUpHigh, upper > lower, $"> 30°: {upper:P1} above {s.Profile.Treeline:0} m vs {lower:P1} below");
        }

        public static AuditCheck CheckCliffDrop(AuditSamples s)
        {
            var visited = new bool[s.Count];
            var stack = new Stack<int>();
            var bestSpan = 0f;
            var count = 0;
            for (var i = 0; i < s.Count; i++)
            {
                if (visited[i] || s.Steepness[i] <= 45f)
                {
                    continue;
                }

                count++;
                float min = float.MaxValue, max = float.MinValue;
                visited[i] = true;
                stack.Push(i);
                while (stack.Count > 0)
                {
                    var c = stack.Pop();
                    min = math.min(min, s.Altitude[c]);
                    max = math.max(max, s.Altitude[c]);
                    foreach (var n in s.Neighbours(c))
                    {
                        if (!visited[n] && s.Steepness[n] > 45f)
                        {
                            visited[n] = true;
                            stack.Push(n);
                        }
                    }
                }

                bestSpan = math.max(bestSpan, max - min);
            }

            return new AuditCheck(CliffDrop, bestSpan >= 80f, $"largest rock wall spans {bestSpan:0} m in height over {count} walls (≥ 80)");
        }

        /// <summary>Search from the treeline to the apron over ground of 25° or less, 30 m wide.</summary>
        public static AuditCheck CheckEasyCorridor(AuditSamples s)
        {
            var gentle = new bool[s.Count];
            for (var i = 0; i < s.Count; i++)
            {
                gentle[i] = s.Steepness[i] <= 25f;
            }

            // A cell is usable when everything within 15 m (half the corridor width) is gentle.
            var radius = (int)math.ceil(15f / s.Spacing);
            var usable = new bool[s.Count];
            for (var z = 0; z < s.Size; z++)
            {
                for (var x = 0; x < s.Size; x++)
                {
                    var ok = true;
                    for (var dz = -radius; dz <= radius && ok; dz++)
                    {
                        for (var dx = -radius; dx <= radius && ok; dx++)
                        {
                            if ((dx * dx + dz * dz) * s.Spacing * s.Spacing > 15f * 15f)
                            {
                                continue;
                            }

                            var nx = x + dx;
                            var nz = z + dz;
                            if (nx < 0 || nz < 0 || nx >= s.Size || nz >= s.Size)
                            {
                                continue;
                            }

                            ok = gentle[nz * s.Size + nx];
                        }
                    }

                    usable[z * s.Size + x] = ok;
                }
            }

            var seen = new bool[s.Count];
            var queue = new Queue<int>();
            for (var i = 0; i < s.Count; i++)
            {
                if (usable[i] && s.Altitude[i] >= s.Profile.Treeline && s.Region[i] == MapRegion.Mountain)
                {
                    seen[i] = true;
                    queue.Enqueue(i);
                }
            }

            var starts = queue.Count;
            var found = false;
            while (queue.Count > 0 && !found)
            {
                var c = queue.Dequeue();
                if (s.Region[c] == MapRegion.Apron)
                {
                    found = true;
                    break;
                }

                foreach (var n in s.Neighbours(c))
                {
                    if (!seen[n] && usable[n])
                    {
                        seen[n] = true;
                        queue.Enqueue(n);
                    }
                }
            }

            return new AuditCheck(EasyCorridor, found,
                found ? "a 30 m wide route at ≤ 25° joins the treeline to the apron" : $"no route at ≤ 25° from {starts} usable treeline samples to the apron");
        }
    }

    /// <summary>The map sampled once on a regular grid: altitude, 30 m steepness and region per sample.</summary>
    public sealed class AuditSamples
    {
        public AuditSamples(HeightField field, MapRegions regions, float spacing = 0f)
        {
            Field = field;
            Regions = regions;
            Spacing = spacing > 0f ? spacing : math.max(field.Spacing, 4f);
            Size = (int)math.floor(field.WidthMetres / Spacing) + 1;
            Count = Size * Size;
            Altitude = new float[Count];
            Steepness = new float[Count];
            Region = new MapRegion[Count];
            for (var z = 0; z < Size; z++)
            {
                for (var x = 0; x < Size; x++)
                {
                    var i = z * Size + x;
                    var px = x * Spacing;
                    var pz = z * Spacing;
                    Altitude[i] = field.AltitudeAt(px, pz);
                    Steepness[i] = field.SteepnessAt(px, pz);
                    Region[i] = regions.Classify(px, pz);
                }
            }
        }

        public HeightField Field { get; }
        public MapRegions Regions { get; }

        /// <summary>The altitude profile the checks measure against (the map settings' profile).</summary>
        public MapProfile Profile => Regions.Profile;

        /// <summary>
        /// Whether the steepness mix is held to the base map's percentages (design §4): only on the base map's profile;
        /// other maps report their mix without being held to it.
        /// </summary>
        public bool HoldsBaseSteepnessMix => Profile.SameAs(MapProfile.Base);
        public float Spacing { get; }
        public int Size { get; }
        public int Count { get; }
        public float CellArea => Spacing * Spacing;
        public float[] Altitude { get; }
        public float[] Steepness { get; }
        public MapRegion[] Region { get; }

        public float2 Position(int index) => new float2(index % Size, index / Size) * Spacing;

        public IEnumerable<int> Neighbours(int index)
        {
            var x = index % Size;
            var z = index / Size;
            for (var dz = -1; dz <= 1; dz++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    if ((dx != 0 || dz != 0) && x + dx >= 0 && z + dz >= 0 && x + dx < Size && z + dz < Size)
                    {
                        yield return (z + dz) * Size + x + dx;
                    }
                }
            }
        }
    }
}
