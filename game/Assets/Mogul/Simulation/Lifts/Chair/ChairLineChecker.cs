using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain.Editing;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Chair
{
    /// <summary>
    /// A checked chairlift line (chair-lift-build-tool): the stations, the towers with their chosen heights and heads,
    /// the figures, the ground it takes, the trees it clears and every problem with its place. The issues use the
    /// gondola's issue kinds (station 0 is the base station, 2 the end station); there are no sections.
    /// </summary>
    public sealed class ChairLinePlan
    {
        public ChairLinePlan(IChairLineSpec spec, float2 basePosition, float2 top)
        {
            Spec = spec;
            Base = basePosition;
            Top = top;
            Frame = new LineFrame(basePosition, top);
        }

        public IChairLineSpec Spec { get; }

        public float2 Base { get; }

        public float2 Top { get; }

        public LineFrame Frame { get; }

        public float HorizontalLength => Frame.HorizontalLength;

        public List<ChairTower> Towers { get; } = new List<ChairTower>();

        public float BaseCable { get; internal set; }

        public float TopCable { get; internal set; }

        /// <summary>Length between the bullwheels (m).</summary>
        public float Length { get; internal set; }

        public float Rise => TopCable - BaseCable;

        public float SteepestGradientDeg { get; internal set; }

        public float Capacity => Spec.NominalCapacity;

        /// <summary>Chairs on the loop at the nominal spacing.</summary>
        public int Chairs => Length <= 0f ? 0 : new CarrierRing(2.0 * Length + math.PI * Spec.Gauge, Spec.Spacing).Count;

        /// <summary>Ride time at full speed (s).</summary>
        public float RideTimeSeconds => Length / Spec.MaxSpeed;

        public OrientedRect[] Footprints { get; internal set; } = Array.Empty<OrientedRect>();

        public OrientedRect Corridor { get; internal set; }

        public int[] ClearedTrees { get; internal set; } = Array.Empty<int>();

        /// <summary>The supports the cable runs over: stations (and detachable terminal ends) and towers, in order.</summary>
        public (float Along, float Altitude)[] Supports { get; internal set; } = Array.Empty<(float, float)>();

        /// <summary>Where each support counts from for its span: a station's bullwheel, a tower itself.</summary>
        public float[] SupportCentres { get; internal set; } = Array.Empty<float>();

        public bool[] SupportIsStation { get; internal set; } = Array.Empty<bool>();

        public List<GondolaLineIssue> Issues { get; } = new List<GondolaLineIssue>();

        /// <summary>The station levellings the line needs, base first (lift-station-levelling); empty when both stations' ground passes.</summary>
        public List<StationLevellingPlan> Levellings { get; } = new List<StationLevellingPlan>();

        /// <summary>Levellings planned for a station but refused (their issue says why).</summary>
        public List<StationLevellingPlan> RefusedLevellings { get; } = new List<StationLevellingPlan>();

        public bool IsValid => Issues.Count == 0;

        /// <summary>The station footprints and the corridor other lifts must keep clear of once it is built.</summary>
        public OrientedRect[] Occupied
        {
            get
            {
                var all = new OrientedRect[Footprints.Length + 1];
                Footprints.CopyTo(all, 0);
                all[Footprints.Length] = Corridor;
                return all;
            }
        }

        /// <summary>The line record to build the cable path from.</summary>
        public CableLiftLine Line() => Spec.Line(Base, Top, Towers.ToArray());
    }

    /// <summary>
    /// Checks chairlift lines of either family and chooses their tower heights (chair-lift-build-tool, like the
    /// gondola's <see cref="GondolaLineChecker"/>): station spots, length, spans, steepest gradient, seat clearance,
    /// buildings, rocks, the road, trees, other lifts and the play area, with the limits of the type's
    /// <see cref="IChairLineSpec"/>; and "Fill in towers", which adds the fewest towers that fix the failing spans.
    /// </summary>
    public static class ChairLineChecker
    {
        /// <summary>The corridor kept clear of trees either side of the cables (m).</summary>
        public const float CorridorSide = 2f;

        /// <summary>A tower's foundation footprint, half size (m).</summary>
        public const float TowerHalf = 1.5f;

        public const float SampleStep = 4f;

        public const float LengthTolerance = 0.01f;

        /// <summary>The station hall of a station at <paramref name="along"/> facing up the line (+1) or down (−1).</summary>
        public static OrientedRect StationFootprint(IChairLineSpec spec, in LineFrame frame, float along, float facing)
        {
            var half = spec.Gauge * 0.5f + spec.HallSide;
            var a = along - facing * spec.HallBehind;
            var b = along + facing * spec.HallBeyond;
            return OrientedRect.FromFrame(frame, math.min(a, b), math.max(a, b), -half, half);
        }

        /// <summary>
        /// The ground a chairlift from <paramref name="basePosition"/> to <paramref name="top"/> keeps clear of other
        /// lifts: base station, end station and the corridor (also rebuilt this way for a loaded chairlift).
        /// </summary>
        public static OrientedRect[] Occupied(IChairLineSpec spec, float2 basePosition, float2 top)
        {
            var frame = new LineFrame(basePosition, top);
            var lh = frame.HorizontalLength;
            var half = spec.Gauge * 0.5f + CorridorSide;
            return new[]
            {
                StationFootprint(spec, frame, 0f, 1f),
                StationFootprint(spec, frame, lh, -1f),
                OrientedRect.FromFrame(frame, 0f, math.max(lh, 0.1f), -half, half),
            };
        }

        /// <summary>The base station facing <paramref name="facingDegrees"/> (yaw, 0 = north) at <paramref name="position"/> (step 1).</summary>
        public static List<GondolaLineIssue> CheckBase(IChairLineSpec spec, float2 position, float facingDegrees, ITowTerrain terrain, GondolaSite site = null,
            List<StationLevellingPlan> levellings = null, List<StationLevellingPlan> refusedLevellings = null)
        {
            math.sincos(math.radians(facingDegrees), out var s, out var c);
            var frame = new LineFrame(position, position + new float2(s, c));
            return GondolaLineChecker.CheckStation(StationFootprint(spec, frame, 0f, 1f), 0, 0f, terrain, site, levellings, refusedLevellings);
        }

        /// <summary>Whether a tower at <paramref name="along"/> would stand in a station hall.</summary>
        public static bool InStation(IChairLineSpec spec, float horizontalLength, float along) =>
            along < spec.HallBeyond || along > horizontalLength - spec.HallBeyond;

        /// <summary>
        /// Checks the line from <paramref name="basePosition"/> to <paramref name="top"/> with towers at
        /// <paramref name="towerAlongs"/> (distances along the line, in order), choosing every tower's height and head.
        /// </summary>
        public static ChairLinePlan Check(IChairLineSpec spec, float2 basePosition, float2 top, IReadOnlyList<float> towerAlongs,
            ITowTerrain terrain, GondolaSite site = null)
        {
            site ??= GondolaSite.None;
            var plan = new ChairLinePlan(spec, basePosition, top);
            var frame = plan.Frame;
            var lh = frame.HorizontalLength;
            var occupied = Occupied(spec, basePosition, top);
            plan.Footprints = new[] { occupied[0], occupied[1] };
            plan.Corridor = occupied[2];

            if (lh < 2f * spec.HallBeyond + 2f)
            {
                plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.TooShort, top, lh, lh, spec.MinLength));
                plan.Issues.Sort(GondolaLineChecker.Compare);
                return plan;
            }

            // Station ground that fails is levelled (lift-station-levelling): base, then end station on the result.
            var view = new LevelledTowTerrain(terrain);
            for (var i = 0; i < 2; i++)
            {
                var stationIssues = new List<GondolaLineIssue>();
                GondolaLineChecker.CheckFootprint(stationIssues, plan.Footprints[i], i == 0 ? 0 : 2, i == 0 ? 0f : lh, terrain, site, view, plan.Levellings, plan.RefusedLevellings);
                stationIssues.Sort(GondolaLineChecker.Compare);
                plan.Issues.AddRange(stationIssues);
            }

            if (plan.Issues.Exists(i => i.Kind == GondolaIssueKind.OutsideMap))
            {
                plan.Issues.Sort(GondolaLineChecker.Compare);
                return plan;
            }

            if (view.Plans.Count > 0)
            {
                terrain = view; // the line is checked on the levelled ground
            }

            plan.BaseCable = terrain.AltitudeAt(basePosition.x, basePosition.y) + spec.StationCableHeight;
            plan.TopCable = terrain.AltitudeAt(top.x, top.y) + spec.StationCableHeight;
            var rise = plan.Rise;
            plan.Length = math.sqrt(lh * lh + rise * rise);
            if (plan.Length < spec.MinLength - LengthTolerance)
            {
                plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.TooShort, top, lh, plan.Length, spec.MinLength));
            }
            else if (plan.Length > spec.MaxLength + LengthTolerance)
            {
                plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.TooLong, top, lh, plan.Length, spec.MaxLength));
            }

            var towers = new List<float>();
            foreach (var along in towerAlongs)
            {
                var at = frame.ToMap(new float2(0f, along));
                if (along <= 0f || along >= lh)
                {
                    plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.NotAlongLine, at, along));
                    continue;
                }

                if (InStation(spec, lh, along))
                {
                    plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.InStation, at, along));
                    continue;
                }

                towers.Add(along);
            }

            DesignTowers(plan, towers, terrain);
            CheckSpans(plan, terrain);

            var gauge = spec.Gauge;
            foreach (var tower in plan.Towers)
            {
                var c = frame.ToMap(new float2(0f, tower.DistanceAlong));
                var rect = OrientedRect.FromFrame(frame, tower.DistanceAlong - TowerHalf, tower.DistanceAlong + TowerHalf,
                    -gauge * 0.5f - TowerHalf, gauge * 0.5f + TowerHalf);
                GondolaLineChecker.Blockers(plan.Issues, rect, terrain, site, null, c, tower.DistanceAlong, true);
                if (site.InPlayArea != null && !site.InPlayArea(c))
                {
                    plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.OutsidePlayArea, c, tower.DistanceAlong));
                }
            }

            // Buildings and other lifts across the corridor; its trees (and the stations') are cleared.
            var trees = new SortedSet<int>();
            var corridorIssues = new List<GondolaLineIssue>();
            GondolaLineChecker.Blockers(corridorIssues, plan.Corridor, terrain, new GondolaSite { Lifts = site.Lifts, Buildings = site.Buildings },
                trees, plan.Corridor.Centre, lh * 0.5f, false);
            foreach (var issue in corridorIssues)
            {
                if (issue.Kind == GondolaIssueKind.OtherLift || issue.Kind == GondolaIssueKind.Building)
                {
                    plan.Issues.Add(new GondolaLineIssue(issue.Kind, issue.Position, frame.ToLocal(issue.Position).y));
                }
            }

            foreach (var f in plan.Footprints)
            {
                GondolaLineChecker.Blockers(new List<GondolaLineIssue>(), f, terrain, GondolaSite.None, trees, f.Centre, 0f, false);
            }

            plan.ClearedTrees = new int[trees.Count];
            trees.CopyTo(plan.ClearedTrees);
            Dedupe(plan.Issues);
            plan.Issues.Sort(GondolaLineChecker.Compare);
            return plan;
        }

        /// <summary>
        /// The line up to its last tower while the end station is not placed yet (step 2): towers along the line from
        /// <paramref name="basePosition"/> in <paramref name="direction"/>, checked with a provisional end station 60 m
        /// beyond the last tower; only the issues up to the last tower count.
        /// </summary>
        public static ChairLinePlan CheckPartial(IChairLineSpec spec, float2 basePosition, float2 direction, IReadOnlyList<float> towerAlongs,
            ITowTerrain terrain, GondolaSite site = null)
        {
            var last = 0f;
            foreach (var t in towerAlongs)
            {
                last = math.max(last, t);
            }

            var top = basePosition + math.normalizesafe(direction, new float2(0f, 1f)) * (last + 60f);
            top = math.clamp(top, 1f, terrain.Size - 1f);
            var plan = Check(spec, basePosition, top, towerAlongs, terrain, site);
            plan.Issues.RemoveAll(i => i.Along > last + 0.5f || i.Station == 2
                                       || i.Kind == GondolaIssueKind.TooShort || i.Kind == GondolaIssueKind.TooLong);
            var provisional = plan.Footprints.Length > 1 ? plan.Footprints[1].Centre : float2.zero;
            plan.Levellings.RemoveAll(l => math.distance(l.Footprint.Centre, provisional) < 0.01f);
            plan.RefusedLevellings.RemoveAll(l => math.distance(l.Footprint.Centre, provisional) < 0.01f);
            return plan;
        }

        // --- tower heights and spans ------------------------------------------------------------------------------

        private struct Support
        {
            public float Along;
            public float Ground;
            public int Height;
            public bool Station;
            public float Centre;
            public float CableHeight;

            public float Cable => Ground + (Station ? CableHeight : Height);
        }

        /// <summary>The supports as the cable path builds them: the stations (with their level terminals) and the towers.</summary>
        private static List<Support> Supports(ChairLinePlan plan, IReadOnlyList<float> towers, IReadOnlyList<int> heights, ITowTerrain terrain)
        {
            var spec = plan.Spec;
            var h = spec.StationCableHeight;
            var lh = plan.HorizontalLength;
            var baseGround = plan.BaseCable - h;
            var topGround = plan.TopCable - h;
            var list = new List<Support> { new Support { Along = 0f, Ground = baseGround, Station = true, Centre = 0f, CableHeight = h } };
            if (spec.TerminalLength > 0f)
            {
                list.Add(new Support { Along = spec.TerminalLength, Ground = baseGround, Station = true, Centre = 0f, CableHeight = h });
            }

            for (var i = 0; i < towers.Count; i++)
            {
                var p = plan.Frame.ToMap(new float2(0f, towers[i]));
                list.Add(new Support
                {
                    Along = towers[i], Ground = terrain.AltitudeAt(p.x, p.y), Height = heights?[i] ?? spec.MinTowerHeight, Centre = towers[i],
                });
            }

            if (spec.TerminalLength > 0f)
            {
                list.Add(new Support { Along = lh - spec.TerminalLength, Ground = topGround, Station = true, Centre = lh, CableHeight = h });
            }

            list.Add(new Support { Along = lh, Ground = topGround, Station = true, Centre = lh, CableHeight = h });
            return list;
        }

        /// <summary>Lowest seat clearance over the span from support k to k + 1 outside the station zones, and where.</summary>
        private static (float Clearance, float Along) SpanClearance(ChairLinePlan plan, List<Support> s, int k, ITowTerrain terrain)
        {
            var a = s[k];
            var b = s[k + 1];
            var span = b.Along - a.Along;
            var spec = plan.Spec;
            var lowest = (float.MaxValue, a.Along);
            if (span <= 0f || (a.Station && b.Station && a.Centre == b.Centre))
            {
                return lowest;
            }

            var r = spec.Gauge * 0.5f;
            var lh = plan.HorizontalLength;
            var n = math.max(2, (int)math.ceil(span / SampleStep));
            for (var i = 1; i < n; i++)
            {
                var t = (float)i / n;
                var along = a.Along + span * t;
                if (along < spec.StationZone || along > lh - spec.StationZone)
                {
                    continue;
                }

                var cable = a.Cable + (b.Cable - a.Cable) * t - spec.SagFraction * 4f * span * t * (1f - t);
                var ground = float.MinValue;
                foreach (var x in new[] { -r, 0f, r })
                {
                    var p = plan.Frame.ToMap(new float2(x, along));
                    ground = math.max(ground, terrain.AltitudeAt(p.x, p.y));
                }

                var clearance = cable - spec.GripToSeat - ground;
                if (clearance < lowest.Item1)
                {
                    lowest = (clearance, along);
                }
            }

            return lowest;
        }

        /// <summary>
        /// Chooses each tower's height and head (chair-lift-build-tool "Step 2 places the towers"): every tower starts
        /// at the type's lowest height and the towers either side of a span whose seats come too close to the ground
        /// are raised a metre at a time, up to the type's tallest tower; a tower where the cable bends upward gets a
        /// compression head, the others a support head.
        /// </summary>
        private static void DesignTowers(ChairLinePlan plan, List<float> towers, ITowTerrain terrain)
        {
            var spec = plan.Spec;
            var s = Supports(plan, towers, null, terrain);
            for (var guard = 0; guard < 64 * (towers.Count + 1); guard++)
            {
                var raised = false;
                for (var k = 0; k < s.Count - 1; k++)
                {
                    var (clearance, _) = SpanClearance(plan, s, k, terrain);
                    if (clearance >= spec.SeatClearance)
                    {
                        continue;
                    }

                    foreach (var j in new[] { k, k + 1 })
                    {
                        var sup = s[j];
                        if (!sup.Station && sup.Height < spec.MaxTowerHeight)
                        {
                            sup.Height++;
                            s[j] = sup;
                            raised = true;
                        }
                    }
                }

                if (!raised)
                {
                    break;
                }
            }

            plan.Towers.Clear();
            var supports = new (float Along, float Altitude)[s.Count];
            for (var i = 0; i < s.Count; i++)
            {
                supports[i] = (s[i].Along, s[i].Cable);
            }

            for (var i = 0; i < s.Count; i++)
            {
                if (s[i].Station)
                {
                    continue;
                }

                var bend = CableLiftLine.Bend(supports, i, spec.SagFraction);
                plan.Towers.Add(new ChairTower(s[i].Along, s[i].Height, bend > 0f ? ChairTowerHead.Compression : ChairTowerHead.Support));
            }

            plan.Supports = supports;
            plan.SupportIsStation = s.ConvertAll(x => x.Station).ToArray();
            plan.SupportCentres = s.ConvertAll(x => x.Centre).ToArray();
        }

        private static void CheckSpans(ChairLinePlan plan, ITowTerrain terrain)
        {
            var spec = plan.Spec;
            var frame = plan.Frame;
            var s = plan.Supports;
            var steepest = 0f;
            var maxSlope = math.tan(math.radians(spec.MaxGradientDeg));
            var support = Supports(plan, plan.Towers.ConvertAll(t => t.DistanceAlong), plan.Towers.ConvertAll(t => t.Height), terrain);
            for (var k = 0; k < s.Length - 1; k++)
            {
                var span = s[k + 1].Along - s[k].Along;
                if (span <= 0f)
                {
                    continue;
                }

                var gradient = math.degrees(math.atan2(math.abs(s[k + 1].Altitude - s[k].Altitude), span));
                steepest = math.max(steepest, gradient);
                var from = plan.SupportCentres[k];
                var to = plan.SupportCentres[k + 1];
                var gap = to - from;
                if (gap > spec.MaxSpan + LengthTolerance)
                {
                    plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.SpanTooLong, frame.ToMap(new float2(0f, to)), to, gap, spec.MaxSpan));
                }

                if (math.abs(s[k + 1].Altitude - s[k].Altitude) > maxSlope * span)
                {
                    plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.TooSteep, frame.ToMap(new float2(0f, s[k].Along + span * 0.5f)), s[k].Along,
                        gradient, spec.MaxGradientDeg));
                }

                var (clearance, along) = SpanClearance(plan, support, k, terrain);
                if (clearance < spec.SeatClearance - 1e-3f)
                {
                    plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.Clearance, frame.ToMap(new float2(0f, along)), along, clearance, spec.SeatClearance));
                }
            }

            plan.SteepestGradientDeg = steepest;
        }

        // --- Fill in towers ---------------------------------------------------------------------------------------

        /// <summary>
        /// The towers with the fewest added that fix every span that is too long or whose seats come too close to the
        /// ground (chair-lift-build-tool "Fill in towers"): for each failing span, tries 1, 2, … towers spread evenly
        /// over it until it passes. The given towers are kept. Returns null when no placement up to 12 towers per span
        /// fixes it.
        /// </summary>
        public static List<float> FillInTowers(IChairLineSpec spec, float2 basePosition, float2 top, IReadOnlyList<float> towerAlongs,
            ITowTerrain terrain, GondolaSite site = null)
        {
            var towers = new List<float>(towerAlongs);
            var plan = Check(spec, basePosition, top, towers, terrain, site);
            if (!plan.Issues.Exists(IsSpanTrouble))
            {
                return towers;
            }

            var lh = plan.HorizontalLength;
            var centres = plan.SupportCentres;
            for (var k = 0; k < centres.Length - 1; k++)
            {
                var a = centres[k];
                var b = centres[k + 1];
                if (a == b || !SpanFails(Check(spec, basePosition, top, towers, terrain, site), a, b))
                {
                    continue;
                }

                var lo = math.max(a, spec.HallBeyond + 0.5f);
                var hi = math.min(b, lh - spec.HallBeyond - 0.5f);
                // Next to a station the cable is low, so a span from a station also tries its first tower close to it.
                var fromStation = plan.SupportIsStation[k];
                var toStation = plan.SupportIsStation[k + 1];
                var fixedSpan = false;
                for (var n = 1; n <= 12 && !fixedSpan; n++)
                {
                    for (var layout = 0; layout < 2 && !fixedSpan; layout++)
                    {
                        if (layout == 1 && !fromStation && !toStation)
                        {
                            continue;
                        }

                        var trial = new List<float>(towers);
                        trial.AddRange(Spread(a, b, n, layout == 1 && fromStation ? spec.EndTowerDistance : 0f,
                            layout == 1 && toStation ? spec.EndTowerDistance : 0f, lo, hi));
                        trial.Sort();
                        if (!SpanFails(Check(spec, basePosition, top, trial, terrain, site), a, b))
                        {
                            towers = trial;
                            fixedSpan = true;
                        }
                    }
                }

                if (!fixedSpan)
                {
                    return null;
                }
            }

            return towers;
        }

        /// <summary>
        /// <paramref name="n"/> towers over the span from <paramref name="a"/> to <paramref name="b"/>: spread evenly
        /// between the ends, or, with an anchor distance at an end, with a tower that far from that end and the rest
        /// spread evenly in between.
        /// </summary>
        private static IEnumerable<float> Spread(float a, float b, int n, float anchorA, float anchorB, float lo, float hi)
        {
            var start = anchorA > 0f ? a + anchorA : a;
            var end = anchorB > 0f ? b - anchorB : b;
            var fixedEnds = (anchorA > 0f ? 1 : 0) + (anchorB > 0f ? 1 : 0);
            if (n < fixedEnds || end <= start)
            {
                yield break;
            }

            if (anchorA > 0f)
            {
                yield return math.clamp(start, lo, hi);
            }

            var free = n - fixedEnds;
            for (var i = 1; i <= free; i++)
            {
                yield return math.clamp(start + (end - start) * i / (free + 1), lo, hi);
            }

            if (anchorB > 0f)
            {
                yield return math.clamp(end, lo, hi);
            }
        }

        private static bool IsSpanTrouble(GondolaLineIssue i) => i.Kind == GondolaIssueKind.SpanTooLong || i.Kind == GondolaIssueKind.Clearance;

        private static bool SpanFails(ChairLinePlan plan, float a, float b) =>
            plan.Issues.Exists(i => IsSpanTrouble(i) && i.Along > a + 0.01f && i.Along <= b + 0.01f);

        private static void Dedupe(List<GondolaLineIssue> issues)
        {
            var seen = new HashSet<(GondolaIssueKind, int, int)>();
            issues.RemoveAll(i => !seen.Add((i.Kind, (int)math.round(i.Along), i.Station)));
        }
    }
}
