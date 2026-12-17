using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Slopes;
using Unity.Mathematics;

namespace Mogul.Simulation.Session
{
    /// <summary>The slope network of a game (game-play-slope-creator design §2–§4).</summary>
    public sealed partial class GameSession
    {
        /// <summary>The built slopes and their zones, with the lifts each zone connects to.</summary>
        public SlopeNetwork SlopeNetwork { get; } = new SlopeNetwork();

        /// <summary>The top exits and base entrances of every built lift, with their names (design §4).</summary>
        public List<LiftEnds> LiftEnds() => Mogul.Simulation.Slopes.LiftEnds.Of(Lifts);

        /// <summary>
        /// Connects every slope zone to the lifts whose exit or entrance lies inside it. Runs when a lift or slope is
        /// built and after loading, so a lift built after a slope connects too.
        /// </summary>
        public void ConnectSlopeZones() => SlopeNetwork.Connect(LiftEnds());

        /// <summary>Raised after a slope was built and added to <see cref="SlopeNetwork"/>.</summary>
        public event System.Action<Slope> SlopeBuilt;

        /// <summary>Plans a slope on the current ground against this game's obstacles and play area; changes nothing.</summary>
        public SlopePlan PlanSlope(SlopeRequest request, float sampleStep = SlopeLimits.SampleStep) =>
            SlopePlanner.Plan(RequireField(), request, new SessionSlopeObstacles(this), InPlayArea, sampleStep, WayOnReachesLift(request));

        /// <summary>
        /// The piste area a planned slope prepares (game-play-piste-lift-connections design §4): its strip, the zones it
        /// builds itself (a joined zone was built by an earlier slope) and the lift ground in it that keeps its height.
        /// </summary>
        public SlopeArea SlopeAreaOf(SlopePlan plan)
        {
            var zones = new List<(float2, float)>();
            if (plan.Request.StartZoneId <= 0 || SlopeNetwork.FindZone(plan.Request.StartZoneId) == null)
            {
                zones.Add((plan.Request.StartCentre, plan.Request.StartDiameter * 0.5f));
            }

            if (plan.Request.EndZoneId <= 0 || SlopeNetwork.FindZone(plan.Request.EndZoneId) == null)
            {
                zones.Add((plan.Request.EndCentre, plan.Request.EndDiameter * 0.5f));
            }

            var obstacles = new SessionSlopeObstacles(this);
            var fixedGround = new List<OrientedRect>(obstacles.TowLiftParts());
            fixedGround.AddRange(obstacles.AerialLiftParts());
            fixedGround.AddRange(obstacles.BuildingGround());

            // A merged slope does not clear, charge or smooth piste ground already built (game-play-slope-merging design D5).
            List<SlopeOutline> builtStrips = null;
            List<(float2, float)> builtZones = null;
            if (SlopeMerging.HostOf(SlopeNetwork, plan.Request) != null)
            {
                builtStrips = new List<SlopeOutline>();
                foreach (var slope in SlopeNetwork.Slopes)
                {
                    builtStrips.Add(slope.Outline);
                }

                builtZones = new List<(float2, float)>();
                foreach (var zone in SlopeNetwork.Zones)
                {
                    builtZones.Add((zone.Centre, zone.Radius));
                }
            }

            return new SlopeArea(plan.Outline, zones, fixedGround, builtStrips, builtZones);
        }

        /// <summary>
        /// Whether the way on from the end of a request reaches a lift entrance: for a slope ending on a host, the end zone
        /// of the host (followed through hosts that are merged themselves) holds a lift's base-station entrance.
        /// </summary>
        public bool WayOnReachesLift(SlopeRequest request)
        {
            var host = SlopeMerging.HostOf(SlopeNetwork, request);
            var obstacles = new SessionSlopeObstacles(this);
            for (var depth = 0; host != null && depth < 32; depth++)
            {
                var zone = SlopeNetwork.FindZone(host.EndZoneId);
                if (zone == null)
                {
                    return false;
                }

                if (obstacles.HasLiftEntrance(zone.Centre, zone.Diameter))
                {
                    return true;
                }

                host = zone.IsJunction ? SlopeNetwork.FindSlope(zone.HostSlopeId) : null;
            }

            return false;
        }

        /// <summary>The standing trees and rocks (cover indices, ascending) whose base lies on a strip.</summary>
        public (int[] Trees, int[] Rocks) CoverToClear(SlopeOutline outline) => CoverToClear(new SlopeArea(outline));

        /// <summary>The standing trees and rocks (cover indices, ascending) whose base lies inside <paramref name="outline"/> (strip and zones).</summary>
        public (int[] Trees, int[] Rocks) CoverToClear(SlopeArea outline)
        {
            var trees = new List<int>();
            if (Trees != null)
            {
                var candidates = new List<int>();
                Trees.Query(outline.Min, outline.Max, candidates);
                foreach (var i in candidates)
                {
                    if (!_removedTrees.Contains(i) && outline.Contains(Trees.Position(i)))
                    {
                        trees.Add(i);
                    }
                }
            }

            var rocks = new List<int>();
            if (Cover != null)
            {
                for (var i = 0; i < Cover.Rocks.Count; i++)
                {
                    var p = Cover.Rocks[i].Position;
                    if (!_removedRocks.Contains(i) && p.x >= outline.Min.x && p.y >= outline.Min.y && p.x <= outline.Max.x && p.y <= outline.Max.y
                        && outline.Contains(p))
                    {
                        rocks.Add(i);
                    }
                }
            }

            trees.Sort();
            return (trees.ToArray(), rocks.ToArray());
        }

        /// <summary>
        /// The light smoothing a slope gets (design §5), checked on the smoothed ground: when it would change the
        /// slope's colour it is halved, then halved again, then dropped, so the colour shown stays the colour built.
        /// </summary>
        public SlopeSmoothingPlan PlanSlopeSmoothing(SlopePlan plan) => PlanSlopeSmoothing(plan, SlopeAreaOf(plan));

        /// <summary>The light smoothing of <paramref name="area"/>, halved until it keeps the colour (see above).</summary>
        public SlopeSmoothingPlan PlanSlopeSmoothing(SlopePlan plan, SlopeArea area)
        {
            var field = RequireField();
            foreach (var scale in new[] { 1f, 0.5f, 0.25f })
            {
                var smoothing = SlopeSmoothing.Plan(field, area, scale);
                if (smoothing.IsEmpty || ColourAfter(plan.Profile, smoothing, field) == plan.Profile.Colour)
                {
                    return smoothing;
                }
            }

            return SlopeSmoothingPlan.None;
        }

        /// <summary>Plans a slope and works out what building it clears, smooths and costs (the preview's figures).</summary>
        public SlopeEstimate EstimateSlope(SlopeRequest request)
        {
            var plan = PlanSlope(request);
            var area = SlopeAreaOf(plan);
            var (trees, rocks) = CoverToClear(area);
            var smoothing = PlanSlopeSmoothing(plan, area);
            var quote = Costs.QuoteSlope(plan.Length, trees.Length, rocks.Length, smoothing.ReshapedArea, smoothing.EarthMoved);
            return new SlopeEstimate(plan, trees, rocks, smoothing, quote, SlopeMerging.Candidate(SlopeNetwork, plan));
        }

        /// <summary>
        /// Builds a slope (design §6, slope-network): estimates it again on the current ground, refuses an invalid,
        /// unaffordable or re-priced one, then charges, smooths the ground, removes the trees and rocks inside the
        /// outline, adds the zones and slope to the network and reconnects the lifts.
        /// </summary>
        /// <param name="quote">The price the tool showed; the build is refused when it no longer matches. Null: charge the price at build time.</param>
        public SlopeBuildResult BuildSlope(SlopeRequest request, Mogul.Simulation.Economy.Quote quote = null)
        {
            var fresh = EstimateSlope(request);
            if (!fresh.Plan.IsValid)
            {
                return new SlopeBuildResult(fresh, null, default);
            }

            var paid = ChargeBuild(fresh.Quote, quote);
            if (!paid.IsOk)
            {
                return new SlopeBuildResult(fresh, null, paid);
            }

            var field = RequireField();
            if (!fresh.Smoothing.IsEmpty)
            {
                RememberBase(fresh.Smoothing.Region);
                fresh.Smoothing.ApplyTo(field);
                RoundToCentimetres(fresh.Smoothing.Region);
            }

            foreach (var t in fresh.Trees)
            {
                _removedTrees.Add(t);
            }

            foreach (var r in fresh.Rocks)
            {
                _removedRocks.Add(r);
            }

            var start = (request.StartZoneId > 0 ? SlopeNetwork.FindZone(request.StartZoneId) : null)
                        ?? SlopeNetwork.AddZone(request.StartCentre, request.StartDiameter);
            var endHost = request.EndZoneId <= 0 && request.EndHostSlopeId > 0 ? SlopeNetwork.FindSlope(request.EndHostSlopeId) : null;
            var end = (request.EndZoneId > 0 ? SlopeNetwork.FindZone(request.EndZoneId) : null)
                      ?? (endHost != null ? SlopeNetwork.AddJunctionZone(endHost, request.EndHostDistance) : null)
                      ?? SlopeNetwork.AddZone(request.EndCentre, request.EndDiameter);
            var slope = new Slope(SlopeNetwork.NextSlopeId, start.Id, end.Id, fresh.Plan.ControlPoints, request.Width, field);
            slope.RecordBuiltOn(Mogul.Simulation.Time.GameCalendar.DayIndexAt(Calendar.GameSeconds));
            SlopeNetwork.AddSlope(slope);
            BuildDates.Record(new Mogul.Simulation.Structures.StructureRef(Mogul.Simulation.Structures.StructureKind.Slope, slope.Id), Calendar.GameSeconds);
            _pendingBuildValueTaler = 0;
            _pendingBuildCostTaler = 0; // a slope refunds nothing, so it carries no build value or collateral (game-play-demolish-move-structures 1.1)
            Grooming.Track(slope);
            if (!fresh.Smoothing.IsEmpty)
            {
                foreach (var other in SlopeNetwork.Slopes)
                {
                    if (other != slope)
                    {
                        other.Refresh(field);
                    }
                }

                TerrainEdited?.Invoke(fresh.Smoothing.Region);
            }

            ConnectSlopeZones();
            if (fresh.Trees.Length > 0)
            {
                TreesCleared?.Invoke(fresh.Trees);
            }

            if (fresh.Rocks.Length > 0)
            {
                RocksCleared?.Invoke(fresh.Rocks);
            }

            SlopeBuilt?.Invoke(slope);
            return new SlopeBuildResult(fresh, slope, paid);
        }

        private static Mogul.Simulation.Economy.ResortValue.PisteColour ColourAfter(SlopeProfile profile, SlopeSmoothingPlan smoothing,
            Mogul.Simulation.Terrain.HeightField field)
        {
            var heights = new float[profile.Points.Length];
            for (var i = 0; i < heights.Length; i++)
            {
                heights[i] = smoothing.AltitudeAfter(field, profile.Points[i].x, profile.Points[i].y);
            }

            return SlopeProfile.FromPoints(profile.Points, heights).Colour;
        }

        /// <summary>
        /// Whether a rectangle overlaps any built slope's outline, strip or zone (slope-network "Slopes block other
        /// buildings"). Lift tools use <see cref="SlopeInTheWay"/> instead.
        /// </summary>
        public bool OnSlope(in OrientedRect rect)
        {
            foreach (var slope in SlopeNetwork.Slopes)
            {
                if (slope.Outline.FirstOverlap(rect) >= 0f)
                {
                    return true;
                }
            }

            foreach (var zone in SlopeNetwork.Zones)
            {
                if (rect.Overlaps(zone.Centre, zone.Radius))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether a building footprint overlaps any built slope's strip or zones.</summary>
        public bool OnSlope(in BuildingFootprint footprint) => OnSlope(Mogul.Simulation.Lifts.Gondola.GondolaLineChecker.AsRect(footprint));

        /// <summary>
        /// Whether a lift part comes within <paramref name="clearance"/> of a built slope's middle section (slope-network
        /// "Lifts built later respect slopes"). Lift parts in zones and end sections are fine.
        /// </summary>
        public bool SlopeInTheWay(in OrientedRect rect, float clearance) => SlopeNetwork.BreachesMiddle(rect, clearance);

        /// <summary>
        /// The first station or tower of a chairlift or detachable line within 5 m of a built slope's middle section
        /// (slope-network "Lifts built later respect slopes"), or null; the cable between towers may pass over slopes.
        /// </summary>
        public OrientedRect? CableLiftSlopeBreach(Mogul.Simulation.Lifts.Cable.CableLiftLine line)
        {
            var parts = new List<OrientedRect>();
            SessionSlopeObstacles.AddCableLift(parts, line);
            foreach (var part in parts)
            {
                if (SlopeInTheWay(part, SlopeLimits.AerialClearance))
                {
                    return part;
                }
            }

            return null;
        }

        /// <summary>
        /// "A slope is in the way." (tow-lift-line "Slope clearance"): a station footprint or the track corridor within
        /// 10 m of a built slope's middle section. The mark sits on the lift line level with the breach.
        /// </summary>
        private void AddTowSlopeIssue(Mogul.Simulation.Lifts.Tow.TowLinePlan plan, float2 basePosition, float2 topPosition)
        {
            foreach (var part in new[] { plan.BaseFootprint, plan.Corridor, plan.TopFootprint })
            {
                var slope = SlopeNetwork.MiddleBreach(part, SlopeLimits.TowClearance, out var along);
                if (slope == null)
                {
                    continue;
                }

                var dir = math.normalizesafe(topPosition - basePosition);
                var at = slope.Profile.PointAt(along);
                var distance = math.clamp(math.dot(at - basePosition, dir), 0f, math.distance(basePosition, topPosition));
                plan.Issues.Add(new Mogul.Simulation.Lifts.Tow.TowLineIssue(Mogul.Simulation.Lifts.Tow.TowLineIssueKind.Slope, basePosition + dir * distance,
                    distance));
                return;
            }
        }

        /// <summary>Whether a rectangle given by its four corners in order overlaps any built slope.</summary>
        public bool OnSlope(float2[] corners)
        {
            if (corners == null || corners.Length < 4 || SlopeNetwork.Slopes.Count == 0)
            {
                return false;
            }

            var centre = (corners[0] + corners[1] + corners[2] + corners[3]) * 0.25f;
            var along = corners[3] - corners[0];
            var across = corners[1] - corners[0];
            return OnSlope(new OrientedRect(centre, along, math.length(along) * 0.5f, math.length(across) * 0.5f));
        }
    }
}
