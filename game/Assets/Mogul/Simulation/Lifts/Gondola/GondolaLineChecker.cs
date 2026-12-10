using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain.Editing;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.Gondola
{
    /// <summary>What is wrong with a gondola line or one of its parts. The enum order is the priority order.</summary>
    public enum GondolaIssueKind : byte
    {
        OutsideMap,
        OutsidePlayArea,
        StationGround,

        /// <summary>Levelling the station would raise or lower some ground by more than 8 m (lift-station-levelling).</summary>
        StationTooSteepToLevel,

        /// <summary>The station's levelling touches something it may not: <see cref="GondolaLineIssue.Actual"/> holds the <c>LevellingIssue</c>.</summary>
        Levelling,

        TooShort,
        TooLong,
        SectionTooShort,
        SectionTooLong,
        NotAlongLine,
        InStation,
        SpanTooLong,
        TooSteep,
        Clearance,
        Building,
        Rocks,
        Road,
        OtherLift,
        Slope,
    }

    /// <summary>
    /// One failed check of a gondola line: its kind, where it is (map and distance along), the actual and allowed
    /// values, and the station it concerns (0 base, 1 mid-station, 2 top) where that matters.
    /// </summary>
    public readonly struct GondolaLineIssue
    {
        public GondolaLineIssue(GondolaIssueKind kind, float2 position, float along, float actual = 0f, float limit = 0f, int station = -1)
        {
            Kind = kind;
            Position = position;
            Along = along;
            Actual = actual;
            Limit = limit;
            Station = station;
        }

        public GondolaIssueKind Kind { get; }

        public float2 Position { get; }

        public float Along { get; }

        public float Actual { get; }

        public float Limit { get; }

        /// <summary>For station and section issues: which station (0 base, 1 mid, 2 top); else −1.</summary>
        public int Station { get; }

        public override string ToString() => $"{Kind} at {Along:0} m ({Actual:0.#} / {Limit:0.#})";
    }

    /// <summary>The rules of the world outside the terrain a gondola line is checked against (the session supplies them).</summary>
    public sealed class GondolaSite
    {
        public static readonly GondolaSite None = new GondolaSite();

        /// <summary>Built lifts' footprints and corridors.</summary>
        public ILiftOccupancy Lifts { get; set; }

        /// <summary>Built buildings (apartments, hotels, services, …).</summary>
        public IReadOnlyList<BuildingFootprint> Buildings { get; set; }

        /// <summary>Whether a map point is in the revealed play area; null: everywhere.</summary>
        public Func<float2, bool> InPlayArea { get; set; }

        /// <summary>Whether a rectangle overlaps a built slope; null: never.</summary>
        /// <summary>Whether a station or tower footprint breaks a built slope's middle-section clearance (the cable may pass over slopes).</summary>
        public Func<OrientedRect, bool> OnSlope { get; set; }

        /// <summary>What a station levelling must keep clear of; null: built from the lifts, buildings, play area and slopes above.</summary>
        public LevellingSite Levelling { get; set; }

        /// <summary>The levelling site to use: <see cref="Levelling"/>, or one made from this site.</summary>
        public LevellingSite LevellingOrDefault() =>
            Levelling ?? new LevellingSite { Lifts = Lifts, Buildings = Buildings, InPlayArea = InPlayArea, OnSlope = OnSlope };
    }

    /// <summary>
    /// A checked gondola line (gondola design §4): stations, the mid-station, the towers with the heights and heads
    /// the game chose, the figures, the footprints and corridor, the trees it clears and every issue in priority order.
    /// </summary>
    public sealed class GondolaLinePlan
    {
        public GondolaLinePlan(GondolaLiftType type, float2 basePosition, float2 top, float midAlong)
        {
            Type = type;
            Base = basePosition;
            Top = top;
            MidAlong = midAlong;
            Frame = new LineFrame(basePosition, top);
        }

        public GondolaLiftType Type { get; }

        public float2 Base { get; }

        public float2 Top { get; }

        /// <summary>Distance of the mid-station along the line (NaN: none).</summary>
        public float MidAlong { get; }

        public bool HasMidStation => !float.IsNaN(MidAlong);

        public int StationCount => HasMidStation ? 3 : 2;

        public LineFrame Frame { get; }

        public float HorizontalLength => Frame.HorizontalLength;

        public List<ChairTower> Towers { get; } = new List<ChairTower>();

        /// <summary>Station altitudes at the cable (base, mid, top; mid NaN without one).</summary>
        public float BaseCable { get; internal set; }

        public float MidCable { get; internal set; } = float.NaN;

        public float TopCable { get; internal set; }

        /// <summary>Straight-line length between the bullwheel centres (m).</summary>
        public float Length { get; internal set; }

        /// <summary>Length of each section between two stations (m), base first.</summary>
        public float[] Sections { get; internal set; } = Array.Empty<float>();

        public float Rise => TopCable - BaseCable;

        public float SteepestGradientDeg { get; internal set; }

        /// <summary>People per hour at full speed with the nominal spacing.</summary>
        public float Capacity => GondolaLiftFigures.NominalCapacity(Type);

        public OrientedRect[] Footprints { get; internal set; } = Array.Empty<OrientedRect>();

        public OrientedRect Corridor { get; internal set; }

        public int[] ClearedTrees { get; internal set; } = Array.Empty<int>();

        /// <summary>The cable supports (distance along, cable altitude) the checker used: stations' wheel and hall ends, and the towers.</summary>
        public (float Along, float Altitude)[] Supports { get; internal set; } = Array.Empty<(float, float)>();

        /// <summary>Per support: the station centre it belongs to (spans are measured from there), or its own distance for a tower.</summary>
        public float[] SupportCentres { get; internal set; } = Array.Empty<float>();

        /// <summary>Per support: whether it belongs to a station.</summary>
        public bool[] SupportIsStation { get; internal set; } = Array.Empty<bool>();

        public List<GondolaLineIssue> Issues { get; } = new List<GondolaLineIssue>();

        /// <summary>The station levellings the line needs, in station order (lift-station-levelling); empty when every station's ground passes.</summary>
        public List<StationLevellingPlan> Levellings { get; } = new List<StationLevellingPlan>();

        /// <summary>Levellings planned for a station but refused (their issue says why); the preview draws them in the invalid style.</summary>
        public List<StationLevellingPlan> RefusedLevellings { get; } = new List<StationLevellingPlan>();

        public bool IsValid => Issues.Count == 0;

        /// <summary>The footprints and corridor other lifts must keep clear of once it is built.</summary>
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

        /// <summary>The line record to build a cable path from.</summary>
        public GondolaLiftLine Line() => new GondolaLiftLine(Type.Id, Base, Top, Towers.ToArray(), MidAlong);
    }

    /// <summary>
    /// Checks gondola lines and chooses their tower heights (gondola design §4): station spots, total and section
    /// lengths, spans, gradient, cabin floor clearance, obstacles, trees, crossings and the play area, with the
    /// gondola limits; and "Fill in towers", which adds the fewest towers that fix the spans that fail.
    /// </summary>
    public static class GondolaLineChecker
    {
        /// <summary>Hall footprint behind the wheel and beyond the detach point, and half its width beyond the cables (m).</summary>
        public const float HallBehind = 8f;
        public const float HallBeyond = 4f;
        public const float HallSide = 4f;

        /// <summary>The corridor kept clear of trees either side of the cables (m).</summary>
        public const float CorridorSide = 3f;

        /// <summary>No clearance is needed within this distance of a station centre or a mid-station hall end (m).</summary>
        public const float StationZone = 70f;

        public const float StationMaxSteepnessDeg = 16f;
        public const float StationMaxHeightRange = 1.5f;
        public const float SampleStep = 4f;

        /// <summary>A tower's foundation footprint, half size (m).</summary>
        public const float TowerHalf = 2f;

        public const float LengthTolerance = 0.01f;

        /// <summary>The station hall of a terminal at <paramref name="along"/> facing up the line (+1) or down (−1).</summary>
        public static OrientedRect TerminalFootprint(in LineFrame frame, float along, float facing, float gauge)
        {
            var half = gauge * 0.5f + HallSide;
            var a = along - facing * HallBehind;
            var b = along + facing * (GondolaTrackLayout.TerminalLength + HallBeyond);
            return OrientedRect.FromFrame(frame, math.min(a, b), math.max(a, b), -half, half);
        }

        public static OrientedRect MidFootprint(in LineFrame frame, float along, float gauge)
        {
            var half = gauge * 0.5f + HallSide;
            var l = GondolaTrackLayout.MidHalfLength + HallBeyond;
            return OrientedRect.FromFrame(frame, along - l, along + l, -half, half);
        }

        /// <summary>
        /// Checks a station spot on its own (base station in step 1, mid-station in step 2): on the map, ground flat
        /// enough, no shack, rock, road, building or other lift, in the play area and off the slopes.
        /// </summary>
        public static List<GondolaLineIssue> CheckStation(in OrientedRect footprint, int station, float along, ITowTerrain terrain, GondolaSite site = null,
            List<StationLevellingPlan> levellings = null, List<StationLevellingPlan> refusedLevellings = null)
        {
            site ??= GondolaSite.None;
            var issues = new List<GondolaLineIssue>();
            CheckFootprint(issues, footprint, station, along, terrain, site, new LevelledTowTerrain(terrain), levellings, refusedLevellings);
            issues.Sort(Compare);
            return issues;
        }

        /// <summary>The base station facing <paramref name="facingDegrees"/> (yaw, 0 = north) at <paramref name="position"/>.</summary>
        public static List<GondolaLineIssue> CheckBase(in GondolaLiftType type, float2 position, float facingDegrees, ITowTerrain terrain, GondolaSite site = null,
            List<StationLevellingPlan> levellings = null, List<StationLevellingPlan> refusedLevellings = null)
        {
            math.sincos(math.radians(facingDegrees), out var s, out var c);
            var frame = new LineFrame(position, position + new float2(s, c));
            return CheckStation(TerminalFootprint(frame, 0f, 1f, type.Gauge), 0, 0f, terrain, site, levellings, refusedLevellings);
        }

        /// <summary>
        /// A mid-station spot at <paramref name="midAlong"/> on the line from <paramref name="basePosition"/> along
        /// <paramref name="frame"/> (step 2): the station spot checks plus the section from the base (300–3,500 m).
        /// </summary>
        public static List<GondolaLineIssue> CheckMidStation(in GondolaLiftType type, float2 basePosition, in LineFrame frame, float midAlong, ITowTerrain terrain, GondolaSite site = null)
        {
            var issues = CheckStation(MidFootprint(frame, midAlong, type.Gauge), 1, midAlong, terrain, site);
            var at = frame.ToMap(new float2(0f, midAlong));
            var rise = terrain.AltitudeAt(at.x, at.y) - terrain.AltitudeAt(basePosition.x, basePosition.y);
            var section = math.sqrt(midAlong * midAlong + rise * rise);
            if (section < type.MinSectionLength - LengthTolerance)
            {
                issues.Add(new GondolaLineIssue(GondolaIssueKind.SectionTooShort, at, midAlong, section, type.MinSectionLength, 0));
            }
            else if (section > type.MaxSectionLength + LengthTolerance)
            {
                issues.Add(new GondolaLineIssue(GondolaIssueKind.SectionTooLong, at, midAlong, section, type.MaxSectionLength, 0));
            }

            issues.Sort(Compare);
            return issues;
        }

        internal static void CheckFootprint(List<GondolaLineIssue> issues, in OrientedRect rect, int station, float along, ITowTerrain terrain, GondolaSite site,
            LevelledTowTerrain view, List<StationLevellingPlan> levellings, List<StationLevellingPlan> refusedLevellings = null)
        {
            for (var i = 0; i < 4; i++)
            {
                var corner = rect.Corner(i);
                if (corner.x < 0f || corner.y < 0f || corner.x > terrain.Size.x || corner.y > terrain.Size.y)
                {
                    issues.Add(new GondolaLineIssue(GondolaIssueKind.OutsideMap, rect.Centre, along, 0f, 0f, station));
                    return;
                }
            }

            if (site.InPlayArea != null)
            {
                for (var i = 0; i < 4; i++)
                {
                    if (!site.InPlayArea(rect.Corner(i)))
                    {
                        issues.Add(new GondolaLineIssue(GondolaIssueKind.OutsidePlayArea, rect.Centre, along, 0f, 0f, station));
                        break;
                    }
                }
            }

            // Ground that fails is levelled (lift-station-levelling): the footprint plus its apron, behind the base,
            // across the line at a mid-station and beyond the end station, each on the ground the earlier ones left.
            if (!StationGroundOk(rect, view))
            {
                var levelling = site.LevellingOrDefault();
                var sides = station == 0 ? ApronSides.Behind : station == 1 ? ApronSides.Across : ApronSides.Ahead;
                var level = view.Plan(rect, sides, levelling.Limits);
                var refused = StationLevellingCheck.Issues(level, terrain, levelling);
                if (refused.Count > 0)
                {
                    issues.Add(refused[0] == LevellingIssue.TooSteepToLevel
                        ? new GondolaLineIssue(GondolaIssueKind.StationTooSteepToLevel, rect.Centre, along, level.DeepestChange, levelling.Limits.MaxDepth, station)
                        : new GondolaLineIssue(GondolaIssueKind.Levelling, rect.Centre, along, (float)refused[0], 0f, station));
                    refusedLevellings?.Add(level);
                }
                else
                {
                    view.Add(level);
                    levellings?.Add(level);
                }
            }

            Blockers(issues, rect, terrain, site, null, rect.Centre, along, true);
            if (site.OnSlope != null && site.OnSlope(rect))
            {
                issues.Add(new GondolaLineIssue(GondolaIssueKind.Slope, rect.Centre, along, 0f, 0f, station));
            }
        }

        /// <summary>Whether a station footprint's ground passes the gondola station check (steepness and bumps).</summary>
        public static bool StationGroundOk(in OrientedRect rect, ITowTerrain terrain)
        {
            var samples = new List<float3>();
            var steepest = 0f;
            for (var z = -rect.HalfLength; z <= rect.HalfLength + 1e-3f; z += SampleStep)
            {
                for (var x = -rect.HalfWidth; x <= rect.HalfWidth + 1e-3f; x += SampleStep)
                {
                    var p = rect.Centre + rect.AxisX * x + rect.AxisZ * z;
                    samples.Add(new float3(x, terrain.AltitudeAt(p.x, p.y), z));
                    steepest = math.max(steepest, terrain.SteepnessAt(p.x, p.y, terrain.Spacing));
                }
            }

            return steepest <= StationMaxSteepnessDeg && TowLineSolver.Unevenness(samples) <= StationMaxHeightRange;
        }

        /// <summary>Shacks, rocks, buildings, the road and other lifts in <paramref name="rect"/>; trees go to <paramref name="trees"/> when given.</summary>
        internal static void Blockers(List<GondolaLineIssue> issues, in OrientedRect rect, ITowTerrain terrain, GondolaSite site, SortedSet<int> trees, float2 at, float along, bool road)
        {
            var found = new List<TowObstacle>();
            var pieces = math.max(1, (int)math.ceil(rect.HalfLength * 2f / TowLineSolver.ObstacleQueryPiece));
            var pieceHalf = rect.HalfLength / pieces;
            for (var i = 0; i < pieces; i++)
            {
                var centre = rect.Centre + rect.AxisZ * (-rect.HalfLength + pieceHalf * (2 * i + 1));
                var (min, max) = new OrientedRect(centre, rect.AxisZ, pieceHalf, rect.HalfWidth).Bounds();
                terrain.QueryObstacles(min, max, found);
            }

            var building = false;
            var rocks = false;
            foreach (var o in found)
            {
                if (o.Kind == TowObstacleKind.Tree)
                {
                    if (trees != null && rect.Contains(o.Position))
                    {
                        trees.Add(o.Index);
                    }

                    continue;
                }

                if (!rect.Overlaps(o.Position, o.Radius))
                {
                    continue;
                }

                if (o.Kind == TowObstacleKind.Shack && !building)
                {
                    building = true;
                    issues.Add(new GondolaLineIssue(GondolaIssueKind.Building, o.Position, along));
                }
                else if (o.Kind == TowObstacleKind.Rock && !rocks)
                {
                    rocks = true;
                    issues.Add(new GondolaLineIssue(GondolaIssueKind.Rocks, o.Position, along));
                }
            }

            if (!building && site.Buildings != null)
            {
                foreach (var b in site.Buildings)
                {
                    if (rect.Overlaps(AsRect(b)))
                    {
                        issues.Add(new GondolaLineIssue(GondolaIssueKind.Building, b.Centre, along));
                        break;
                    }
                }
            }

            if (road)
            {
                var r = math.length(new float2(rect.HalfLength, rect.HalfWidth));
                if (terrain.RoadWithin(rect.Centre, r))
                {
                    for (var z = -rect.HalfLength; z <= rect.HalfLength + 1e-3f; z += 2f)
                    {
                        for (var x = -rect.HalfWidth; x <= rect.HalfWidth + 1e-3f; x += 2f)
                        {
                            var p = rect.Centre + rect.AxisX * x + rect.AxisZ * z;
                            if (terrain.RoadWithin(p, 1.5f))
                            {
                                issues.Add(new GondolaLineIssue(GondolaIssueKind.Road, p, along));
                                goto roadDone;
                            }
                        }
                    }
                }

                roadDone: ;
            }

            if (site.Lifts != null)
            {
                foreach (var other in site.Lifts.Occupied)
                {
                    if (rect.Overlaps(other))
                    {
                        issues.Add(new GondolaLineIssue(GondolaIssueKind.OtherLift, other.Centre, along));
                        break;
                    }
                }
            }
        }

        /// <summary>A building footprint as an oriented rectangle (yaw clockwise from north, size x across, y along).</summary>
        public static OrientedRect AsRect(in BuildingFootprint b)
        {
            math.sincos(math.radians(b.YawDegrees), out var s, out var c);
            return new OrientedRect(b.Centre, new float2(s, c), b.SizeM.y * 0.5f, b.SizeM.x * 0.5f);
        }

        // --- the whole line --------------------------------------------------------------------------------------

        /// <summary>
        /// Checks the line from <paramref name="basePosition"/> to <paramref name="top"/> with a mid-station at
        /// <paramref name="midAlong"/> (NaN: none) and towers at <paramref name="towerAlongs"/> (distances along the line,
        /// in order), choosing every tower's height and head.
        /// </summary>
        public static GondolaLinePlan Check(in GondolaLiftType type, float2 basePosition, float2 top, float midAlong, IReadOnlyList<float> towerAlongs,
            ITowTerrain terrain, GondolaSite site = null)
        {
            site ??= GondolaSite.None;
            var plan = new GondolaLinePlan(type, basePosition, top, midAlong);
            var frame = plan.Frame;
            var lh = frame.HorizontalLength;
            var gauge = type.Gauge;
            var footprints = new List<OrientedRect> { TerminalFootprint(frame, 0f, 1f, gauge) };
            if (plan.HasMidStation)
            {
                footprints.Add(MidFootprint(frame, midAlong, gauge));
            }

            footprints.Add(TerminalFootprint(frame, lh, -1f, gauge));
            plan.Footprints = footprints.ToArray();
            var half = gauge * 0.5f + CorridorSide;
            plan.Corridor = OrientedRect.FromFrame(frame, 0f, math.max(lh, 0.1f), -half, half);

            if (lh < 2f * GondolaTrackLayout.TerminalLength + 2f)
            {
                plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.TooShort, top, lh, lh, type.MinLength));
                plan.Issues.Sort(Compare);
                return plan;
            }

            var view = new LevelledTowTerrain(terrain);
            for (var i = 0; i < footprints.Count; i++)
            {
                var station = plan.HasMidStation ? i : i == 0 ? 0 : 2;
                var along = station == 0 ? 0f : station == 1 ? midAlong : lh;
                CheckFootprint(plan.Issues, footprints[i], station, along, terrain, site, view, plan.Levellings, plan.RefusedLevellings);
            }

            if (plan.Issues.Exists(i => i.Kind == GondolaIssueKind.OutsideMap))
            {
                plan.Issues.Sort(Compare);
                return plan;
            }

            if (view.Plans.Count > 0)
            {
                terrain = view; // the line is checked on the levelled ground
            }

            const float h = GondolaLiftCatalogue.StationCableHeight;
            plan.BaseCable = terrain.AltitudeAt(basePosition.x, basePosition.y) + h;
            plan.TopCable = terrain.AltitudeAt(top.x, top.y) + h;
            var rise = plan.TopCable - plan.BaseCable;
            plan.Length = math.sqrt(lh * lh + rise * rise);
            if (plan.HasMidStation)
            {
                var m = frame.ToMap(new float2(0f, midAlong));
                plan.MidCable = terrain.AltitudeAt(m.x, m.y) + h;
                var a = math.sqrt(midAlong * midAlong + (plan.MidCable - plan.BaseCable) * (plan.MidCable - plan.BaseCable));
                var b = lh - midAlong;
                plan.Sections = new[] { a, math.sqrt(b * b + (plan.TopCable - plan.MidCable) * (plan.TopCable - plan.MidCable)) };
            }
            else
            {
                plan.Sections = new[] { plan.Length };
            }

            if (plan.Length < type.MinLength - LengthTolerance)
            {
                plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.TooShort, top, lh, plan.Length, type.MinLength));
            }
            else if (plan.Length > type.MaxLength + LengthTolerance)
            {
                plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.TooLong, top, lh, plan.Length, type.MaxLength));
            }

            for (var i = 0; i < plan.Sections.Length; i++)
            {
                CheckSection(plan, i, plan.Sections[i]);
            }

            // Towers: along the line, outside the station halls.
            var towers = new List<float>();
            foreach (var along in towerAlongs)
            {
                var at = frame.ToMap(new float2(0f, along));
                if (along <= 0f || along >= lh)
                {
                    plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.NotAlongLine, at, along));
                    continue;
                }

                if (InStation(plan, along))
                {
                    plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.InStation, at, along));
                    continue;
                }

                towers.Add(along);
            }

            DesignTowers(plan, towers, terrain);
            CheckSpans(plan, terrain);

            // Obstacles under the towers, trees and other lifts in the corridor.
            foreach (var tower in plan.Towers)
            {
                var c = frame.ToMap(new float2(0f, tower.DistanceAlong));
                var rect = OrientedRect.FromFrame(frame, tower.DistanceAlong - TowerHalf, tower.DistanceAlong + TowerHalf, -gauge * 0.5f - TowerHalf, gauge * 0.5f + TowerHalf);
                Blockers(plan.Issues, rect, terrain, site, null, c, tower.DistanceAlong, true);
                if (site.OnSlope != null && site.OnSlope(rect))
                {
                    plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.Slope, c, tower.DistanceAlong));
                }
                if (site.InPlayArea != null && !site.InPlayArea(c))
                {
                    plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.OutsidePlayArea, c, tower.DistanceAlong));
                }
            }

            var trees = new SortedSet<int>();
            var corridorIssues = new List<GondolaLineIssue>();
            Blockers(corridorIssues, plan.Corridor, terrain, new GondolaSite { Lifts = site.Lifts }, trees, plan.Corridor.Centre, lh * 0.5f, false);
            foreach (var issue in corridorIssues)
            {
                if (issue.Kind == GondolaIssueKind.OtherLift)
                {
                    plan.Issues.Add(issue);
                }
            }

            foreach (var f in plan.Footprints)
            {
                Blockers(new List<GondolaLineIssue>(), f, terrain, GondolaSite.None, trees, f.Centre, 0f, false);
            }

            plan.ClearedTrees = new int[trees.Count];
            trees.CopyTo(plan.ClearedTrees);
            Dedupe(plan.Issues);
            plan.Issues.Sort(Compare);
            return plan;
        }

        /// <summary>
        /// The line up to its last support while the end station is not placed yet (step 2): towers and the
        /// mid-station along the line from <paramref name="basePosition"/> in direction <paramref name="direction"/>.
        /// The checker runs with a provisional end station 100 m beyond the last support; only the issues up to the
        /// last support count. Returns the plan with the towers' chosen heights and heads.
        /// </summary>
        public static GondolaLinePlan CheckPartial(in GondolaLiftType type, float2 basePosition, float2 direction, float midAlong, IReadOnlyList<float> towerAlongs,
            ITowTerrain terrain, GondolaSite site = null)
        {
            var last = float.IsNaN(midAlong) ? 0f : midAlong + GondolaTrackLayout.MidHalfLength;
            foreach (var t in towerAlongs)
            {
                last = math.max(last, t);
            }

            var top = basePosition + math.normalizesafe(direction, new float2(0f, 1f)) * (last + 100f);
            top = math.clamp(top, 1f, terrain.Size - 1f);
            var plan = Check(type, basePosition, top, midAlong, towerAlongs, terrain, site);
            plan.Issues.RemoveAll(i => i.Along > last + 0.5f || i.Station == 2
                                       || i.Kind == GondolaIssueKind.TooShort || i.Kind == GondolaIssueKind.TooLong
                                       || i.Kind == GondolaIssueKind.SectionTooLong || i.Kind == GondolaIssueKind.SectionTooShort);
            var provisional = plan.Footprints.Length > 0 ? plan.Footprints[plan.Footprints.Length - 1].Centre : float2.zero;
            plan.Levellings.RemoveAll(l => math.distance(l.Footprint.Centre, provisional) < 0.01f);
            plan.RefusedLevellings.RemoveAll(l => math.distance(l.Footprint.Centre, provisional) < 0.01f);
            return plan;
        }

        private static void CheckSection(GondolaLinePlan plan, int index, float length)
        {
            var type = plan.Type;
            var lh = plan.HorizontalLength;
            // Section 0 runs from the base, the last to the top; with one section it is base to top.
            var from = index == 0 ? 0 : 1;
            var to = index == plan.Sections.Length - 1 ? 2 : 1;
            var position = to == 1 ? plan.Frame.ToMap(new float2(0f, plan.MidAlong)) : plan.Top;
            var along = to == 1 ? plan.MidAlong : lh;
            if (length < type.MinSectionLength - LengthTolerance)
            {
                // Name the station it is too close to: the base for the first section, the top for the second.
                var near = plan.HasMidStation ? (index == 0 ? 0 : 2) : 0;
                plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.SectionTooShort, position, along, length, type.MinSectionLength, near));
            }
            else if (length > type.MaxSectionLength + LengthTolerance)
            {
                plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.SectionTooLong, position, along, length, type.MaxSectionLength, from));
            }
        }

        /// <summary>Whether <paramref name="along"/> lies in a station hall (towers cannot stand there).</summary>
        public static bool InStation(GondolaLinePlan plan, float along)
        {
            const float clear = GondolaTrackLayout.TerminalLength + 1f;
            const float midClear = GondolaTrackLayout.MidHalfLength + 1f;
            return along < clear || along > plan.HorizontalLength - clear || (plan.HasMidStation && math.abs(along - plan.MidAlong) < midClear);
        }

        // --- tower heights and spans ------------------------------------------------------------------------------

        /// <summary>A support of the line: distance along, cable altitude, whether it is a station (fixed height) or a tower (index).</summary>
        private struct Support
        {
            public float Along;
            public float Ground;
            public int Height;
            public int Tower;
            public bool Station;
            public float Centre;

            public float Cable => Station ? Ground + GondolaLiftCatalogue.StationCableHeight : Ground + Height;
        }

        /// <summary>
        /// The supports as the cable path builds them: base wheel and terminal exit, towers and the mid-station hall
        /// ends in order, top terminal entry and wheel. Towers start at 8 m.
        /// </summary>
        private static List<Support> Supports(GondolaLinePlan plan, IReadOnlyList<float> towers, ITowTerrain terrain)
        {
            var frame = plan.Frame;
            var list = new List<Support>();
            const float h = GondolaLiftCatalogue.StationCableHeight;
            const float terminal = GondolaTrackLayout.TerminalLength;
            var lh = plan.HorizontalLength;
            var baseGround = plan.BaseCable - h;
            var topGround = plan.TopCable - h;
            list.Add(new Support { Along = 0f, Ground = baseGround, Station = true, Tower = -1, Centre = 0f });
            list.Add(new Support { Along = terminal, Ground = baseGround, Station = true, Tower = -1, Centre = 0f });
            var midDone = !plan.HasMidStation;
            for (var i = 0; i <= towers.Count; i++)
            {
                var next = i < towers.Count ? towers[i] : float.MaxValue;
                if (!midDone && next > plan.MidAlong)
                {
                    midDone = true;
                    // The mid-station hall: two level supports at its ends.
                    var g = plan.MidCable - h;
                    list.Add(new Support { Along = plan.MidAlong - GondolaTrackLayout.MidHalfLength, Ground = g, Station = true, Tower = -1, Centre = plan.MidAlong });
                    list.Add(new Support { Along = plan.MidAlong + GondolaTrackLayout.MidHalfLength, Ground = g, Station = true, Tower = -1, Centre = plan.MidAlong });
                }

                if (i < towers.Count)
                {
                    var p = frame.ToMap(new float2(0f, towers[i]));
                    list.Add(new Support { Along = towers[i], Ground = terrain.AltitudeAt(p.x, p.y), Height = GondolaLiftCatalogue.MinTowerHeight, Tower = i, Centre = towers[i] });
                }
            }

            list.Add(new Support { Along = lh - terminal, Ground = topGround, Station = true, Tower = -1, Centre = lh });
            list.Add(new Support { Along = lh, Ground = topGround, Station = true, Tower = -1, Centre = lh });
            return list;
        }

        /// <summary>Lowest cabin floor clearance over the span from support k to k + 1 outside the station zones, and where.</summary>
        private static (float Clearance, float Along) SpanClearance(GondolaLinePlan plan, List<Support> s, int k, ITowTerrain terrain)
        {
            var a = s[k];
            var b = s[k + 1];
            var span = b.Along - a.Along;
            if (span <= 0f || (a.Station && b.Station && a.Centre == b.Centre))
            {
                return (float.MaxValue, a.Along);
            }

            var frame = plan.Frame;
            var r = plan.Type.Gauge * 0.5f;
            var lowest = (float.MaxValue, a.Along);
            var n = math.max(2, (int)math.ceil(span / SampleStep));
            for (var i = 1; i < n; i++)
            {
                var t = (float)i / n;
                var along = a.Along + span * t;
                if (NearStation(plan, along))
                {
                    continue;
                }

                var cable = a.Cable + (b.Cable - a.Cable) * t - GondolaCablePath.SagFraction * 4f * span * t * (1f - t);
                var ground = float.MinValue;
                foreach (var x in new[] { -r, 0f, r })
                {
                    var p = frame.ToMap(new float2(x, along));
                    ground = math.max(ground, terrain.AltitudeAt(p.x, p.y));
                }

                var clearance = cable - GondolaLiftCatalogue.GripToFloor - ground;
                if (clearance < lowest.Item1)
                {
                    lowest = (clearance, along);
                }
            }

            return lowest;
        }

        private static bool NearStation(GondolaLinePlan plan, float along)
        {
            if (along < StationZone || along > plan.HorizontalLength - StationZone)
            {
                return true;
            }

            return plan.HasMidStation && math.abs(along - plan.MidAlong) < GondolaTrackLayout.MidHalfLength + StationZone - GondolaTrackLayout.TerminalLength;
        }

        /// <summary>Raises towers in 1 m steps from 8 m until every span clears the ground (or the towers are at 40 m), then picks heads.</summary>
        private static void DesignTowers(GondolaLinePlan plan, List<float> towers, ITowTerrain terrain)
        {
            var s = Supports(plan, towers, terrain);
            for (var guard = 0; guard < 64 * (towers.Count + 1); guard++)
            {
                var raised = false;
                for (var k = 0; k < s.Count - 1; k++)
                {
                    var (clearance, _) = SpanClearance(plan, s, k, terrain);
                    if (clearance >= GondolaLiftCatalogue.FloorClearance)
                    {
                        continue;
                    }

                    foreach (var j in new[] { k, k + 1 })
                    {
                        var sup = s[j];
                        if (!sup.Station && sup.Height < GondolaLiftCatalogue.MaxTowerHeight)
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

                var bend = CableLiftLine.Bend(supports, i, GondolaCablePath.SagFraction);
                plan.Towers.Add(new ChairTower(s[i].Along, s[i].Height, bend > 0f ? ChairTowerHead.Compression : ChairTowerHead.Support));
            }

            plan.Supports = supports;
            plan.SupportIsStation = s.ConvertAll(x => x.Station).ToArray();
            plan.SupportCentres = s.ConvertAll(x => x.Centre).ToArray();
        }

        private static void CheckSpans(GondolaLinePlan plan, ITowTerrain terrain)
        {
            var type = plan.Type;
            var frame = plan.Frame;
            var s = plan.Supports;
            var steepest = 0f;
            var maxSlope = math.tan(math.radians(type.MaxGradientDeg));
            var support = Supports(plan, plan.Towers.ConvertAll(t => t.DistanceAlong), terrain);
            for (var i = 0; i < support.Count; i++)
            {
                if (!support[i].Station)
                {
                    var sup = support[i];
                    sup.Height = plan.Towers[sup.Tower].Height;
                    support[i] = sup;
                }
            }

            for (var k = 0; k < s.Length - 1; k++)
            {
                var span = s[k + 1].Along - s[k].Along;
                var gradient = math.degrees(math.atan2(math.abs(s[k + 1].Altitude - s[k].Altitude), span));
                steepest = math.max(steepest, gradient);
                var at = frame.ToMap(new float2(0f, s[k].Along + span * 0.5f));
                // Spans are measured from support to support; a station counts from its centre.
                var from = plan.SupportCentres[k];
                var to = plan.SupportCentres[k + 1];
                var gap = to - from;
                if (gap > type.MaxSpan + LengthTolerance)
                {
                    plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.SpanTooLong, frame.ToMap(new float2(0f, to)), to, gap, type.MaxSpan));
                }

                if (s[k + 1].Altitude - s[k].Altitude > maxSlope * span || s[k].Altitude - s[k + 1].Altitude > maxSlope * span)
                {
                    plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.TooSteep, at, s[k].Along, gradient, type.MaxGradientDeg));
                }

                var (clearance, along) = SpanClearance(plan, support, k, terrain);
                if (clearance < GondolaLiftCatalogue.FloorClearance - 1e-3f)
                {
                    plan.Issues.Add(new GondolaLineIssue(GondolaIssueKind.Clearance, frame.ToMap(new float2(0f, along)), along, clearance, GondolaLiftCatalogue.FloorClearance));
                }
            }

            plan.SteepestGradientDeg = steepest;
        }

        private static void Dedupe(List<GondolaLineIssue> issues)
        {
            var seen = new HashSet<(GondolaIssueKind, int, int)>();
            issues.RemoveAll(i => !seen.Add((i.Kind, (int)math.round(i.Along), i.Station)));
        }

        public static int Compare(GondolaLineIssue a, GondolaLineIssue b)
        {
            var k = a.Kind.CompareTo(b.Kind);
            return k != 0 ? k : a.Along.CompareTo(b.Along);
        }

        // --- Fill in towers ---------------------------------------------------------------------------------------

        /// <summary>
        /// The towers with the fewest added that fix every span that is too long or too low (gondola design §4):
        /// for each failing span between two supports, tries 1, 2, … towers spread evenly over it until it passes.
        /// Returns null when no placement up to 12 towers per span fixes it. The given towers are kept.
        /// </summary>
        public static List<float> FillInTowers(in GondolaLiftType type, float2 basePosition, float2 top, float midAlong, IReadOnlyList<float> towerAlongs,
            ITowTerrain terrain, GondolaSite site = null)
        {
            var towers = new List<float>(towerAlongs);
            var plan = Check(type, basePosition, top, midAlong, towers, terrain, site);
            if (!HasSpanTrouble(plan))
            {
                return towers;
            }

            var supports = plan.Supports;
            for (var k = 0; k < supports.Length - 1; k++)
            {
                var a = plan.SupportCentres[k];
                var b = plan.SupportCentres[k + 1];
                if (a == b || !SpanFails(plan, a, b))
                {
                    continue;
                }

                // Tower positions must stay out of the station halls: between the supports' own positions.
                var lo = plan.Supports[k].Along + (plan.SupportIsStation[k] ? 2f : 0f);
                var hi = plan.Supports[k + 1].Along - (plan.SupportIsStation[k + 1] ? 2f : 0f);
                var fixedSpan = false;
                for (var n = 1; n <= 12 && !fixedSpan; n++)
                {
                    var trial = new List<float>(towers);
                    for (var i = 1; i <= n; i++)
                    {
                        trial.Add(math.clamp(a + (b - a) * i / (n + 1), math.min(lo, hi), math.max(lo, hi)));
                    }

                    trial.Sort();
                    var p = Check(type, basePosition, top, midAlong, trial, terrain, site);
                    if (!SpanFails(p, a, b))
                    {
                        towers = trial;
                        fixedSpan = true;
                    }
                }

                if (!fixedSpan)
                {
                    return null;
                }
            }

            return towers;
        }

        private static bool HasSpanTrouble(GondolaLinePlan plan) =>
            plan.Issues.Exists(i => i.Kind == GondolaIssueKind.SpanTooLong || i.Kind == GondolaIssueKind.Clearance);

        /// <summary>Whether a span or clearance issue lies between <paramref name="a"/> and <paramref name="b"/> (inclusive of the far end).</summary>
        private static bool SpanFails(GondolaLinePlan plan, float a, float b) =>
            plan.Issues.Exists(i => (i.Kind == GondolaIssueKind.SpanTooLong || i.Kind == GondolaIssueKind.Clearance) && i.Along > a + 0.01f && i.Along <= b + 0.01f);
    }
}
