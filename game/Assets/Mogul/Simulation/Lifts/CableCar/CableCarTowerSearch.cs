using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Mogul.Simulation.Lifts.Tow;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.CableCar
{
    /// <summary>
    /// Everything the tower search needs about one pair of stations, read from the terrain on the main thread (cable
    /// car design §3): the clearance samples, the station saddles and every candidate tower place every 25 m at least
    /// 100 m from the stations, with its ground and whether a tower may stand there. Immutable, so the search can run
    /// on a worker thread.
    /// </summary>
    public sealed class CableCarSearchInput
    {
        /// <summary>Candidate tower places are this far apart (m).</summary>
        public const float CandidateStep = 25f;

        private CableCarSearchInput() { }

        public CableCarType Type { get; private set; }

        public float Length { get; private set; }

        public float BaseSaddle { get; private set; }

        public float TopSaddle { get; private set; }

        public CableCarLineSamples Samples { get; private set; }

        public float[] CandidateAlong { get; private set; }

        public float[] CandidateGround { get; private set; }

        public bool[] CandidateOk { get; private set; }

        public static CableCarSearchInput Build(in CableCarType type, float2 basePlatform, float2 topPlatform, ITowTerrain terrain, CableCarSite site = null)
        {
            site ??= CableCarSite.None;
            var frame = new LineFrame(basePlatform, topPlatform);
            var lh = frame.HorizontalLength;
            const float stationSaddle = CableCarLayout.PlatformHeight + CableCarLayout.Hanger;
            var along = new List<float>();
            for (var a = CableCarLayout.MinTowerSpacing; a <= lh - CableCarLayout.MinTowerSpacing + 1e-3f; a += CandidateStep)
            {
                along.Add(a);
            }

            var ground = new float[along.Count];
            var ok = new bool[along.Count];
            var scratch = new List<CableCarLineIssue>();
            for (var i = 0; i < along.Count; i++)
            {
                var p = frame.ToMap(new float2(0f, along[i]));
                if (!CableCarLineSolver.OnMapPoint(p, terrain))
                {
                    continue;
                }

                ground[i] = terrain.AltitudeAt(p.x, p.y);
                scratch.Clear();
                CableCarLineSolver.Blockers(scratch, CableCarLine.TowerFootprint(frame, along[i]), along[i], terrain, site, null, null);
                ok[i] = scratch.Count == 0
                        && CableCarLineSolver.TowerSteepness(frame, along[i], terrain) <= CableCarLayout.TowerMaxSteepnessDeg
                        && (site.InPlayArea == null || site.InPlayArea(p));
            }

            return new CableCarSearchInput
            {
                Type = type,
                Length = lh,
                BaseSaddle = terrain.AltitudeAt(basePlatform.x, basePlatform.y) + stationSaddle,
                TopSaddle = terrain.AltitudeAt(topPlatform.x, topPlatform.y) + stationSaddle,
                Samples = CableCarLineSamples.Build(basePlatform, topPlatform, terrain),
                CandidateAlong = along.ToArray(),
                CandidateGround = ground,
                CandidateOk = ok,
            };
        }
    }

    /// <summary>One tower layout the search tried: positions, chosen heights and how far it is from passing.</summary>
    public sealed class CableCarTowerLayout
    {
        public CableCarTowerLayout(float[] along, int[] heights, int problems, float deficit)
        {
            Along = along;
            Heights = heights;
            Problems = problems;
            Deficit = deficit;
        }

        public float[] Along { get; }

        public int[] Heights { get; }

        /// <summary>Failing tower-dependent checks (spans, gradient, bends, clearance per span, tower ground).</summary>
        public int Problems { get; }

        /// <summary>Clearance shortfall summed over the samples (m).</summary>
        public float Deficit { get; }

        public bool Passes => Problems == 0;

        public int TotalHeight
        {
            get
            {
                var sum = 0;
                foreach (var h in Heights)
                {
                    sum += h;
                }

                return sum;
            }
        }

        public List<CableCarTower> Towers()
        {
            var list = new List<CableCarTower>(Along.Length);
            for (var i = 0; i < Along.Length; i++)
            {
                list.Add(new CableCarTower(Along[i], Heights[i]));
            }

            return list;
        }

        /// <summary>Better first: passing, fewest problems, fewest towers, least shortfall, lowest total height, earliest positions.</summary>
        public static int Compare(CableCarTowerLayout a, CableCarTowerLayout b)
        {
            var c = a.Problems.CompareTo(b.Problems);
            if (c != 0) return c;
            c = a.Along.Length.CompareTo(b.Along.Length);
            if (c != 0) return c;
            if (!a.Passes)
            {
                c = a.Deficit.CompareTo(b.Deficit);
                if (c != 0) return c;
            }

            c = a.TotalHeight.CompareTo(b.TotalHeight);
            if (c != 0) return c;
            for (var i = 0; i < a.Along.Length; i++)
            {
                c = a.Along[i].CompareTo(b.Along[i]);
                if (c != 0) return c;
            }

            return 0;
        }
    }

    /// <summary>
    /// The tower suggestion (cable-car-line "Towers suggested by the game", cable car design §3): the fewest towers
    /// (0–3) that make the line pass, then the lowest total height, then the earliest positions; when none passes, the
    /// layout with the fewest problems. 0 and 1 tower are searched in full over the candidate places; 2 and 3 towers
    /// greedily (add a tower at the worst shortfall or in the longest span, then move each tower ±100 m in 25 m steps).
    /// Pure and deterministic over a <see cref="CableCarSearchInput"/>.
    /// </summary>
    public static class CableCarTowerSearch
    {
        private const int RefineSteps = 4;

        [ThreadStatic] private static Dictionary<long, CableCarTowerLayout> _memo;

        public static CableCarTowerLayout Run(CableCarSearchInput input)
        {
            _memo = new Dictionary<long, CableCarTowerLayout>();
            try
            {
                return RunSearch(input);
            }
            finally
            {
                _memo = null;
            }
        }

        private static CableCarTowerLayout RunSearch(CableCarSearchInput input)
        {
            var best = Evaluate(input, Array.Empty<int>());
            if (best.Passes)
            {
                return best;
            }

            // One tower: every candidate.
            CableCarTowerLayout bestOne = null;
            int[] bestOneIdx = null;
            for (var i = 0; i < input.CandidateAlong.Length; i++)
            {
                var layout = Evaluate(input, new[] { i });
                if (bestOne == null || CableCarTowerLayout.Compare(layout, bestOne) < 0)
                {
                    bestOne = layout;
                    bestOneIdx = new[] { i };
                }
            }

            if (bestOne == null)
            {
                return best;
            }

            if (CableCarTowerLayout.Compare(bestOne, best) < 0)
            {
                best = bestOne;
            }

            if (bestOne.Passes)
            {
                return bestOne;
            }

            // Two and three towers, greedily from the best layout with one fewer.
            var current = bestOneIdx;
            var currentLayout = bestOne;
            for (var n = 2; n <= CableCarCatalogue.MaxTowers; n++)
            {
                var add = WorstPlace(input, currentLayout);
                var seeds = new List<int[]>();
                foreach (var candidate in Near(input, add))
                {
                    var trial = Insert(current, candidate);
                    if (trial != null)
                    {
                        seeds.Add(trial);
                    }
                }

                // Also try spreading the towers evenly, so a line whose single best tower sits badly still finds a layout.
                var even = Even(input, n);
                if (even != null)
                {
                    seeds.Add(even);
                }

                CableCarTowerLayout bestN = null;
                int[] bestNIdx = null;
                foreach (var seed in seeds)
                {
                    var (idx, layout) = Refine(input, seed);
                    if (bestN == null || CableCarTowerLayout.Compare(layout, bestN) < 0)
                    {
                        bestN = layout;
                        bestNIdx = idx;
                    }
                }

                if (bestN == null)
                {
                    break;
                }

                if (CableCarTowerLayout.Compare(bestN, best) < 0)
                {
                    best = bestN;
                }

                if (bestN.Passes)
                {
                    return bestN;
                }

                current = bestNIdx;
                currentLayout = bestN;
            }

            return best;
        }

        /// <summary>Lowest tower heights for towers at <paramref name="along"/> on grounds <paramref name="ground"/> (player layouts too).</summary>
        public static int[] ChooseHeights(CableCarSearchInput input, float[] along, float[] ground)
        {
            var heights = new int[along.Length];
            for (var i = 0; i < heights.Length; i++)
            {
                heights[i] = CableCarCatalogue.MinTowerHeight;
            }

            var supports = Supports(input, along, ground, heights);
            for (var guard = 0; guard < 16; guard++)
            {
                var raised = false;
                for (var k = 0; k < supports.Length - 1; k++)
                {
                    if (input.Samples.SpanClear(supports, k))
                    {
                        continue;
                    }

                    foreach (var j in new[] { k - 1, k })
                    {
                        if (j >= 0 && j < heights.Length && heights[j] < CableCarCatalogue.MaxTowerHeight)
                        {
                            heights[j] += CableCarCatalogue.TowerHeightStep;
                            raised = true;
                        }
                    }
                }

                if (!raised)
                {
                    break;
                }

                supports = Supports(input, along, ground, heights);
            }

            return heights;
        }

        private static (float Along, float Saddle)[] Supports(CableCarSearchInput input, float[] along, float[] ground, int[] heights)
        {
            var s = new (float, float)[along.Length + 2];
            s[0] = (0f, input.BaseSaddle);
            for (var i = 0; i < along.Length; i++)
            {
                s[i + 1] = (along[i], ground[i] + heights[i]);
            }

            s[s.Length - 1] = (input.Length, input.TopSaddle);
            return s;
        }

        internal static CableCarTowerLayout Evaluate(CableCarSearchInput input, int[] idx)
        {
            long key = idx.Length;
            foreach (var i in idx)
            {
                key = key * 1024 + i + 1;
            }

            if (_memo != null && _memo.TryGetValue(key, out var known))
            {
                return known;
            }

            var layout = EvaluateNew(input, idx);
            if (_memo != null)
            {
                _memo[key] = layout;
            }

            return layout;
        }

        private static CableCarTowerLayout EvaluateNew(CableCarSearchInput input, int[] idx)
        {
            var along = new float[idx.Length];
            var ground = new float[idx.Length];
            var problems = 0;
            for (var i = 0; i < idx.Length; i++)
            {
                along[i] = input.CandidateAlong[idx[i]];
                ground[i] = input.CandidateGround[idx[i]];
                if (!input.CandidateOk[idx[i]])
                {
                    problems++;
                }
            }

            var heights = ChooseHeights(input, along, ground);
            var supports = Supports(input, along, ground, heights);
            var deficit = 0f;
            var maxSlope = math.tan(math.radians(input.Type.MaxGradientDeg));
            for (var k = 0; k < supports.Length - 1; k++)
            {
                var span = supports[k + 1].Along - supports[k].Along;
                if (span > input.Type.MaxSpan + CableCarLineSolver.LengthTolerance)
                {
                    problems++;
                }

                var a = supports[k].Saddle;
                var b = supports[k + 1].Saddle;
                if (math.abs(CableCarSpan.Slope(a, b, span, 0f)) > maxSlope || math.abs(CableCarSpan.Slope(a, b, span, 1f)) > maxSlope)
                {
                    problems++;
                }

                var d = input.Samples.SpanDeficit(supports, k, out _);
                if (d > 0f)
                {
                    problems++;
                    deficit += d;
                }

                if (k > 0)
                {
                    var bend = math.abs(CableCarSpan.Bend(supports[k - 1].Saddle, supports[k].Along - supports[k - 1].Along, a, span, b));
                    if (bend > CableCarLayout.MaxBendDeg)
                    {
                        problems++;
                    }
                }
            }

            return new CableCarTowerLayout(along, heights, problems, deficit);
        }

        /// <summary>Where to add the next tower: the worst clearance shortfall, else the middle of the longest span.</summary>
        private static float WorstPlace(CableCarSearchInput input, CableCarTowerLayout layout)
        {
            var ground = new float[layout.Along.Length];
            for (var i = 0; i < ground.Length; i++)
            {
                ground[i] = input.CandidateGround[IndexOf(input, layout.Along[i])];
            }

            var supports = Supports(input, layout.Along, ground, layout.Heights);
            var worst = 0f;
            var at = float.NaN;
            var longest = 0f;
            var mid = input.Length * 0.5f;
            for (var k = 0; k < supports.Length - 1; k++)
            {
                var d = input.Samples.SpanDeficit(supports, k, out var where);
                if (d > worst)
                {
                    worst = d;
                    at = where;
                }

                var span = supports[k + 1].Along - supports[k].Along;
                if (span > longest)
                {
                    longest = span;
                    mid = supports[k].Along + span * 0.5f;
                }
            }

            return float.IsNaN(at) ? mid : at;
        }

        private static int IndexOf(CableCarSearchInput input, float along) =>
            math.clamp((int)math.round((along - input.CandidateAlong[0]) / CableCarSearchInput.CandidateStep), 0, input.CandidateAlong.Length - 1);

        private static IEnumerable<int> Near(CableCarSearchInput input, float along)
        {
            var i = IndexOf(input, along);
            yield return i;
            for (var d = 1; d <= 2; d++)
            {
                if (i - d >= 0) yield return i - d;
                if (i + d < input.CandidateAlong.Length) yield return i + d;
            }
        }

        /// <summary>Adds candidate <paramref name="c"/> to the sorted layout; null when it would stand closer than 100 m to another tower.</summary>
        private static int[] Insert(int[] idx, int c)
        {
            var spacing = (int)math.round(CableCarLayout.MinTowerSpacing / CableCarSearchInput.CandidateStep);
            var list = new List<int>(idx);
            foreach (var i in list)
            {
                if (math.abs(i - c) < spacing)
                {
                    return null;
                }
            }

            list.Add(c);
            list.Sort();
            return list.ToArray();
        }

        private static int[] Even(CableCarSearchInput input, int n)
        {
            var idx = new int[n];
            for (var i = 0; i < n; i++)
            {
                idx[i] = IndexOf(input, input.Length * (i + 1) / (n + 1));
            }

            return Valid(idx) ? idx : null;
        }

        private static bool Valid(int[] idx)
        {
            var spacing = (int)math.round(CableCarLayout.MinTowerSpacing / CableCarSearchInput.CandidateStep);
            for (var i = 1; i < idx.Length; i++)
            {
                if (idx[i] - idx[i - 1] < spacing)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Moves each tower in turn ±100 m in 25 m steps while that improves the layout, twice over.</summary>
        private static (int[] Idx, CableCarTowerLayout Layout) Refine(CableCarSearchInput input, int[] seed)
        {
            var idx = (int[])seed.Clone();
            var best = Evaluate(input, idx);
            for (var pass = 0; pass < 2; pass++)
            {
                var improved = false;
                for (var t = 0; t < idx.Length; t++)
                {
                    var keep = idx[t];
                    var bestPos = keep;
                    for (var d = -RefineSteps; d <= RefineSteps; d++)
                    {
                        var c = keep + d;
                        if (d == 0 || c < 0 || c >= input.CandidateAlong.Length)
                        {
                            continue;
                        }

                        idx[t] = c;
                        if (!Valid(idx))
                        {
                            continue;
                        }

                        var layout = Evaluate(input, idx);
                        if (CableCarTowerLayout.Compare(layout, best) < 0)
                        {
                            best = layout;
                            bestPos = c;
                            improved = true;
                        }
                    }

                    idx[t] = bestPos;
                }

                if (!improved)
                {
                    break;
                }
            }

            return (idx, best);
        }
    }

    /// <summary>
    /// Runs tower suggestions for the build tool (cable car design §3): the search for a station pair runs on a worker
    /// thread and its result is cached per type and station pair, so the preview shows "Finding towers…" until it is
    /// done and moving back to a pair tried before is instant.
    /// </summary>
    public sealed class CableCarTowerSuggester
    {
        private readonly Dictionary<(string, int2, int2), Task<CableCarTowerLayout>> _cache = new Dictionary<(string, int2, int2), Task<CableCarTowerLayout>>();

        /// <summary>Whether to search on a worker thread (true in the game; tests may run it inline).</summary>
        public bool Background { get; set; } = true;

        /// <summary>
        /// The suggestion for the pair, when ready; else starts (or keeps) its search and returns false. Positions are
        /// keyed to the decimetre.
        /// </summary>
        public bool TryGet(in CableCarType type, float2 basePlatform, float2 topPlatform, ITowTerrain terrain, CableCarSite site, out List<CableCarTower> towers)
        {
            var key = (type.Id, (int2)math.round(basePlatform * 10f), (int2)math.round(topPlatform * 10f));
            if (!_cache.TryGetValue(key, out var task))
            {
                var input = CableCarSearchInput.Build(type, basePlatform, topPlatform, terrain, site);
                task = Background ? Task.Run(() => CableCarTowerSearch.Run(input)) : Task.FromResult(CableCarTowerSearch.Run(input));
                _cache[key] = task;
            }

            if (task.IsCompleted)
            {
                towers = task.Result.Towers();
                return true;
            }

            towers = null;
            return false;
        }

        /// <summary>Forgets every cached suggestion (the terrain, lifts or buildings changed).</summary>
        public void Clear() => _cache.Clear();
    }

    public static partial class CableCarLineSolver
    {
        /// <summary>The game's tower suggestion for the station pair, computed now.</summary>
        public static List<CableCarTower> SuggestTowers(in CableCarType type, float2 basePlatform, float2 topPlatform, ITowTerrain terrain, CableCarSite site = null) =>
            CableCarTowerSearch.Run(CableCarSearchInput.Build(type, basePlatform, topPlatform, terrain, site)).Towers();

        /// <summary>Towers at the player's places <paramref name="along"/> with their heights chosen again (lowest that clear the ground, 15–60 m).</summary>
        public static List<CableCarTower> ChooseHeights(in CableCarType type, float2 basePlatform, float2 topPlatform, IReadOnlyList<float> along,
            ITowTerrain terrain)
        {
            var sorted = new List<float>(along);
            sorted.Sort();
            var frame = new LineFrame(basePlatform, topPlatform);
            var ground = new float[sorted.Count];
            for (var i = 0; i < ground.Length; i++)
            {
                var p = frame.ToMap(new float2(0f, sorted[i]));
                ground[i] = terrain.AltitudeAt(p.x, p.y);
            }

            var input = CableCarSearchInput.Build(type, basePlatform, topPlatform, terrain);
            var heights = CableCarTowerSearch.ChooseHeights(input, sorted.ToArray(), ground);
            var towers = new List<CableCarTower>();
            for (var i = 0; i < heights.Length; i++)
            {
                towers.Add(new CableCarTower(sorted[i], heights[i]));
            }

            return towers;
        }

        /// <summary>
        /// The line with the game's suggested towers (<paramref name="along"/> null) or with towers at the player's
        /// places and heights chosen again, checked.
        /// </summary>
        public static CableCarLinePlan Plan(in CableCarType type, float2 basePlatform, float2 topPlatform, IReadOnlyList<float> along,
            ITowTerrain terrain, CableCarSite site = null)
        {
            var frame = new LineFrame(basePlatform, topPlatform);
            if (frame.HorizontalLength < 2f * CableCarLayout.ApproachLength + 10f
                || !OnMap(CableCarLine.BaseFootprint(frame), terrain) || !OnMap(CableCarLine.TopFootprint(frame, frame.HorizontalLength), terrain))
            {
                return Check(type, basePlatform, topPlatform, null, terrain, site);
            }

            // Towers are chosen on the ground as it will be with the base station levelled (lift-station-levelling).
            var levelled = LevelBase(new List<CableCarLineIssue>(), null, null, CableCarLine.BaseFootprint(frame), basePlatform, terrain, site ?? CableCarSite.None);
            var towers = along == null ? SuggestTowers(type, basePlatform, topPlatform, levelled, site) : ChooseHeights(type, basePlatform, topPlatform, along, levelled);
            return Check(type, basePlatform, topPlatform, towers, terrain, site);
        }
    }
}
