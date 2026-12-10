using System;
using System.Collections.Generic;
using Mogul.Simulation.Terrain.Editing;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Tow
{
    /// <summary>
    /// Lays out a tow lift line between two stations and checks it (design §2–3, tow-lift-line). One pure function
    /// that the preview, the build command and later systems all call, so what is previewed is what is built.
    /// </summary>
    public static class TowLineSolver
    {
        // Geometry (design §2).
        public const float StationCableHeight = 4.5f;
        public const float BaseZMin = -6f, BaseZMax = 4f, BaseXMin = -4f, BaseXMax = 5f;
        public const float TopZMin = -4f, TopZMax = 5f, TopXMin = -4f, TopXMax = 4f;
        public const float CorridorXMin = -3f, CorridorXMax = 4f;
        public const float BaseCheckRadius = 6f;

        // Poles and cable (design §3).
        public const float MinPoleHeight = 4.5f;
        public const float MaxPoleHeight = 10f;
        public const float PoleHeightStep = 0.5f;
        public const int PoleHeightCount = 12;
        public const float MinClearance = 3.5f;
        public const float MaxClearance = 8f;
        public const float TargetClearance = 6f;
        public const float SagFraction = 0.01f;
        public const float MaxBendDeg = 15f;
        public const float SampleStep = 2f;
        public const float MinSplitSpan = 15f;
        public const int MaxInserts = 8;

        /// <summary>Length of the pieces a footprint or corridor is cut into for obstacle queries (m).</summary>
        public const float ObstacleQueryPiece = 32f;

        // Checks.
        public const float MinRise = 5f;
        public const float GradientWindow = 10f;
        public const float MaxDownhillDeg = 5f;
        /// <summary>
        /// Station ground limit. The design said 12°, but the spec calls a line up an even 15° slope valid and 18°/20°
        /// station ground too steep, so the limit sits between them; the station pad follows the slope.
        /// </summary>
        public const float StationMaxSteepnessDeg = 16f;
        /// <summary>Largest spread of the ground around the footprint's best-fit plane (bumps the pad cannot absorb).</summary>
        public const float StationMaxHeightRange = 1.5f;

        /// <summary>Slack on the length limits for rounding (a line of 50 m is not "too short: 50 m").</summary>
        public const float LengthTolerance = 0.01f;

        private const float BendWeight = 0.1f; // metres of violation per degree of excess bend

        /// <summary>Solves a line: poles, heights, figures, issues and cleared trees.</summary>
        /// <param name="levelling">
        /// What a station levelling must keep clear of (lift-station-levelling); null: only <paramref name="lifts"/>.
        /// </param>
        public static TowLinePlan Solve(in TowLineRequest request, ITowTerrain terrain, ILiftOccupancy lifts = null, LevellingSite levelling = null)
        {
            lifts ??= NoLifts.Instance;
            levelling ??= new LevellingSite { Lifts = lifts };
            var plan = new TowLinePlan(request);
            var type = request.Type;
            var frame = plan.Frame;
            var lh = frame.HorizontalLength;

            plan.BaseFootprint = OrientedRect.FromFrame(frame, BaseZMin, BaseZMax, BaseXMin, BaseXMax);
            plan.TopFootprint = OrientedRect.FromFrame(frame, lh + TopZMin, lh + TopZMax, TopXMin, TopXMax);
            plan.Corridor = OrientedRect.FromFrame(frame, BaseZMax, math.max(BaseZMax, lh + TopZMin), CorridorXMin, CorridorXMax);

            // 1. On the map: every corner of both footprints must be inside.
            if (!Inside(plan.BaseFootprint, terrain) || !Inside(plan.TopFootprint, terrain))
            {
                var outside = Inside(plan.BaseFootprint, terrain) ? request.Top : request.Base;
                plan.Issues.Add(new TowLineIssue(TowLineIssueKind.OutsideMap, outside, Inside(plan.BaseFootprint, terrain) ? lh : 0f));
                return plan;
            }

            // 2. Station ground: a station that fails is levelled (base first, then top on the result), and the rest of
            //    the line is solved on the levelled ground (lift-station-levelling).
            if (lh >= 1f)
            {
                var view = new LevelledTowTerrain(terrain);
                LevelStation(plan, view, plan.BaseFootprint, ApronSides.Behind, TowLineIssueKind.BaseTooSteepToLevel, 0, request.Base, 0f, levelling);
                LevelStation(plan, view, plan.TopFootprint, ApronSides.Ahead, TowLineIssueKind.TopTooSteepToLevel, 1, request.Top, lh, levelling);
                if (view.Plans.Count > 0)
                {
                    terrain = view;
                }
            }

            plan.BaseAltitude = terrain.AltitudeAt(request.Base.x, request.Base.y);
            plan.TopAltitude = terrain.AltitudeAt(request.Top.x, request.Top.y);
            var rise = plan.TopAltitude - plan.BaseAltitude;
            plan.Length = math.sqrt(lh * lh + rise * rise);

            // The up-track profile: ground under the up cable every 2 m (x = +gauge/2).
            var track = TrackProfile(frame, terrain, type.Gauge * 0.5f);

            if (rise < MinRise)
            {
                plan.Issues.Add(new TowLineIssue(TowLineIssueKind.NotUphill, request.Top, lh, rise, MinRise));
            }

            if (plan.Length < type.MinLength - LengthTolerance)
            {
                plan.Issues.Add(new TowLineIssue(TowLineIssueKind.TooShort, request.Top, lh, plan.Length, type.MinLength));
            }
            else if (plan.Length > type.MaxLength + LengthTolerance)
            {
                plan.Issues.Add(new TowLineIssue(TowLineIssueKind.TooLong, request.Top, lh, plan.Length, type.MaxLength));
            }

            if (lh < 1f)
            {
                return Finish(plan);
            }

            CheckTrack(plan, track, frame, type);
            LayPoles(plan, track, terrain, type);

            CheckObstacles(plan, terrain, lifts);
            return Finish(plan);
        }

        /// <summary>The base station's levelling area used when it stands on its own: a square covering every heading.</summary>
        public static OrientedRect BaseCheckSquare(float2 basePosition) => new OrientedRect(basePosition, new float2(0f, 1f), BaseCheckRadius, BaseCheckRadius);

        /// <summary>
        /// The base station on its own (spec "Base station on its own"): on the map, station ground, obstacles and
        /// other lifts within a 6 m circle that covers every direction it could face.
        /// </summary>
        public static List<TowLineIssue> CheckBase(float2 basePosition, ITowTerrain terrain, ILiftOccupancy lifts = null) =>
            CheckBase(basePosition, terrain, lifts, null, out _);

        /// <summary>
        /// The base station on its own, levelling its ground when it is too steep: the levelling covers the square around
        /// the 6 m circle (every heading), so its limits and conflicts hold whichever way the line goes.
        /// <paramref name="levellingPlan"/> is the planned levelling (null when the ground passes); when it is refused
        /// the issues say why.
        /// </summary>
        public static List<TowLineIssue> CheckBase(float2 basePosition, ITowTerrain terrain, ILiftOccupancy lifts, LevellingSite levelling,
            out StationLevellingPlan levellingPlan)
        {
            lifts ??= NoLifts.Instance;
            levelling ??= new LevellingSite { Lifts = lifts };
            levellingPlan = null;
            var issues = new List<TowLineIssue>();
            var r = BaseCheckRadius;
            var size = terrain.Size;
            if (basePosition.x - r < 0f || basePosition.y - r < 0f || basePosition.x + r > size.x || basePosition.y + r > size.y)
            {
                issues.Add(new TowLineIssue(TowLineIssueKind.OutsideMap, basePosition, 0f));
                return issues;
            }

            var samples = new List<float3>();
            var steepest = 0f;
            for (var z = -r; z <= r + 1e-3f; z += SampleStep)
            {
                for (var x = -r; x <= r + 1e-3f; x += SampleStep)
                {
                    if (x * x + z * z > r * r + 1e-3f)
                    {
                        continue;
                    }

                    var p = basePosition + new float2(x, z);
                    samples.Add(new float3(x, terrain.AltitudeAt(p.x, p.y), z));
                    steepest = math.max(steepest, terrain.SteepnessAt(p.x, p.y, terrain.Spacing));
                }
            }

            if (steepest > StationMaxSteepnessDeg || Unevenness(samples) > StationMaxHeightRange)
            {
                var view = new LevelledTowTerrain(terrain);
                var level = view.Plan(BaseCheckSquare(basePosition), ApronSides.None, levelling.Limits);
                levellingPlan = level;
                var refused = StationLevellingCheck.Issues(level, terrain, levelling);
                if (refused.Count > 0)
                {
                    AddLevellingIssue(issues, refused[0], TowLineIssueKind.BaseTooSteepToLevel, 0, basePosition, 0f, level.DeepestChange, levelling.Limits.MaxDepth);
                }
            }

            var found = new List<TowObstacle>();
            terrain.QueryObstacles(basePosition - r, basePosition + r, found);
            AddObstacleIssues(issues, found, o => math.distance(o.Position, basePosition) <= r + o.Radius, _ => 0f);
            if (terrain.RoadWithin(basePosition, r))
            {
                issues.Add(new TowLineIssue(TowLineIssueKind.Road, basePosition, 0f));
            }

            foreach (var rect in lifts.Occupied)
            {
                if (rect.Overlaps(basePosition, r))
                {
                    issues.Add(new TowLineIssue(TowLineIssueKind.OtherLift, basePosition, 0f));
                    break;
                }
            }

            issues.Sort(Compare);
            return issues;
        }

        private static void AddLevellingIssue(List<TowLineIssue> issues, LevellingIssue reason, TowLineIssueKind tooSteep, int station, float2 at, float along,
            float deepest, float maxDepth)
        {
            issues.Add(reason == LevellingIssue.TooSteepToLevel
                ? new TowLineIssue(tooSteep, at, along, deepest, maxDepth)
                : new TowLineIssue(TowLineIssueKind.Levelling, at, along, (float)reason, station));
        }

        /// <summary>
        /// Checks a station's ground on <paramref name="view"/>; when it fails, plans a levelling of the footprint plus
        /// its apron on the view and adds it, or reports why it is refused.
        /// </summary>
        private static void LevelStation(TowLinePlan plan, LevelledTowTerrain view, in OrientedRect footprint, ApronSides sides,
            TowLineIssueKind tooSteep, int station, float2 at, float along, LevellingSite site)
        {
            if (StationGroundOk(footprint, view, out _))
            {
                return;
            }

            var level = view.Plan(footprint, sides, site.Limits);
            var refused = StationLevellingCheck.Issues(level, view.Base, site);
            if (refused.Count > 0)
            {
                AddLevellingIssue(plan.Issues, refused[0], tooSteep, station, at, along, level.DeepestChange, site.Limits.MaxDepth);
                plan.RefusedLevellings.Add(level);
                return;
            }

            view.Add(level);
            plan.Levellings.Add(level);
        }

        // --- steps ---------------------------------------------------------------------------------------------

        private static bool Inside(in OrientedRect rect, ITowTerrain terrain)
        {
            for (var i = 0; i < 4; i++)
            {
                var c = rect.Corner(i);
                if (c.x < 0f || c.y < 0f || c.x > terrain.Size.x || c.y > terrain.Size.y)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Distances (0, 2, 4, …, L) along the line and the ground under the up cable there.</summary>
        private static (float[] D, float[] Ground) TrackProfile(in LineFrame frame, ITowTerrain terrain, float x)
        {
            var lh = frame.HorizontalLength;
            var count = (int)math.ceil(lh / SampleStep) + 1;
            var d = new float[count];
            var g = new float[count];
            for (var i = 0; i < count; i++)
            {
                d[i] = math.min(i * SampleStep, lh);
                var p = frame.ToMap(new float2(x, d[i]));
                g[i] = terrain.AltitudeAt(p.x, p.y);
            }

            return (d, g);
        }

        private static void CheckTrack(TowLinePlan plan, (float[] D, float[] Ground) track, in LineFrame frame, in TowLiftType type)
        {
            var steepest = float.MinValue;
            var steepAt = 0f;
            var lowest = float.MaxValue;
            var lowAt = 0f;
            var step = (int)math.round(GradientWindow / SampleStep);
            var n = track.D.Length;
            for (var i = 0; i < n - 1; i++)
            {
                var j = math.min(i + step, n - 1);
                var run = track.D[j] - track.D[i];
                if (run < GradientWindow * 0.5f && i > 0)
                {
                    break;
                }

                var angle = math.degrees(math.atan2(track.Ground[j] - track.Ground[i], math.max(run, 1e-3f)));
                var mid = (track.D[i] + track.D[j]) * 0.5f;
                if (angle > steepest)
                {
                    steepest = angle;
                    steepAt = mid;
                }

                if (angle < lowest)
                {
                    lowest = angle;
                    lowAt = mid;
                }
            }

            plan.SteepestGradientDeg = steepest == float.MinValue ? 0f : steepest;
            if (steepest > type.MaxGradientDeg)
            {
                plan.Issues.Add(new TowLineIssue(TowLineIssueKind.TooSteep, frame.ToMap(new float2(0f, steepAt)), steepAt, steepest, type.MaxGradientDeg));
            }

            if (lowest < -MaxDownhillDeg)
            {
                plan.Issues.Add(new TowLineIssue(TowLineIssueKind.Downhill, frame.ToMap(new float2(0f, lowAt)), lowAt, -lowest, MaxDownhillDeg));
            }
        }

        /// <summary>Whether a station footprint's ground passes: steepness and bumps around the best-fit plane.</summary>
        public static bool StationGroundOk(in OrientedRect footprint, ITowTerrain terrain, out float steepest)
        {
            var samples = new List<float3>();
            steepest = 0f;
            for (var z = -footprint.HalfLength; z <= footprint.HalfLength + 1e-3f; z += SampleStep)
            {
                for (var x = -footprint.HalfWidth; x <= footprint.HalfWidth + 1e-3f; x += SampleStep)
                {
                    var p = footprint.Centre + footprint.AxisX * x + footprint.AxisZ * z;
                    samples.Add(new float3(x, terrain.AltitudeAt(p.x, p.y), z));
                    steepest = math.max(steepest, terrain.SteepnessAt(p.x, p.y, terrain.Spacing));
                }
            }

            return steepest <= StationMaxSteepnessDeg && Unevenness(samples) <= StationMaxHeightRange;
        }

        /// <summary>Spread (max − min) of the samples around their least-squares plane a + b·x + c·z (y is the altitude).</summary>
        public static float Unevenness(List<float3> samples)
        {
            if (samples.Count < 3)
            {
                return 0f;
            }

            double n = samples.Count, sx = 0, sz = 0, sy = 0, sxx = 0, szz = 0, sxz = 0, sxy = 0, szy = 0;
            foreach (var s in samples)
            {
                sx += s.x;
                sz += s.z;
                sy += s.y;
                sxx += s.x * s.x;
                szz += s.z * s.z;
                sxz += s.x * s.z;
                sxy += s.x * s.y;
                szy += s.z * s.y;
            }

            // Centre the coordinates, then solve the 2×2 system for the slopes.
            var mx = sx / n;
            var mz = sz / n;
            var my = sy / n;
            var cxx = sxx - n * mx * mx;
            var czz = szz - n * mz * mz;
            var cxz = sxz - n * mx * mz;
            var cxy = sxy - n * mx * my;
            var czy = szy - n * mz * my;
            var det = cxx * czz - cxz * cxz;
            double b = 0, c = 0;
            if (System.Math.Abs(det) > 1e-9)
            {
                b = (cxy * czz - czy * cxz) / det;
                c = (czy * cxx - cxy * cxz) / det;
            }

            var lo = double.MaxValue;
            var hi = double.MinValue;
            foreach (var s in samples)
            {
                var r = s.y - (my + b * (s.x - mx) + c * (s.z - mz));
                lo = System.Math.Min(lo, r);
                hi = System.Math.Max(hi, r);
            }

            return (float)(hi - lo);
        }

        private readonly struct Span
        {
            public Span(float da, float db, float[] t, float[] ground)
            {
                Da = da;
                Db = db;
                T = t;
                Ground = ground;
            }

            public float Da { get; }
            public float Db { get; }
            public float Length => Db - Da;
            public float[] T { get; }
            public float[] Ground { get; }
        }

        /// <summary>Lexicographic cost: violation first, then the distance from the 6 m target.</summary>
        private readonly struct Cost : IComparable<Cost>
        {
            public static readonly Cost Infinite = new Cost(double.PositiveInfinity, double.PositiveInfinity);

            public Cost(double violation, double deviation)
            {
                Violation = violation;
                Deviation = deviation;
            }

            public readonly double Violation;
            public readonly double Deviation;

            public static Cost operator +(Cost a, Cost b) => new Cost(a.Violation + b.Violation, a.Deviation + b.Deviation);

            public int CompareTo(Cost other) =>
                Violation < other.Violation ? -1 : Violation > other.Violation ? 1 : Deviation < other.Deviation ? -1 : Deviation > other.Deviation ? 1 : 0;
        }

        private static float HeightOf(int option) => MinPoleHeight + option * PoleHeightStep;

        private static int OptionOf(float height) => (int)math.round((height - MinPoleHeight) / PoleHeightStep);

        /// <summary>Both halves of span <paramref name="k"/> would be at least 15 m long, measured along the ground.</summary>
        private static bool CanSplit(List<float> supports, List<float> ground, int k)
        {
            var length = math.length(new float2(supports[k + 1] - supports[k], ground[k + 1] - ground[k]));
            return length >= 2f * MinSplitSpan - 0.05f;
        }

        /// <summary>Spans, pole heights by dynamic programming over (previous, current) height pairs, and splits.</summary>
        private static void LayPoles(TowLinePlan plan, (float[] D, float[] Ground) track, ITowTerrain terrain, in TowLiftType type)
        {
            var frame = plan.Frame;
            var lh = frame.HorizontalLength;
            var spans = math.max(1, (int)math.round(plan.Length / type.NominalPoleSpacing));
            var supports = new List<float>(spans + 1);
            for (var i = 0; i <= spans; i++)
            {
                supports.Add(lh * i / spans);
            }

            var halfGauge = type.Gauge * 0.5f;
            var ground = new List<float>(supports.Count + MaxInserts);
            for (var i = 0; i < supports.Count; i++)
            {
                var p = frame.ToMap(new float2(0f, supports[i]));
                ground.Add(i == 0 ? plan.BaseAltitude : i == supports.Count - 1 ? plan.TopAltitude : terrain.AltitudeAt(p.x, p.y));
            }

            // Span tables are kept across splits; a split only recomputes the two new halves.
            var spanCost = new List<SpanTable>(supports.Count + MaxInserts);
            for (var k = 0; k < supports.Count - 1; k++)
            {
                spanCost.Add(SpanCosts(MakeSpan(frame, terrain, supports[k], supports[k + 1], halfGauge), ground[k], ground[k + 1], k == 0, k == supports.Count - 2));
            }

            float[] heights;
            Cost total;
            void Split(int k)
            {
                var da = supports[k];
                var db = supports[k + 1];
                var dm = (da + db) * 0.5f;
                var pm = frame.ToMap(new float2(0f, dm));
                var gm = terrain.AltitudeAt(pm.x, pm.y);
                var last = k == spanCost.Count - 1;
                supports.Insert(k + 1, dm);
                ground.Insert(k + 1, gm);
                spanCost[k] = SpanCosts(MakeSpan(frame, terrain, da, dm, halfGauge), ground[k], gm, k == 0, false);
                spanCost.Insert(k + 1, SpanCosts(MakeSpan(frame, terrain, dm, db, halfGauge), gm, ground[k + 2], false, last));
            }

            var inserts = 0;
            while (true)
            {
                // A span no height pair can serve: split it straight away, no need to solve the heights first.
                var failing = spanCost.FindIndex(s => !s.AnyFeasible);
                if (failing >= 0 && inserts < MaxInserts && CanSplit(supports, ground, failing))
                {
                    Split(failing);
                    inserts++;
                    continue;
                }

                heights = Viterbi(supports, spanCost, out total);
                if (failing >= 0 || total.Violation <= 1e-9 || inserts >= MaxInserts)
                {
                    break;
                }

                // Every span works on its own, but not together: split the long-enough spans that break the
                // clearance under the best heights found, worst first, within the insert budget.
                var violating = new List<(double Violation, int Span)>();
                for (var k = 0; k < supports.Count - 1; k++)
                {
                    var v = spanCost[k].Costs[OptionOf(heights[k]) * PoleHeightCount + OptionOf(heights[k + 1])].Violation;
                    if (v > 0 && CanSplit(supports, ground, k))
                    {
                        violating.Add((v, k));
                    }
                }

                if (violating.Count == 0)
                {
                    break;
                }

                violating.Sort((x, y) => x.Violation != y.Violation ? y.Violation.CompareTo(x.Violation) : x.Span.CompareTo(y.Span));
                var take = math.min(violating.Count, MaxInserts - inserts);
                var chosen = new List<int>(take);
                for (var i = 0; i < take; i++)
                {
                    chosen.Add(violating[i].Span);
                }

                // Split from the far end so the earlier indices stay valid.
                chosen.Sort();
                for (var i = chosen.Count - 1; i >= 0; i--)
                {
                    Split(chosen[i]);
                }

                inserts += chosen.Count;
            }


            var poles = new TowPole[supports.Count - 2];
            for (var i = 1; i < supports.Count - 1; i++)
            {
                poles[i - 1] = new TowPole(supports[i], frame.ToMap(new float2(0f, supports[i])), ground[i], heights[i]);
            }

            plan.Poles = poles;

            // Clearance over the whole up-track, the worst sample, and the loop length.
            var minClear = float.MaxValue;
            var maxClear = float.MinValue;
            var worst = 0f;
            var worstAt = 0f;
            var worstValue = 0f;
            var worstLimit = 0f;
            var cableSupports = plan.Supports();
            var from = 0;
            for (var i = 1; i < track.D.Length - 1; i++)
            {
                var c = TowLinePlan.CableAltitudeAt(cableSupports, track.D[i], ref from) - track.Ground[i];
                minClear = math.min(minClear, c);
                maxClear = math.max(maxClear, c);
                var v = math.max(MinClearance - c, c - MaxClearance);
                if (v > worst)
                {
                    worst = v;
                    worstAt = track.D[i];
                    worstValue = c;
                    worstLimit = c < MinClearance ? MinClearance : MaxClearance;
                }
            }

            plan.MinClearance = minClear == float.MaxValue ? StationCableHeight : minClear;
            plan.MaxClearance = maxClear == float.MinValue ? StationCableHeight : maxClear;

            if (total.Violation > 1e-9)
            {
                if (worst <= 0f)
                {
                    // Only the bend limit failed: mark the pole with the sharpest bend.
                    var sharpest = SharpestBend(plan);
                    worstAt = sharpest.Distance;
                    worstValue = sharpest.Degrees;
                    worstLimit = MaxBendDeg;
                }

                plan.Issues.Add(new TowLineIssue(TowLineIssueKind.CableClearance, frame.ToMap(new float2(halfGauge, worstAt)), worstAt, worstValue, worstLimit));
            }

            var supportsWithCable = plan.Supports();
            var loop = math.PI * type.Gauge;
            for (var i = 0; i < supportsWithCable.Length - 1; i++)
            {
                loop += 2f * SpanArcLength(supportsWithCable[i].Distance, supportsWithCable[i].Cable, supportsWithCable[i + 1].Distance, supportsWithCable[i + 1].Cable);
            }

            plan.LoopLength = loop;
        }

        /// <summary>Arc length of one span's cable (chord plus parabolic sag), by 8 straight pieces.</summary>
        public static float SpanArcLength(float da, float ca, float db, float cb)
        {
            var span = db - da;
            var length = 0f;
            var prev = new float2(0f, ca);
            for (var i = 1; i <= 8; i++)
            {
                var t = i / 8f;
                var next = new float2(span * t, ca + (cb - ca) * t - SagFraction * 4f * span * t * (1f - t));
                length += math.distance(prev, next);
                prev = next;
            }

            return length;
        }

        private static Span MakeSpan(in LineFrame frame, ITowTerrain terrain, float da, float db, float x)
        {
            var length = db - da;
            var count = math.max(2, (int)math.ceil(length / SampleStep));
            var t = new float[count - 1];
            var g = new float[count - 1];
            for (var i = 1; i < count; i++)
            {
                t[i - 1] = (float)i / count;
                var p = frame.ToMap(new float2(x, da + length * t[i - 1]));
                g[i - 1] = terrain.AltitudeAt(p.x, p.y);
            }

            return new Span(da, db, t, g);
        }

        /// <summary>Cost of every height pair over one span; stations only take the 4.5 m option (index 0).</summary>
        private sealed class SpanTable
        {
            public Cost[] Costs = new Cost[PoleHeightCount * PoleHeightCount];

            /// <summary>Cable angle (degrees) leaving the near support and arriving at the far one, per height pair.</summary>
            public float[] StartDeg = new float[PoleHeightCount * PoleHeightCount];

            public float[] EndDeg = new float[PoleHeightCount * PoleHeightCount];

            public bool AnyFeasible;
        }

        private static SpanTable SpanCosts(in Span span, float groundA, float groundB, bool aIsStation, bool bIsStation)
        {
            var na = aIsStation ? 1 : PoleHeightCount;
            var nb = bIsStation ? 1 : PoleHeightCount;
            var table = new SpanTable();
            var costs = table.Costs;
            var anyFeasible = false;
            var sag = SagFraction * 4f * span.Length;
            var run = math.max(span.Length, 1e-3f);

            // The cable angles depend only on the height difference j − i, so 2 × 23 arc tangents cover all pairs.
            var offset = PoleHeightCount - 1;
            var startByDiff = new float[2 * PoleHeightCount - 1];
            var endByDiff = new float[2 * PoleHeightCount - 1];
            for (var diff = -offset; diff <= offset; diff++)
            {
                var slope = (groundB - groundA + diff * PoleHeightStep) / run;
                startByDiff[diff + offset] = math.degrees(math.atan(slope - SagFraction * 4f));
                endByDiff[diff + offset] = math.degrees(math.atan(slope + SagFraction * 4f));
            }

            for (var i = 0; i < na; i++)
            {
                for (var j = 0; j < nb; j++)
                {
                    table.StartDeg[i * PoleHeightCount + j] = startByDiff[j - i + offset];
                    table.EndDeg[i * PoleHeightCount + j] = endByDiff[j - i + offset];
                }
            }
            // Clearance at sample s for pole heights (ha, hb = ha + Δ): c = ha + w, with w = Δ·t + r and r the
            // ground chord minus sag minus the ground. For each of the 23 height differences Δ the w are sorted
            // once with prefix sums of w and w², which give every pair's squared band violation and squared
            // deviation from the 6 m target in closed form.
            var count = span.T.Length;
            var r = new double[count];
            for (var s = 0; s < count; s++)
            {
                var t = span.T[s];
                var u = 1f - t;
                r[s] = groundA * u + groundB * t - sag * t * u - span.Ground[s];
            }

            for (var i = 0; i < PoleHeightCount * PoleHeightCount; i++)
            {
                costs[i] = Cost.Infinite;
            }

            var w = new double[count];
            var order = new int[count];
            for (var s = 0; s < count; s++)
            {
                order[s] = s;
            }

            var sumW = new double[count + 1];
            var sumW2 = new double[count + 1];
            for (var diff = -offset; diff <= offset; diff++)
            {
                var iFrom = math.max(0, -diff);
                var iTo = math.min(na, nb - diff);
                if (iFrom >= iTo)
                {
                    continue;
                }

                var delta = diff * (double)PoleHeightStep;
                // Insertion sort that starts from the previous difference's order, which is nearly right.
                for (var s = 0; s < count; s++)
                {
                    var index = order[s];
                    var value = delta * span.T[index] + r[index];
                    var at = s;
                    while (at > 0 && w[at - 1] > value)
                    {
                        w[at] = w[at - 1];
                        order[at] = order[at - 1];
                        at--;
                    }

                    w[at] = value;
                    order[at] = index;
                }
                for (var s = 0; s < count; s++)
                {
                    sumW[s + 1] = sumW[s] + w[s];
                    sumW2[s + 1] = sumW2[s] + w[s] * w[s];
                }

                for (var i = iFrom; i < iTo; i++)
                {
                    double ha = HeightOf(i);

                    // Samples below the band: w < 3.5 − ha; above it: w > 8 − ha.
                    var low = MinClearance - ha;
                    var nLow = 0;
                    while (nLow < count && w[nLow] < low)
                    {
                        nLow++;
                    }

                    var high = MaxClearance - ha;
                    var nHigh = count;
                    while (nHigh > nLow && w[nHigh - 1] > high)
                    {
                        nHigh--;
                    }

                    double violation = 0;
                    if (nLow > 0)
                    {
                        violation += nLow * low * low - 2.0 * low * sumW[nLow] + sumW2[nLow];
                    }

                    if (nHigh < count)
                    {
                        var above = count - nHigh;
                        violation += sumW2[count] - sumW2[nHigh] - 2.0 * high * (sumW[count] - sumW[nHigh]) + above * high * high;
                    }

                    if (nLow == 0 && nHigh == count)
                    {
                        violation = 0;
                    }
                    else if (violation <= 0)
                    {
                        violation = 1e-12; // rounding: a sample is outside, so the pair is not feasible
                    }

                    var e = ha - TargetClearance;
                    var deviation = count * e * e + 2.0 * e * sumW[count] + sumW2[count];
                    costs[i * PoleHeightCount + i + diff] = new Cost(violation, math.max(0.0, deviation));
                    anyFeasible |= violation <= 0;
                }
            }

            table.AnyFeasible = anyFeasible;
            return table;
        }

        private static float BendDeg(float da, float ca, float db, float cb, float dc, float cc)
        {
            var slopeIn = (cb - ca) / math.max(db - da, 1e-3f) + SagFraction * 4f;
            var slopeOut = (cc - cb) / math.max(dc - db, 1e-3f) - SagFraction * 4f;
            return math.degrees(math.abs(math.atan(slopeIn) - math.atan(slopeOut)));
        }

        private static float[] Viterbi(List<float> d, List<SpanTable> spanCost, out Cost total)
        {
            var n = d.Count; // supports
            const int h = PoleHeightCount;
            const int hh = h * h;

            // State (a, b): height option a at support k − 1 and b at support k. The cost is kept as two plain
            // arrays (violation, then deviation, compared in that order) and back[k] holds the best a.
            var prevV = new double[hh];
            var prevD = new double[hh];
            var nextV = new double[hh];
            var nextD = new double[hh];
            var back = new int[n][];
            for (var s = 0; s < hh; s++)
            {
                var a = s / h;
                var first = spanCost[0].Costs[s % h];
                prevV[s] = a == 0 ? first.Violation : double.PositiveInfinity;
                prevD[s] = a == 0 ? first.Deviation : double.PositiveInfinity;
            }

            var order = new int[h];
            for (var k = 1; k < n - 1; k++)
            {
                var incoming = spanCost[k - 1];
                var outgoing = spanCost[k];
                var nextBack = back[k + 1] = new int[hh];
                for (var s = 0; s < hh; s++)
                {
                    nextV[s] = double.PositiveInfinity;
                    nextD[s] = double.PositiveInfinity;
                }

                for (var b = 0; b < h; b++)
                {
                    // Predecessors in order of cost (ties by index). The cheapest one is the best choice for every
                    // next height it does not bend the cable too much for; elsewhere the search walks up the order
                    // and stops once a predecessor's cost alone cannot beat the best found (the bend penalty is
                    // never negative).
                    var count = 0;
                    for (var a = 0; a < h; a++)
                    {
                        var v = prevV[a * h + b];
                        if (double.IsPositiveInfinity(v))
                        {
                            continue;
                        }

                        var dev = prevD[a * h + b];
                        var at = count++;
                        while (at > 0)
                        {
                            var o = order[at - 1] * h + b;
                            if (v < prevV[o] || (v == prevV[o] && dev < prevD[o]))
                            {
                                order[at] = order[at - 1];
                                at--;
                            }
                            else
                            {
                                break;
                            }
                        }

                        order[at] = a;
                    }

                    if (count == 0)
                    {
                        continue;
                    }

                    var bestPrev = order[0];
                    for (var c = 0; c < h; c++)
                    {
                        var span = outgoing.Costs[b * h + c];
                        if (double.IsPositiveInfinity(span.Violation))
                        {
                            continue;
                        }

                        var target = b * h + c;
                        var start = outgoing.StartDeg[target];
                        if (math.abs(incoming.EndDeg[bestPrev * h + b] - start) <= MaxBendDeg)
                        {
                            nextV[target] = prevV[bestPrev * h + b] + span.Violation;
                            nextD[target] = prevD[bestPrev * h + b] + span.Deviation;
                            nextBack[target] = bestPrev;
                            continue;
                        }

                        var bestV = double.PositiveInfinity;
                        var bestD = double.PositiveInfinity;
                        var bestFrom = bestPrev;
                        for (var o = 0; o < count; o++)
                        {
                            var a = order[o];
                            var baseV = prevV[a * h + b] + span.Violation;
                            var baseD = prevD[a * h + b] + span.Deviation;
                            if (baseV > bestV || (baseV == bestV && baseD >= bestD))
                            {
                                break;
                            }

                            var bend = math.abs(incoming.EndDeg[a * h + b] - start);
                            var excess = bend > MaxBendDeg ? (bend - MaxBendDeg) * BendWeight : 0f;
                            var candV = baseV + excess * excess;
                            if (candV < bestV || (candV == bestV && baseD < bestD))
                            {
                                bestV = candV;
                                bestD = baseD;
                                bestFrom = a;
                            }
                        }

                        nextV[target] = bestV;
                        nextD[target] = bestD;
                        nextBack[target] = bestFrom;
                    }
                }

                (prevV, nextV) = (nextV, prevV);
                (prevD, nextD) = (nextD, prevD);
            }

            // The top station has option 0 only.
            var bestA = 0;
            total = Cost.Infinite;
            for (var a = 0; a < h; a++)
            {
                var candidate = new Cost(prevV[a * h], prevD[a * h]);
                if (candidate.CompareTo(total) < 0)
                {
                    total = candidate;
                    bestA = a;
                }
            }

            var options = new int[n];
            options[n - 1] = 0;
            options[n - 2] = bestA;
            for (var k = n - 1; k >= 2; k--)
            {
                options[k - 2] = back[k][options[k - 1] * h + options[k]];
            }

            var heights = new float[n];
            for (var k = 0; k < n; k++)
            {
                heights[k] = k == 0 || k == n - 1 ? StationCableHeight : HeightOf(options[k]);
            }

            return heights;
        }


        private static (float Distance, float Degrees) SharpestBend(TowLinePlan plan)
        {
            var s = plan.Supports();
            var best = (0f, 0f);
            for (var i = 1; i < s.Length - 1; i++)
            {
                var bend = BendDeg(s[i - 1].Distance, s[i - 1].Cable, s[i].Distance, s[i].Cable, s[i + 1].Distance, s[i + 1].Cable);
                if (bend > best.Item2)
                {
                    best = (s[i].Distance, bend);
                }
            }

            return best;
        }

        /// <summary>The largest bend of the cable over any pole of a plan (degrees).</summary>
        public static float MaxBend(TowLinePlan plan) => SharpestBend(plan).Degrees;

        private static void CheckObstacles(TowLinePlan plan, ITowTerrain terrain, ILiftOccupancy lifts)
        {
            var rects = plan.Occupied;
            var found = new List<TowObstacle>();
            foreach (var rect in rects)
            {
                // Query in pieces along the rectangle: the bounding box of a whole diagonal corridor would cover
                // a large part of the map's forest.
                var pieces = math.max(1, (int)math.ceil(rect.HalfLength * 2f / ObstacleQueryPiece));
                var pieceHalf = rect.HalfLength / pieces;
                for (var i = 0; i < pieces; i++)
                {
                    var centre = rect.Centre + rect.AxisZ * (-rect.HalfLength + pieceHalf * (2 * i + 1));
                    var piece = new OrientedRect(centre, rect.AxisZ, pieceHalf, rect.HalfWidth);
                    var (min, max) = piece.Bounds();
                    terrain.QueryObstacles(min, max, found);
                }
            }

            var frame = plan.Frame;
            var trees = new SortedSet<int>();
            var seen = new HashSet<(TowObstacleKind, int)>();
            var blocking = new List<TowObstacle>();
            foreach (var o in found)
            {
                if (!seen.Add((o.Kind, o.Index)))
                {
                    continue;
                }

                var inside = false;
                foreach (var rect in rects)
                {
                    if (o.Kind == TowObstacleKind.Tree ? rect.Contains(o.Position) : rect.Overlaps(o.Position, o.Radius))
                    {
                        inside = true;
                        break;
                    }
                }

                if (!inside)
                {
                    continue;
                }

                if (o.Kind == TowObstacleKind.Tree)
                {
                    trees.Add(o.Index);
                }
                else
                {
                    blocking.Add(o);
                }
            }

            AddObstacleIssues(plan.Issues, blocking, _ => true, o => frame.ToLocal(o.Position).y);

            // The road: sample every rectangle on a 2 m grid.
            var roadHit = RoadHit(rects, terrain);
            if (roadHit.HasValue)
            {
                plan.Issues.Add(new TowLineIssue(TowLineIssueKind.Road, roadHit.Value, frame.ToLocal(roadHit.Value).y));
            }

            foreach (var other in lifts.Occupied)
            {
                foreach (var rect in rects)
                {
                    if (rect.Overlaps(other))
                    {
                        plan.Issues.Add(new TowLineIssue(TowLineIssueKind.OtherLift, other.Centre, frame.ToLocal(other.Centre).y));
                        goto nextLift;
                    }
                }

                nextLift: ;
            }

            plan.ClearedTrees = new int[trees.Count];
            trees.CopyTo(plan.ClearedTrees);
        }

        private static float2? RoadHit(OrientedRect[] rects, ITowTerrain terrain)
        {
            const float coarse = 8f;
            foreach (var rect in rects)
            {
                var nz = (int)math.ceil(rect.HalfLength * 2f / SampleStep);
                var nx = (int)math.ceil(rect.HalfWidth * 2f / SampleStep);
                var radius = SampleStep * 0.75f;
                var coarseRadius = math.length(new float2(rect.HalfWidth, coarse * 0.5f)) + radius;
                var piece = -1;
                var near = false;
                for (var iz = 0; iz <= nz; iz++)
                {
                    // A coarse pass along the centre line first: skip each 8 m piece the road is nowhere near.
                    var z = -rect.HalfLength + iz * rect.HalfLength * 2f / math.max(nz, 1);
                    var index = (int)math.floor((z + rect.HalfLength) / coarse);
                    if (index != piece)
                    {
                        piece = index;
                        var pieceCentre = -rect.HalfLength + (index + 0.5f) * coarse;
                        near = terrain.RoadWithin(rect.Centre + rect.AxisZ * pieceCentre, coarseRadius);
                    }

                    if (!near)
                    {
                        continue;
                    }

                    for (var ix = 0; ix <= nx; ix++)
                    {
                        var local = new float2(-rect.HalfWidth + ix * rect.HalfWidth * 2f / math.max(nx, 1),
                            -rect.HalfLength + iz * rect.HalfLength * 2f / math.max(nz, 1));
                        var p = rect.Centre + rect.AxisX * local.x + rect.AxisZ * local.y;
                        if (terrain.RoadWithin(p, radius))
                        {
                            return p;
                        }
                    }
                }
            }

            return null;
        }

        private static void AddObstacleIssues(List<TowLineIssue> issues, List<TowObstacle> obstacles, Func<TowObstacle, bool> blocks, Func<TowObstacle, float> along)
        {
            foreach (var o in obstacles)
            {
                if (o.Kind == TowObstacleKind.Tree || !blocks(o))
                {
                    continue;
                }

                var kind = o.Kind == TowObstacleKind.Shack ? TowLineIssueKind.Shack : TowLineIssueKind.Rocks;
                issues.Add(new TowLineIssue(kind, o.Position, along(o)));
            }
        }

        private static TowLinePlan Finish(TowLinePlan plan)
        {
            plan.Issues.Sort(Compare);
            return plan;
        }

        private static int Compare(TowLineIssue a, TowLineIssue b)
        {
            var k = a.Kind.CompareTo(b.Kind);
            return k != 0 ? k : a.DistanceAlong.CompareTo(b.DistanceAlong);
        }
    }
}
