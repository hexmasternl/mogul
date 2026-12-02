using System;
using System.Collections.Generic;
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
        public static TowLinePlan Solve(in TowLineRequest request, ITowTerrain terrain, ILiftOccupancy lifts = null)
        {
            lifts ??= NoLifts.Instance;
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
            CheckStationGround(plan, plan.BaseFootprint, TowLineIssueKind.BaseGround, request.Base, 0f, terrain);
            CheckStationGround(plan, plan.TopFootprint, TowLineIssueKind.TopGround, request.Top, lh, terrain);

            LayPoles(plan, track, terrain, type);

            CheckObstacles(plan, terrain, lifts);
            return Finish(plan);
        }

        /// <summary>
        /// The base station on its own (spec "Base station on its own"): on the map, station ground, obstacles and
        /// other lifts within a 6 m circle that covers every direction it could face.
        /// </summary>
        public static List<TowLineIssue> CheckBase(float2 basePosition, ITowTerrain terrain, ILiftOccupancy lifts = null)
        {
            lifts ??= NoLifts.Instance;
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
                issues.Add(new TowLineIssue(TowLineIssueKind.BaseGround, basePosition, 0f, steepest, StationMaxSteepnessDeg));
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

        private static void CheckStationGround(TowLinePlan plan, in OrientedRect footprint, TowLineIssueKind kind, float2 at, float along, ITowTerrain terrain)
        {
            var samples = new List<float3>();
            var steepest = 0f;
            for (var z = -footprint.HalfLength; z <= footprint.HalfLength + 1e-3f; z += SampleStep)
            {
                for (var x = -footprint.HalfWidth; x <= footprint.HalfWidth + 1e-3f; x += SampleStep)
                {
                    var p = footprint.Centre + footprint.AxisX * x + footprint.AxisZ * z;
                    samples.Add(new float3(x, terrain.AltitudeAt(p.x, p.y), z));
                    steepest = math.max(steepest, terrain.SteepnessAt(p.x, p.y, terrain.Spacing));
                }
            }

            if (steepest > StationMaxSteepnessDeg || Unevenness(samples) > StationMaxHeightRange)
            {
                plan.Issues.Add(new TowLineIssue(kind, at, along, steepest, StationMaxSteepnessDeg));
            }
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

            public double Violation { get; }
            public double Deviation { get; }

            public static Cost operator +(Cost a, Cost b) => new Cost(a.Violation + b.Violation, a.Deviation + b.Deviation);

            public int CompareTo(Cost other)
            {
                var v = Violation.CompareTo(other.Violation);
                return v != 0 ? v : Deviation.CompareTo(other.Deviation);
            }
        }

        private static float HeightOf(int option) => MinPoleHeight + option * PoleHeightStep;

        private static int OptionOf(float height) => (int)math.round((height - MinPoleHeight) / PoleHeightStep);

        /// <summary>Both halves of span <paramref name="k"/> would be at least 15 m long, measured along the ground.</summary>
        private static bool CanSplit(List<float> supports, float[] ground, int k)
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
            float[] ground = null;
            Cost[][,] spanCost = null;
            float[] heights = null;
            Cost total = Cost.Infinite;
            for (var inserts = 0; ; inserts++)
            {
                ground = new float[supports.Count];
                for (var i = 0; i < supports.Count; i++)
                {
                    var p = frame.ToMap(new float2(0f, supports[i]));
                    ground[i] = i == 0 ? plan.BaseAltitude : i == supports.Count - 1 ? plan.TopAltitude : terrain.AltitudeAt(p.x, p.y);
                }

                spanCost = new Cost[supports.Count - 1][,];
                var failing = -1;
                for (var k = 0; k < supports.Count - 1; k++)
                {
                    var span = MakeSpan(frame, terrain, supports[k], supports[k + 1], halfGauge);
                    spanCost[k] = SpanCosts(span, ground[k], ground[k + 1], k == 0, k == supports.Count - 2, out var anyFeasible);
                    if (!anyFeasible && failing < 0)
                    {
                        failing = k;
                    }
                }

                heights = Viterbi(supports, ground, spanCost, out total);
                if (failing < 0 && total.Violation > 1e-9)
                {
                    // Every span works on its own, but not together: split the long-enough span that breaks the
                    // clearance most under the best heights found.
                    var worstViolation = 0.0;
                    for (var k = 0; k < supports.Count - 1; k++)
                    {
                        if (!CanSplit(supports, ground, k))
                        {
                            continue;
                        }

                        var v = spanCost[k][OptionOf(heights[k]), OptionOf(heights[k + 1])].Violation;
                        if (v > worstViolation)
                        {
                            worstViolation = v;
                            failing = k;
                        }
                    }
                }

                if (failing < 0 || inserts >= MaxInserts || !CanSplit(supports, ground, failing))
                {
                    break;
                }

                supports.Insert(failing + 1, (supports[failing] + supports[failing + 1]) * 0.5f);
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
            for (var i = 1; i < track.D.Length - 1; i++)
            {
                var c = plan.CableAltitudeAt(track.D[i]) - track.Ground[i];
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
        private static Cost[,] SpanCosts(in Span span, float groundA, float groundB, bool aIsStation, bool bIsStation, out bool anyFeasible)
        {
            var na = aIsStation ? 1 : PoleHeightCount;
            var nb = bIsStation ? 1 : PoleHeightCount;
            var costs = new Cost[PoleHeightCount, PoleHeightCount];
            anyFeasible = false;
            var sag = SagFraction * 4f * span.Length;
            for (var i = 0; i < PoleHeightCount; i++)
            {
                for (var j = 0; j < PoleHeightCount; j++)
                {
                    if (i >= na || j >= nb)
                    {
                        costs[i, j] = Cost.Infinite;
                        continue;
                    }

                    var ca = groundA + HeightOf(i);
                    var cb = groundB + HeightOf(j);
                    double violation = 0;
                    double deviation = 0;
                    for (var s = 0; s < span.T.Length; s++)
                    {
                        var t = span.T[s];
                        var c = ca + (cb - ca) * t - sag * t * (1f - t) - span.Ground[s];
                        var v = math.max(0f, math.max(MinClearance - c, c - MaxClearance));
                        violation += v * v;
                        deviation += (c - TargetClearance) * (c - TargetClearance);
                    }

                    costs[i, j] = new Cost(violation, deviation);
                    anyFeasible |= violation <= 0;
                }
            }

            return costs;
        }

        private static float BendDeg(float da, float ca, float db, float cb, float dc, float cc)
        {
            var slopeIn = (cb - ca) / math.max(db - da, 1e-3f) + SagFraction * 4f;
            var slopeOut = (cc - cb) / math.max(dc - db, 1e-3f) - SagFraction * 4f;
            return math.degrees(math.abs(math.atan(slopeIn) - math.atan(slopeOut)));
        }

        private static float[] Viterbi(List<float> d, float[] ground, Cost[][,] spanCost, out Cost total)
        {
            var n = d.Count; // supports
            const int h = PoleHeightCount;
            // dp[k][a, b]: best cost of supports 0..k with height option a at k-1 and b at k.
            var dp = new Cost[n][,];
            var back = new int[n][,];
            dp[1] = new Cost[h, h];
            back[1] = new int[h, h];
            for (var a = 0; a < h; a++)
            {
                for (var b = 0; b < h; b++)
                {
                    dp[1][a, b] = a == 0 ? spanCost[0][0, b] : Cost.Infinite;
                }
            }

            for (var k = 1; k < n - 1; k++)
            {
                dp[k + 1] = new Cost[h, h];
                back[k + 1] = new int[h, h];
                for (var b = 0; b < h; b++)
                {
                    for (var c = 0; c < h; c++)
                    {
                        dp[k + 1][b, c] = Cost.Infinite;
                    }
                }

                for (var a = 0; a < h; a++)
                {
                    for (var b = 0; b < h; b++)
                    {
                        var current = dp[k][a, b];
                        if (double.IsPositiveInfinity(current.Violation))
                        {
                            continue;
                        }

                        for (var c = 0; c < h; c++)
                        {
                            var span = spanCost[k][b, c];
                            if (double.IsPositiveInfinity(span.Violation))
                            {
                                continue;
                            }

                            var bend = BendDeg(d[k - 1], ground[k - 1] + HeightOf(a), d[k], ground[k] + HeightOf(b), d[k + 1], ground[k + 1] + HeightOf(c));
                            var excess = math.max(0f, bend - MaxBendDeg) * BendWeight;
                            var candidate = current + span + new Cost(excess * excess, 0);
                            if (candidate.CompareTo(dp[k + 1][b, c]) < 0)
                            {
                                dp[k + 1][b, c] = candidate;
                                back[k + 1][b, c] = a;
                            }
                        }
                    }
                }
            }

            // The top station has option 0 only.
            var bestA = 0;
            total = Cost.Infinite;
            for (var a = 0; a < h; a++)
            {
                if (dp[n - 1][a, 0].CompareTo(total) < 0)
                {
                    total = dp[n - 1][a, 0];
                    bestA = a;
                }
            }

            var options = new int[n];
            options[n - 1] = 0;
            options[n - 2] = bestA;
            for (var k = n - 1; k >= 2; k--)
            {
                options[k - 2] = back[k][options[k - 1], options[k]];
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
                var (min, max) = rect.Bounds();
                terrain.QueryObstacles(min, max, found);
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
            foreach (var rect in rects)
            {
                var nz = (int)math.ceil(rect.HalfLength * 2f / SampleStep);
                var nx = (int)math.ceil(rect.HalfWidth * 2f / SampleStep);
                var radius = SampleStep * 0.75f;
                for (var iz = 0; iz <= nz; iz++)
                {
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
