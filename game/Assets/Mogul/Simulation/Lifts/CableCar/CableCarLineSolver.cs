using System;
using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using Unity.Mathematics;

namespace Mogul.Simulation.Lifts.CableCar
{
    /// <summary>What is wrong with a cable car line (cable-car-line). The enum order is the order the checks run and the reasons are shown.</summary>
    public enum CableCarIssueKind : byte
    {
        OutsideMap,
        OutsidePlayArea,
        NotUphill,
        TooShort,
        TooLong,
        BaseGround,

        /// <summary>Levelling the base station would raise or lower some ground by more than 8 m (lift-station-levelling).</summary>
        BaseTooSteepToLevel,

        /// <summary>The base station's levelling touches something it may not: <see cref="CableCarLineIssue.Actual"/> holds the <c>LevellingIssue</c>.</summary>
        Levelling,

        TopGround,
        TowerGround,
        SpanTooLong,
        TooSteep,
        Bend,
        Clearance,
        Shack,
        Building,
        Road,
        Slope,
        OtherLift,
    }

    /// <summary>One failed check of a cable car line: its kind, where it is marked (map and distance along), the actual and allowed values and the tower it concerns.</summary>
    public readonly struct CableCarLineIssue
    {
        public CableCarLineIssue(CableCarIssueKind kind, float2 position, float along, float actual = 0f, float limit = 0f, int tower = -1)
        {
            Kind = kind;
            Position = position;
            Along = along;
            Actual = actual;
            Limit = limit;
            Tower = tower;
        }

        public CableCarIssueKind Kind { get; }

        public float2 Position { get; }

        public float Along { get; }

        public float Actual { get; }

        public float Limit { get; }

        /// <summary>For tower issues (ground, bend): the tower's number counted from 1 at the base; else −1.</summary>
        public int Tower { get; }

        public override string ToString() => $"{Kind} at {Along:0} m ({Actual:0.#} / {Limit:0.#})";
    }

    /// <summary>The world outside the terrain a cable car line is checked against (the session supplies it).</summary>
    public sealed class CableCarSite
    {
        public static readonly CableCarSite None = new CableCarSite();

        /// <summary>Built lifts' footprints and corridors.</summary>
        public ILiftOccupancy Lifts { get; set; }

        /// <summary>Built buildings (apartments, hotels, services, …).</summary>
        public IReadOnlyList<BuildingFootprint> Buildings { get; set; }

        /// <summary>Whether a map point is in the revealed play area; null: everywhere.</summary>
        public Func<float2, bool> InPlayArea { get; set; }

        /// <summary>Whether a rectangle overlaps a built slope; null: never.</summary>
        /// <summary>Whether a station or tower footprint breaks a built slope's middle-section clearance (the cable may pass over slopes).</summary>
        public Func<OrientedRect, bool> OnSlope { get; set; }

        /// <summary>
        /// The cables of the built lifts as polylines of (x, altitude, z) points a few metres apart, each including its
        /// carriers' highest point; a cable car line crossing one must pass its cabin floor at least 15 m above it.
        /// </summary>
        public IReadOnlyList<IReadOnlyList<float3>> Cables { get; set; }

        /// <summary>What a base station levelling must keep clear of; null: built from the lifts, buildings, play area and slopes above.</summary>
        public LevellingSite Levelling { get; set; }

        /// <summary>The levelling site to use: <see cref="Levelling"/>, or one made from this site.</summary>
        public LevellingSite LevellingOrDefault() =>
            Levelling ?? new LevellingSite { Lifts = Lifts, Buildings = Buildings, InPlayArea = InPlayArea, OnSlope = OnSlope };
    }

    /// <summary>
    /// A checked cable car line (cable car design §3–§4): stations, towers with their heights, the cabin path, the
    /// footprints and approaches it occupies, the trees and rocks it clears and every issue in check order.
    /// </summary>
    public sealed class CableCarLinePlan
    {
        public CableCarLinePlan(in CableCarType type, float2 basePlatform, float2 topPlatform)
        {
            Type = type;
            Base = basePlatform;
            Top = topPlatform;
            Frame = new LineFrame(basePlatform, topPlatform);
        }

        public CableCarType Type { get; }

        public float2 Base { get; }

        public float2 Top { get; }

        public LineFrame Frame { get; }

        public float HorizontalLength => Frame.HorizontalLength;

        /// <summary>The towers with the heights chosen or given, in order from the base.</summary>
        public List<CableCarTower> Towers { get; } = new List<CableCarTower>();

        /// <summary>The cabin path (null when the line could not be laid: off the map or too short to hold the stations).</summary>
        public CableCarPath Path { get; internal set; }

        /// <summary>Straight distance between the two platforms (m), the length the limits and the price use.</summary>
        public float Length { get; internal set; }

        /// <summary>Top platform above the base platform (m).</summary>
        public float Rise { get; internal set; }

        public OrientedRect BaseFootprint { get; internal set; }

        public OrientedRect TopFootprint { get; internal set; }

        public OrientedRect[] TowerFootprints { get; internal set; } = Array.Empty<OrientedRect>();

        /// <summary>The station approaches, base first.</summary>
        public OrientedRect[] Approaches { get; internal set; } = Array.Empty<OrientedRect>();

        /// <summary>Trees in the footprints and approaches, removed when the line is built.</summary>
        public int[] ClearedTrees { get; internal set; } = Array.Empty<int>();

        /// <summary>Rocks in the footprints and approaches, removed when the line is built (their clearing is in the station price).</summary>
        public int[] ClearedRocks { get; internal set; } = Array.Empty<int>();

        public List<CableCarLineIssue> Issues { get; } = new List<CableCarLineIssue>();

        /// <summary>The base station's levelling when its ground needs one (lift-station-levelling); the top station is never levelled.</summary>
        public List<StationLevellingPlan> Levellings { get; } = new List<StationLevellingPlan>();

        /// <summary>A base levelling planned but refused (its issue says why); the preview draws it in the invalid style.</summary>
        public List<StationLevellingPlan> RefusedLevellings { get; } = new List<StationLevellingPlan>();

        public bool IsValid => Issues.Count == 0;

        /// <summary>Whether the top station would be a summit station (its exit in the summit band of <paramref name="profile"/>).</summary>
        public bool IsSummitStation(MapProfile profile) => Path != null && SummitStations.IsSummitAltitude(Path.TopExitAltitude, profile);

        /// <summary>The ground other lifts must keep clear of once it is built: the station and tower footprints and the approaches.</summary>
        public OrientedRect[] Occupied
        {
            get
            {
                var all = new List<OrientedRect> { BaseFootprint, TopFootprint };
                all.AddRange(TowerFootprints);
                all.AddRange(Approaches);
                return all.ToArray();
            }
        }

        /// <summary>The line's figures at <paramref name="speed"/> m/s (null without a path).</summary>
        public CableCarFigures Figures(float speed) => Path?.Figures(speed);

        /// <summary>The line record to build the cable car on.</summary>
        public CableCarLine Line() => new CableCarLine(Type.Id, Base, Top, Towers);
    }

    /// <summary>
    /// Checks cable car lines (cable-car-line, cable car design §3–§4) in the spec order: on the map, uphill, length,
    /// station and tower ground, span, gradient, bend, clearance, obstacles in the footprints and approaches and
    /// crossings with other lifts. Pure and deterministic; reasons are worded in UI (CableCarLineIssueText).
    /// </summary>
    public static partial class CableCarLineSolver
    {
        /// <summary>Clearance samples along the line (m).</summary>
        public const float SampleStep = 5f;

        /// <summary>Across the line, the ground under the cabins is sampled at these offsets from the centre (m): both tracks and the cabin sides.</summary>
        internal static readonly float[] CrossOffsets = { -8f, -4f, 0f, 4f, 8f };

        /// <summary>Half the width of the strip under the cabins whose trees count for the clearance (m).</summary>
        public const float CabinStripHalf = CableCarLayout.TrackOffset + 2f;

        public const float LengthTolerance = 0.01f;

        /// <summary>Ground sample spacing inside a footprint (m).</summary>
        private const float FootprintStep = 3f;

        // --- the base station on its own ---------------------------------------------------------------------------

        /// <summary>
        /// The base station at <paramref name="basePlatform"/> on its own, before a top station is placed (cable-car-line
        /// "Base station on its own"): on the map, its ground and obstacles in its footprint, for every direction it could
        /// face (eight headings); an issue found in any heading counts once.
        /// </summary>
        public static List<CableCarLineIssue> CheckBase(float2 basePlatform, ITowTerrain terrain, CableCarSite site = null)
        {
            site ??= CableCarSite.None;
            var issues = new List<CableCarLineIssue>();
            for (var k = 0; k < 8; k++)
            {
                math.sincos(math.radians(k * 45f), out var s, out var c);
                var frame = new LineFrame(basePlatform, basePlatform + new float2(s, c));
                var rect = CableCarLine.BaseFootprint(frame);
                if (!OnMap(rect, terrain))
                {
                    issues.Add(new CableCarLineIssue(CableCarIssueKind.OutsideMap, basePlatform, 0f));
                    continue;
                }

                if (site.InPlayArea != null && !AllIn(rect, site.InPlayArea))
                {
                    issues.Add(new CableCarLineIssue(CableCarIssueKind.OutsidePlayArea, basePlatform, 0f));
                }

                LevelBase(issues, null, null, rect, basePlatform, terrain, site);
                Blockers(issues, rect, 0f, terrain, site, null, null);
                if (site.OnSlope != null && site.OnSlope(rect))
                {
                    issues.Add(new CableCarLineIssue(CableCarIssueKind.Slope, basePlatform, 0f));
                }
            }

            var seen = new HashSet<CableCarIssueKind>();
            issues.RemoveAll(i => !seen.Add(i.Kind));
            issues.Sort(Compare);
            return issues;
        }

        /// <summary>
        /// The base station's ground (lift-station-levelling): when <paramref name="footprint"/> fails the base ground
        /// check, plans a levelling of it plus the apron behind it and returns the terrain with it, or adds why it is
        /// refused and returns <paramref name="terrain"/>. Ground that passes is left alone.
        /// </summary>
        internal static ITowTerrain LevelBase(List<CableCarLineIssue> issues, List<StationLevellingPlan> levellings, List<StationLevellingPlan> refusedLevellings,
            in OrientedRect footprint, float2 basePlatform,
            ITowTerrain terrain, CableCarSite site)
        {
            if (GroundOk(footprint, terrain, CableCarLayout.BaseMaxSteepnessDeg, CableCarLayout.BaseMaxHeightRange, false, out _))
            {
                return terrain;
            }

            var levelling = site.LevellingOrDefault();
            var view = new LevelledTowTerrain(terrain);
            var level = view.Plan(footprint, ApronSides.Behind, levelling.Limits);
            var refused = StationLevellingCheck.Issues(level, terrain, levelling);
            if (refused.Count > 0)
            {
                issues.Add(refused[0] == LevellingIssue.TooSteepToLevel
                    ? new CableCarLineIssue(CableCarIssueKind.BaseTooSteepToLevel, basePlatform, 0f, level.DeepestChange, levelling.Limits.MaxDepth)
                    : new CableCarLineIssue(CableCarIssueKind.Levelling, basePlatform, 0f, (float)refused[0]));
                refusedLevellings?.Add(level);
                return terrain;
            }

            view.Add(level);
            levellings?.Add(level);
            return view;
        }

        // --- the whole line ----------------------------------------------------------------------------------------

        /// <summary>
        /// Checks the line from <paramref name="basePlatform"/> to <paramref name="topPlatform"/> with the towers as given
        /// (positions and heights). The issues come in check order.
        /// </summary>
        public static CableCarLinePlan Check(in CableCarType type, float2 basePlatform, float2 topPlatform, IReadOnlyList<CableCarTower> towers,
            ITowTerrain terrain, CableCarSite site = null)
        {
            site ??= CableCarSite.None;
            var plan = new CableCarLinePlan(type, basePlatform, topPlatform);
            var frame = plan.Frame;
            var lh = frame.HorizontalLength;
            plan.BaseFootprint = CableCarLine.BaseFootprint(frame);
            plan.TopFootprint = CableCarLine.TopFootprint(frame, lh);
            plan.Approaches = new[] { CableCarLine.Approach(frame, lh, false), CableCarLine.Approach(frame, lh, true) };

            // On the map: both footprints and the line between them.
            if (!OnMap(plan.BaseFootprint, terrain) || !OnMap(plan.TopFootprint, terrain))
            {
                plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.OutsideMap, OnMap(plan.BaseFootprint, terrain) ? topPlatform : basePlatform,
                    OnMap(plan.BaseFootprint, terrain) ? lh : 0f));
                return plan;
            }

            if (site.InPlayArea != null && (!AllIn(plan.BaseFootprint, site.InPlayArea) || !AllIn(plan.TopFootprint, site.InPlayArea)))
            {
                var topOut = AllIn(plan.BaseFootprint, site.InPlayArea);
                plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.OutsidePlayArea, topOut ? topPlatform : basePlatform, topOut ? lh : 0f));
            }

            // The base station is levelled when its ground fails; the line is checked on the levelled ground.
            terrain = LevelBase(plan.Issues, plan.Levellings, plan.RefusedLevellings, plan.BaseFootprint, basePlatform, terrain, site);

            var baseGround = terrain.AltitudeAt(basePlatform.x, basePlatform.y);
            var topGround = terrain.AltitudeAt(topPlatform.x, topPlatform.y);
            plan.Rise = topGround - baseGround;
            plan.Length = math.sqrt(lh * lh + plan.Rise * plan.Rise);
            if (plan.Rise < CableCarLayout.MinRise)
            {
                plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.NotUphill, topPlatform, lh, plan.Rise, CableCarLayout.MinRise));
            }

            if (plan.Length < type.MinLength - LengthTolerance)
            {
                plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.TooShort, topPlatform, lh, plan.Length, type.MinLength));
            }
            else if (plan.Length > type.MaxLength + LengthTolerance)
            {
                plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.TooLong, topPlatform, lh, plan.Length, type.MaxLength));
            }

            // A line too short to hold the two stations and the approaches cannot be laid.
            if (lh < 2f * CableCarLayout.ApproachLength + 10f)
            {
                plan.Issues.Sort(Compare);
                return plan;
            }

            // Towers: only those between the stations, at least 100 m from them and from each other, at most three.
            var kept = new List<CableCarTower>();
            if (towers != null)
            {
                var sorted = new List<CableCarTower>(towers);
                sorted.Sort((a, b) => a.Along.CompareTo(b.Along));
                foreach (var t in sorted)
                {
                    if (kept.Count < CableCarCatalogue.MaxTowers && t.Along > 0f && t.Along < lh)
                    {
                        kept.Add(t);
                    }
                }
            }

            plan.Towers.AddRange(kept);
            plan.Path = CableCarPath.Build(plan.Line(), terrain);
            plan.TowerFootprints = new OrientedRect[kept.Count];
            for (var i = 0; i < kept.Count; i++)
            {
                plan.TowerFootprints[i] = CableCarLine.TowerFootprint(frame, kept[i].Along);
            }

            // Station and tower ground.
            if (!GroundOk(plan.TopFootprint, terrain, CableCarLayout.TopMaxSteepnessDeg, CableCarLayout.TopMaxHeightRange, true, out var topSteep))
            {
                plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.TopGround, topPlatform, lh, topSteep, CableCarLayout.TopMaxSteepnessDeg));
            }

            for (var i = 0; i < kept.Count; i++)
            {
                var at = frame.ToMap(new float2(0f, kept[i].Along));
                var steep = TowerSteepness(frame, kept[i].Along, terrain);
                var tooClose = TooCloseToSupport(kept, i, lh);
                if (steep > CableCarLayout.TowerMaxSteepnessDeg || tooClose || !OnMapPoint(at, terrain))
                {
                    plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.TowerGround, at, kept[i].Along, steep, CableCarLayout.TowerMaxSteepnessDeg, i + 1));
                }

                if (site.InPlayArea != null && !site.InPlayArea(at))
                {
                    plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.OutsidePlayArea, at, kept[i].Along));
                }
            }

            // Spans, gradient and bends.
            var path = plan.Path;
            var supports = path.Supports;
            for (var k = 0; k < supports.Count - 1; k++)
            {
                var span = supports[k + 1].Along - supports[k].Along;
                if (span > type.MaxSpan + LengthTolerance)
                {
                    var mid = supports[k].Along + span * 0.5f;
                    plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.SpanTooLong, frame.ToMap(new float2(0f, mid)), mid, span, type.MaxSpan));
                }
            }

            var (steepest, steepAt) = Steepest(path);
            if (steepest > type.MaxGradientDeg + 1e-3f)
            {
                plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.TooSteep, frame.ToMap(new float2(0f, steepAt)), steepAt, steepest, type.MaxGradientDeg));
            }

            for (var k = 1; k < supports.Count - 1; k++)
            {
                var bend = math.abs(CableCarSpan.Bend(supports[k - 1].Saddle, supports[k].Along - supports[k - 1].Along, supports[k].Saddle,
                    supports[k + 1].Along - supports[k].Along, supports[k + 1].Saddle));
                if (bend > CableCarLayout.MaxBendDeg + 1e-3f)
                {
                    plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.Bend, frame.ToMap(new float2(0f, supports[k].Along)), supports[k].Along, bend,
                        CableCarLayout.MaxBendDeg, k));
                }
            }

            // Clearance over the ground and the tree crowns outside the approaches.
            var samples = CableCarLineSamples.Build(basePlatform, topPlatform, terrain);
            var (deficit, worst) = samples.WorstClearance(SupportsOf(path));
            if (deficit > 1e-3f)
            {
                plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.Clearance, frame.ToMap(new float2(0f, worst)), worst, deficit,
                    CableCarLayout.GroundClearance));
            }

            // Obstacles in the footprints and the approaches; trees and rocks there are cleared.
            var trees = new SortedSet<int>();
            var rocks = new SortedSet<int>();
            Blockers(plan.Issues, plan.BaseFootprint, 0f, terrain, site, trees, rocks);
            Blockers(plan.Issues, plan.TopFootprint, lh, terrain, site, trees, rocks);
            for (var i = 0; i < plan.TowerFootprints.Length; i++)
            {
                Blockers(plan.Issues, plan.TowerFootprints[i], kept[i].Along, terrain, site, trees, rocks);
            }

            Blockers(plan.Issues, plan.Approaches[0], CableCarLayout.ApproachLength * 0.5f, terrain, site, trees, rocks);
            Blockers(plan.Issues, plan.Approaches[1], lh - CableCarLayout.ApproachLength * 0.5f, terrain, site, trees, rocks);
            if (site.OnSlope != null)
            {
                if (site.OnSlope(plan.BaseFootprint))
                {
                    plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.Slope, basePlatform, 0f));
                }

                if (site.OnSlope(plan.TopFootprint))
                {
                    plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.Slope, topPlatform, lh));
                }

                for (var i = 0; i < plan.TowerFootprints.Length; i++)
                {
                    if (site.OnSlope(plan.TowerFootprints[i]))
                    {
                        plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.Slope, plan.TowerFootprints[i].Centre, kept[i].Along, 0f, 0f, i));
                    }
                }
            }

            plan.ClearedTrees = new int[trees.Count];
            trees.CopyTo(plan.ClearedTrees);
            plan.ClearedRocks = new int[rocks.Count];
            rocks.CopyTo(plan.ClearedRocks);

            // Crossing other lifts' cables.
            if (site.Cables != null)
            {
                foreach (var cable in site.Cables)
                {
                    if (Crossing(path, cable, out var along, out var at))
                    {
                        plan.Issues.Add(new CableCarLineIssue(CableCarIssueKind.OtherLift, at, along));
                    }
                }
            }

            Dedupe(plan.Issues);
            plan.Issues.Sort(Compare);
            return plan;
        }

        /// <summary>Check order first, then from the base up.</summary>
        public static int Compare(CableCarLineIssue a, CableCarLineIssue b)
        {
            var k = a.Kind.CompareTo(b.Kind);
            return k != 0 ? k : a.Along.CompareTo(b.Along);
        }

        private static void Dedupe(List<CableCarLineIssue> issues)
        {
            var seen = new HashSet<(CableCarIssueKind, int, int)>();
            issues.RemoveAll(i => !seen.Add((i.Kind, (int)math.round(i.Along), i.Tower)));
        }

        internal static (float Along, float Saddle)[] SupportsOf(CableCarPath path)
        {
            var s = new (float, float)[path.Supports.Count];
            for (var i = 0; i < s.Length; i++)
            {
                s[i] = path.Supports[i];
            }

            return s;
        }

        /// <summary>Whether a tower is less than 100 m from a station or its neighbour.</summary>
        internal static bool TooCloseToSupport(IReadOnlyList<CableCarTower> towers, int i, float length)
        {
            var a = towers[i].Along;
            var before = i == 0 ? 0f : towers[i - 1].Along;
            var after = i == towers.Count - 1 ? length : towers[i + 1].Along;
            return a - before < CableCarLayout.MinTowerSpacing - 1e-3f || after - a < CableCarLayout.MinTowerSpacing - 1e-3f;
        }

        /// <summary>Steepest gradient of the cabin floor over 10 m (degrees) and where it starts.</summary>
        internal static (float Degrees, float Along) Steepest(CableCarPath path)
        {
            var best = (0f, 0f);
            const float w = CableCarLayout.GradientBaseline;
            var lh = path.Line.HorizontalLength;
            for (var a = 0f; a + w <= lh + 1e-3f; a += 1f)
            {
                var deg = math.degrees(math.atan(math.abs(path.FloorAt(a + w) - path.FloorAt(a)) / w));
                if (deg > best.Item1)
                {
                    best = (deg, a + w * 0.5f);
                }
            }

            return best;
        }

        // --- ground ------------------------------------------------------------------------------------------------

        internal static bool OnMap(in OrientedRect rect, ITowTerrain terrain)
        {
            for (var i = 0; i < 4; i++)
            {
                if (!OnMapPoint(rect.Corner(i), terrain))
                {
                    return false;
                }
            }

            return true;
        }

        internal static bool OnMapPoint(float2 p, ITowTerrain terrain) => p.x >= 0f && p.y >= 0f && p.x <= terrain.Size.x && p.y <= terrain.Size.y;

        private static bool AllIn(in OrientedRect rect, Func<float2, bool> inArea)
        {
            for (var i = 0; i < 4; i++)
            {
                if (!inArea(rect.Corner(i)))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Whether a station's ground is good enough: no steeper than <paramref name="maxDeg"/> anywhere in the
        /// footprint and varying at most <paramref name="maxRange"/> m — around its best-fit plane for the base (as other
        /// stations), top to bottom for the top station on its rock plinth (<paramref name="absoluteRange"/>).
        /// </summary>
        internal static bool GroundOk(in OrientedRect rect, ITowTerrain terrain, float maxDeg, float maxRange, bool absoluteRange, out float steepest)
        {
            var samples = new List<float3>();
            steepest = 0f;
            var lo = float.MaxValue;
            var hi = float.MinValue;
            for (var z = -rect.HalfLength; z <= rect.HalfLength + 1e-3f; z += FootprintStep)
            {
                for (var x = -rect.HalfWidth; x <= rect.HalfWidth + 1e-3f; x += FootprintStep)
                {
                    var p = rect.Centre + rect.AxisX * x + rect.AxisZ * z;
                    var h = terrain.AltitudeAt(p.x, p.y);
                    samples.Add(new float3(x, h, z));
                    lo = math.min(lo, h);
                    hi = math.max(hi, h);
                    steepest = math.max(steepest, terrain.SteepnessAt(p.x, p.y, math.max(terrain.Spacing, 2f)));
                }
            }

            var range = absoluteRange ? hi - lo : TowLineSolver.Unevenness(samples);
            return steepest <= maxDeg + 1e-3f && range <= maxRange + 1e-3f;
        }

        /// <summary>Steepest ground in a tower's 10 × 10 m footprint (degrees).</summary>
        internal static float TowerSteepness(in LineFrame frame, float along, ITowTerrain terrain)
        {
            var steepest = 0f;
            const float h = CableCarLayout.TowerFootprint * 0.5f;
            for (var z = -h; z <= h + 1e-3f; z += h)
            {
                for (var x = -h; x <= h + 1e-3f; x += h)
                {
                    var p = frame.ToMap(new float2(x, along + z));
                    steepest = math.max(steepest, terrain.SteepnessAt(p.x, p.y, math.max(terrain.Spacing, 2f)));
                }
            }

            return steepest;
        }

        // --- obstacles ---------------------------------------------------------------------------------------------

        /// <summary>
        /// Shacks, buildings, the road and other lifts in <paramref name="rect"/> as issues; trees and rocks in it go to
        /// <paramref name="trees"/> and <paramref name="rocks"/> when given (they are cleared, not blockers).
        /// </summary>
        internal static void Blockers(List<CableCarLineIssue> issues, in OrientedRect rect, float along, ITowTerrain terrain, CableCarSite site,
            SortedSet<int> trees, SortedSet<int> rocks)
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

            var shack = false;
            foreach (var o in found)
            {
                switch (o.Kind)
                {
                    case TowObstacleKind.Tree:
                        if (trees != null && rect.Contains(o.Position))
                        {
                            trees.Add(o.Index);
                        }

                        break;
                    case TowObstacleKind.Rock:
                        if (rocks != null && rect.Overlaps(o.Position, o.Radius))
                        {
                            rocks.Add(o.Index);
                        }

                        break;
                    case TowObstacleKind.Shack:
                        if (!shack && rect.Overlaps(o.Position, o.Radius))
                        {
                            shack = true;
                            issues.Add(new CableCarLineIssue(CableCarIssueKind.Shack, o.Position, along));
                        }

                        break;
                }
            }

            if (site.Buildings != null)
            {
                foreach (var b in site.Buildings)
                {
                    math.sincos(math.radians(b.YawDegrees), out var s, out var c);
                    if (rect.Overlaps(new OrientedRect(b.Centre, new float2(s, c), b.SizeM.y * 0.5f, b.SizeM.x * 0.5f)))
                    {
                        issues.Add(new CableCarLineIssue(CableCarIssueKind.Building, b.Centre, along));
                        break;
                    }
                }
            }

            var r = math.length(new float2(rect.HalfLength, rect.HalfWidth));
            if (terrain.RoadWithin(rect.Centre, r))
            {
                for (var z = -rect.HalfLength; z <= rect.HalfLength + 1e-3f; z += 2f)
                {
                    for (var x = -rect.HalfWidth; x <= rect.HalfWidth + 1e-3f; x += 2f)
                    {
                        var p = rect.Centre + rect.AxisX * x + rect.AxisZ * z;
                        if (terrain.RoadWithin(p, 0.5f))
                        {
                            issues.Add(new CableCarLineIssue(CableCarIssueKind.Road, p, along));
                            goto roadDone;
                        }
                    }
                }
            }

            roadDone:
            if (site.Lifts != null)
            {
                foreach (var other in site.Lifts.Occupied)
                {
                    if (rect.Overlaps(other))
                    {
                        issues.Add(new CableCarLineIssue(CableCarIssueKind.OtherLift, other.Centre, along));
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Whether the cabin path crosses <paramref name="cable"/> (seen from above, anywhere between the cabins' outer
        /// sides) with its floor less than 15 m above it; the first such crossing's place.
        /// </summary>
        internal static bool Crossing(CableCarPath path, IReadOnlyList<float3> cable, out float along, out float2 at)
        {
            along = 0f;
            at = default;
            if (cable == null || cable.Count < 2)
            {
                return false;
            }

            var frame = path.Line.Frame;
            var lh = path.Line.HorizontalLength;
            const float half = CabinStripHalf;
            var previous = cable[0];
            var pl = frame.ToLocal(new float2(previous.x, previous.z));
            for (var i = 1; i < cable.Count; i++)
            {
                var next = cable[i];
                var nl = frame.ToLocal(new float2(next.x, next.z));
                // Clip the segment to the strip |x| ≤ half and test the clipped part's ends and its centre-line crossing.
                if ((pl.x < -half && nl.x < -half) || (pl.x > half && nl.x > half))
                {
                    previous = next;
                    pl = nl;
                    continue;
                }

                for (var k = 0; k <= 4; k++)
                {
                    var t = k / 4f;
                    var q = math.lerp(pl, nl, t);
                    if (math.abs(q.x) > half || q.y < 0f || q.y > lh)
                    {
                        continue;
                    }

                    var h = math.lerp(previous.y, next.y, t);
                    if (path.FloorAt(q.y) < h + CableCarLayout.CrossingClearance - 1e-3f)
                    {
                        along = q.y;
                        at = frame.ToMap(new float2(0f, q.y));
                        return true;
                    }
                }

                previous = next;
                pl = nl;
            }

            return false;
        }
    }

    /// <summary>
    /// The ground and tree crowns under a cable car line, sampled once every 5 m (cable car design §3), so the
    /// clearance of many tower layouts can be checked without touching the terrain — also off the main thread. Each
    /// sample holds the altitude the cabin floor must reach there: 15 m over the ground and 5 m over the crowns of the
    /// trees under the cabins, outside the 60 m station approaches.
    /// </summary>
    public sealed class CableCarLineSamples
    {
        private CableCarLineSamples(float length, float[] required)
        {
            Length = length;
            Required = required;
        }

        /// <summary>Horizontal length of the line (m).</summary>
        public float Length { get; }

        /// <summary>Per sample i (at i × 5 m, the last at the top platform): the lowest allowed cabin floor altitude; −∞ inside the approaches.</summary>
        public float[] Required { get; }

        public float AlongOf(int i) => math.min(i * CableCarLineSolver.SampleStep, Length);

        public static CableCarLineSamples Build(float2 basePlatform, float2 topPlatform, ITowTerrain terrain)
        {
            var frame = new LineFrame(basePlatform, topPlatform);
            var lh = frame.HorizontalLength;
            var n = (int)math.ceil(lh / CableCarLineSolver.SampleStep) + 1;
            var required = new float[n];
            for (var i = 0; i < n; i++)
            {
                var along = math.min(i * CableCarLineSolver.SampleStep, lh);
                if (along < CableCarLayout.ApproachLength || along > lh - CableCarLayout.ApproachLength)
                {
                    required[i] = float.NegativeInfinity;
                    continue;
                }

                var ground = float.MinValue;
                foreach (var x in CableCarLineSolver.CrossOffsets)
                {
                    var p = frame.ToMap(new float2(x, along));
                    ground = math.max(ground, terrain.AltitudeAt(p.x, p.y));
                }

                required[i] = ground + CableCarLayout.GroundClearance;
            }

            // Tree crowns under the cabins, binned to the nearest sample.
            var found = new List<TowObstacle>();
            const float piece = 64f;
            for (var a = CableCarLayout.ApproachLength; a < lh - CableCarLayout.ApproachLength; a += piece)
            {
                var b = math.min(a + piece, lh - CableCarLayout.ApproachLength);
                var rect = OrientedRect.FromFrame(frame, a, b, -CableCarLineSolver.CabinStripHalf, CableCarLineSolver.CabinStripHalf);
                var (min, max) = rect.Bounds();
                found.Clear();
                terrain.QueryObstacles(min, max, found);
                foreach (var o in found)
                {
                    if (o.Kind != TowObstacleKind.Tree || !rect.Contains(o.Position))
                    {
                        continue;
                    }

                    var local = frame.ToLocal(o.Position);
                    var i = (int)math.round(local.y / CableCarLineSolver.SampleStep);
                    if (i < 0 || i >= n || float.IsNegativeInfinity(required[i]))
                    {
                        continue;
                    }

                    var crown = terrain.AltitudeAt(o.Position.x, o.Position.y) + CableCarLayout.TreeCrownHeight + CableCarLayout.TreeClearance;
                    required[i] = math.max(required[i], crown);
                }
            }

            return new CableCarLineSamples(lh, required);
        }

        /// <summary>Cabin floor at <paramref name="along"/> for the supports (distance along, saddle altitude).</summary>
        public static float FloorAt((float Along, float Saddle)[] supports, float along)
        {
            for (var k = 0; k < supports.Length - 1; k++)
            {
                if (along <= supports[k + 1].Along || k == supports.Length - 2)
                {
                    var span = supports[k + 1].Along - supports[k].Along;
                    var t = span > 0f ? math.saturate((along - supports[k].Along) / span) : 0f;
                    return CableCarSpan.Rope(supports[k].Saddle, supports[k + 1].Saddle, span, t) - CableCarLayout.Hanger;
                }
            }

            return supports[supports.Length - 1].Saddle - CableCarLayout.Hanger;
        }

        /// <summary>The largest shortfall of the cabin floor below the required altitude (≤ 0: clear) and where.</summary>
        public (float Deficit, float Along) WorstClearance((float Along, float Saddle)[] supports)
        {
            var worst = (float.MinValue, 0f);
            for (var i = 0; i < Required.Length; i++)
            {
                if (float.IsNegativeInfinity(Required[i]))
                {
                    continue;
                }

                var along = AlongOf(i);
                var d = Required[i] - FloorAt(supports, along);
                if (d > worst.Item1)
                {
                    worst = (d, along);
                }
            }

            return worst.Item1 == float.MinValue ? (0f, 0f) : worst;
        }

        /// <summary>The shortfall summed over the samples of span <paramref name="k"/> (0: clear).</summary>
        public float SpanDeficit((float Along, float Saddle)[] supports, int k, out float worstAlong) => SpanDeficit(supports, k, out worstAlong, false);

        /// <summary>Whether span <paramref name="k"/> keeps its clearance everywhere (stops at the first shortfall).</summary>
        public bool SpanClear((float Along, float Saddle)[] supports, int k) => SpanDeficit(supports, k, out _, true) <= 0f;

        private float SpanDeficit((float Along, float Saddle)[] supports, int k, out float worstAlong, bool stopAtFirst)
        {
            var sum = 0f;
            var worst = 0f;
            var a0 = supports[k].Along;
            var span = supports[k + 1].Along - a0;
            var a = supports[k].Saddle;
            var b = supports[k + 1].Saddle;
            worstAlong = a0 + span * 0.5f;
            if (span <= 0f)
            {
                return 0f;
            }

            var inv = 1f / span;
            var sag = CableCarLayout.SagFraction * 4f * span;
            var from = (int)math.ceil(a0 / CableCarLineSolver.SampleStep);
            var to = math.min(Required.Length - 1, (int)math.floor(supports[k + 1].Along / CableCarLineSolver.SampleStep));
            var required = Required;
            for (var i = from; i <= to; i++)
            {
                var r = required[i];
                if (float.IsNegativeInfinity(r))
                {
                    continue;
                }

                var along = math.min(i * CableCarLineSolver.SampleStep, Length);
                var t = (along - a0) * inv;
                var floor = a + (b - a) * t - sag * t * (1f - t) - CableCarLayout.Hanger;
                var d = r - floor;
                if (d > 0f)
                {
                    if (stopAtFirst)
                    {
                        return d;
                    }

                    sum += d;
                    if (d > worst)
                    {
                        worst = d;
                        worstAlong = along;
                    }
                }
            }

            return sum;
        }
    }
}
