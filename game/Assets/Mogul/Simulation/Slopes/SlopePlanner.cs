using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>Why a slope cannot be built (slope-creator "Invalid slopes cannot be confirmed"), in the order they are shown.</summary>
    public enum SlopeIssueKind
    {
        EndNotLower,
        Uphill,
        TooSteep,
        BuildingInTheWay,
        LiftTooClose,
        TowTooClose,
        OutsidePlayArea,
    }

    /// <summary>Things worth knowing that still allow Confirm (slope-creator "Warnings that allow Confirm").</summary>
    public enum SlopeWarningKind
    {
        DeadEnd,
        LongFlat,
    }

    /// <summary>One failed check with the distance along the centre line where it is (for the marker on the strip).</summary>
    public readonly struct SlopeIssue
    {
        public SlopeIssue(SlopeIssueKind kind, float along)
        {
            Kind = kind;
            Along = along;
        }

        public SlopeIssueKind Kind { get; }

        /// <summary>Distance along the centre line (m).</summary>
        public float Along { get; }

        public string Text => SlopeTexts.Issue(Kind);
    }

    /// <summary>The player-facing texts of slope issues and warnings.</summary>
    public static class SlopeTexts
    {
        public static string Issue(SlopeIssueKind kind) => kind switch
        {
            SlopeIssueKind.EndNotLower => "The end must be lower than the start.",
            SlopeIssueKind.Uphill => "The slope cannot go uphill.",
            SlopeIssueKind.TooSteep => "The slope is steeper than 38° somewhere.",
            SlopeIssueKind.BuildingInTheWay => "The slope crosses a building.",
            SlopeIssueKind.TowTooClose => "The slope comes too close to a tow lift.",
            SlopeIssueKind.LiftTooClose => "The slope comes too close to a lift station or tower.",
            SlopeIssueKind.OutsidePlayArea => "The slope leaves the play area.",
            _ => kind.ToString(),
        };

        public static string Warning(SlopeWarningKind kind) => kind switch
        {
            SlopeWarningKind.DeadEnd => "Dead end: no lift at the bottom",
            SlopeWarningKind.LongFlat => "Long flat stretch",
            _ => kind.ToString(),
        };
    }

    /// <summary>
    /// What the player asks for (design §2): the start and end zones (new ones, or existing ones joined by id), the
    /// bend points between them and one width.
    /// </summary>
    public sealed class SlopeRequest
    {
        public SlopeRequest(float2 startCentre, float startDiameter, float2 endCentre, float endDiameter, IReadOnlyList<float2> bendPoints = null,
            float width = SlopeLimits.WidthDefault, int startZoneId = 0, int endZoneId = 0, int endHostSlopeId = 0, float endHostDistance = 0f)
        {
            EndHostSlopeId = endHostSlopeId;
            EndHostDistance = endHostDistance;
            StartCentre = startCentre;
            StartDiameter = startDiameter;
            EndCentre = endCentre;
            EndDiameter = endDiameter;
            BendPoints = bendPoints ?? Array.Empty<float2>();
            Width = width;
            StartZoneId = startZoneId;
            EndZoneId = endZoneId;
        }

        public float2 StartCentre { get; }

        public float StartDiameter { get; }

        public float2 EndCentre { get; }

        public float EndDiameter { get; }

        public IReadOnlyList<float2> BendPoints { get; }

        public float Width { get; }

        /// <summary>An existing zone the slope starts in (0: a new zone).</summary>
        public int StartZoneId { get; }

        /// <summary>An existing zone the slope ends in (0: a new zone).</summary>
        public int EndZoneId { get; }

        /// <summary>
        /// For a merged slope whose end zone is a new junction zone (<see cref="EndZoneId"/> 0): the built slope it lies on;
        /// 0 otherwise (game-play-slope-merging design D2).
        /// </summary>
        public int EndHostSlopeId { get; }

        /// <summary>Metres along the host's run of the new junction zone (with <see cref="EndHostSlopeId"/>).</summary>
        public float EndHostDistance { get; }

        /// <summary>Start centre, bend points, end centre.</summary>
        public float2[] ControlPoints()
        {
            var points = new float2[BendPoints.Count + 2];
            points[0] = StartCentre;
            for (var i = 0; i < BendPoints.Count; i++)
            {
                points[i + 1] = BendPoints[i];
            }

            points[points.Length - 1] = EndCentre;
            return points;
        }
    }

    /// <summary>What can stand in a slope's way; the session implements it, tests substitute their own.</summary>
    public interface ISlopeObstacles
    {
        /// <summary>Distance along the line where the strip first covers a building (shack, apartment, hotel, service building), or −1.</summary>
        float BuildingInTheWay(SlopeOutline outline);

        /// <summary>
        /// The ground of every tow lift a slope's middle section must keep <see cref="SlopeLimits.TowClearance"/> from:
        /// station footprints and track corridors.
        /// </summary>
        IReadOnlyList<OrientedRect> TowLiftParts();

        /// <summary>
        /// The station and tower footprints of every aerial lift (chairlift, detachable, gondola, cable car) a slope's
        /// middle section must keep <see cref="SlopeLimits.AerialClearance"/> from. Cables are not parts: passing under
        /// them is allowed.
        /// </summary>
        IReadOnlyList<OrientedRect> AerialLiftParts();

        /// <summary>Whether a zone at <paramref name="centre"/> of <paramref name="diameter"/> holds a lift's base-station entrance.</summary>
        bool HasLiftEntrance(float2 centre, float diameter);
    }

    /// <summary>A planned slope: its line, profile, outline, issues and warnings. Planning changes nothing.</summary>
    public sealed class SlopePlan
    {
        internal SlopePlan(SlopeRequest request, float2[] controlPoints, SlopeProfile profile, SlopeOutline outline, SlopeSections sections, IReadOnlyList<SlopeIssue> issues,
            IReadOnlyList<SlopeWarningKind> warnings, float longFlatAt)
        {
            Request = request;
            ControlPoints = controlPoints;
            Profile = profile;
            Outline = outline;
            Sections = sections;
            Issues = issues;
            Warnings = warnings;
            LongFlatAt = longFlatAt;
        }

        public SlopeRequest Request { get; }

        public float2[] ControlPoints { get; }

        public SlopeProfile Profile { get; }

        public SlopeOutline Outline { get; }

        /// <summary>The official points and the end and middle sections (game-play-piste-lift-connections design §1).</summary>
        public SlopeSections Sections { get; }

        public IReadOnlyList<SlopeIssue> Issues { get; }

        public IReadOnlyList<SlopeWarningKind> Warnings { get; }

        /// <summary>Where the long flat stretch starts (m along), or −1.</summary>
        public float LongFlatAt { get; }

        public bool IsValid => Issues.Count == 0;

        public float Length => Profile.Length;

        public float Width => Request.Width;

        public bool Has(SlopeIssueKind kind)
        {
            foreach (var issue in Issues)
            {
                if (issue.Kind == kind)
                {
                    return true;
                }
            }

            return false;
        }

        public bool Has(SlopeWarningKind kind)
        {
            foreach (var w in Warnings)
            {
                if (w == kind)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Plans a slope (design §2–§3): samples and drapes the centre line, measures it and checks it against the
    /// ground, the obstacles and the play area. Pure apart from the obstacle and play-area queries.
    /// </summary>
    public static class SlopePlanner
    {
        /// <summary>Spacing of the play-area checks along the strip's edges (m).</summary>
        public const float EdgeCheckStep = 5f;

        public static SlopePlan Plan(HeightField field, SlopeRequest request, ISlopeObstacles obstacles, Func<float2, bool> inPlayArea,
            float sampleStep = SlopeLimits.SampleStep, bool wayOnReachesLift = false)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            var controls = request.ControlPoints();
            var profile = SlopeProfile.Measure(controls, field, sampleStep);
            var outline = new SlopeOutline(Decimate(profile.Points, EdgeCheckStep), request.Width * 0.5f);
            var sections = SlopeSections.Of(profile, request.StartCentre, request.StartDiameter, request.EndCentre, request.EndDiameter);
            var issues = new List<SlopeIssue>();

            if (field.AltitudeAt(request.EndCentre.x, request.EndCentre.y) >= field.AltitudeAt(request.StartCentre.x, request.StartCentre.y))
            {
                issues.Add(new SlopeIssue(SlopeIssueKind.EndNotLower, profile.Length));
            }

            var uphill = profile.FirstUphill();
            if (uphill >= 0f)
            {
                issues.Add(new SlopeIssue(SlopeIssueKind.Uphill, uphill));
            }

            var steep = profile.FirstTooSteep();
            if (steep >= 0)
            {
                issues.Add(new SlopeIssue(SlopeIssueKind.TooSteep, profile.Segments[steep].Middle));
            }

            if (obstacles != null)
            {
                // Only the strip is checked: zones gather skiers at lifts, where pass offices, lockers and toilets belong.
                Add(issues, SlopeIssueKind.BuildingInTheWay, obstacles.BuildingInTheWay(outline));
                Add(issues, SlopeIssueKind.LiftTooClose, FirstMiddleBreach(outline, sections, obstacles.AerialLiftParts(), SlopeLimits.AerialClearance));
                Add(issues, SlopeIssueKind.TowTooClose, FirstMiddleBreach(outline, sections, obstacles.TowLiftParts(), SlopeLimits.TowClearance));
            }

            Add(issues, SlopeIssueKind.OutsidePlayArea, Earliest(FirstOutside(profile, request.Width * 0.5f, field, inPlayArea),
                ZoneOutside(request.StartCentre, request.StartDiameter * 0.5f, field, inPlayArea) ? 0f : -1f,
                ZoneOutside(request.EndCentre, request.EndDiameter * 0.5f, field, inPlayArea) ? profile.Length : -1f));

            var warnings = new List<SlopeWarningKind>();
            // A merged slope whose way on reaches a lift is no dead end (slope-creator "Merged preview").
            if (obstacles != null && !wayOnReachesLift && !obstacles.HasLiftEntrance(request.EndCentre, request.EndDiameter))
            {
                warnings.Add(SlopeWarningKind.DeadEnd);
            }

            var flat = profile.FirstLongFlat();
            if (flat >= 0f)
            {
                warnings.Add(SlopeWarningKind.LongFlat);
            }

            return new SlopePlan(request, controls, profile, outline, sections, issues, warnings, flat);
        }

        /// <summary>
        /// The first distance along the line where the strip's middle section, widened by <paramref name="clearance"/>,
        /// overlaps one of <paramref name="parts"/>, or −1. Overlaps in zones and end sections do not count.
        /// </summary>
        public static float FirstMiddleBreach(SlopeOutline outline, SlopeSections sections, IReadOnlyList<OrientedRect> parts, float clearance)
        {
            var first = -1f;
            if (parts == null || sections.MiddleLength <= 0f)
            {
                return first;
            }

            foreach (var part in parts)
            {
                var at = outline.FirstOverlap(part, clearance, sections.MiddleStart, sections.MiddleEnd);
                if (at >= 0f && (first < 0f || at < first))
                {
                    first = at;
                }
            }

            return first;
        }

        private static void Add(List<SlopeIssue> issues, SlopeIssueKind kind, float along)
        {
            if (along >= 0f)
            {
                issues.Add(new SlopeIssue(kind, along));
            }
        }

        /// <summary>The first distance where the centre or an edge of the strip leaves the map or the play area, or −1.</summary>
        private static float FirstOutside(SlopeProfile profile, float halfWidth, HeightField field, Func<float2, bool> inPlayArea)
        {
            for (var d = 0f; d <= profile.Length + 1e-3f; d += EdgeCheckStep)
            {
                var along = math.min(d, profile.Length);
                var p = profile.PointAt(along);
                var ahead = profile.PointAt(math.min(profile.Length, along + 1f)) - profile.PointAt(math.max(0f, along - 1f));
                var normal = math.normalizesafe(new float2(ahead.y, -ahead.x));
                if (Outside(p, field, inPlayArea) || Outside(p + normal * halfWidth, field, inPlayArea) || Outside(p - normal * halfWidth, field, inPlayArea))
                {
                    return along;
                }
            }

            return -1f;
        }

        private static bool Outside(float2 p, HeightField field, Func<float2, bool> inPlayArea) =>
            p.x < 0f || p.y < 0f || p.x > field.WidthMetres || p.y > field.DepthMetres || (inPlayArea != null && !inPlayArea(p));

        /// <summary>The smallest of the distances that are not −1, or −1.</summary>
        private static float Earliest(params float[] alongs)
        {
            var first = -1f;
            foreach (var a in alongs)
            {
                if (a >= 0f && (first < 0f || a < first))
                {
                    first = a;
                }
            }

            return first;
        }

        /// <summary>Whether a zone's centre or a point of its edge (about every 5 m) leaves the map or the play area.</summary>
        private static bool ZoneOutside(float2 centre, float radius, HeightField field, Func<float2, bool> inPlayArea)
        {
            if (Outside(centre, field, inPlayArea))
            {
                return true;
            }

            var count = math.max(8, (int)math.ceil(2f * math.PI * radius / EdgeCheckStep));
            for (var i = 0; i < count; i++)
            {
                math.sincos(2f * math.PI * i / count, out var s, out var c);
                if (Outside(centre + new float2(c, s) * radius, field, inPlayArea))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Every point about <paramref name="step"/> m apart, keeping the first and last.</summary>
        internal static float2[] Decimate(float2[] points, float step)
        {
            var kept = new List<float2> { points[0] };
            var walked = 0f;
            for (var i = 1; i < points.Length - 1; i++)
            {
                walked += math.distance(points[i - 1], points[i]);
                if (walked >= step - 1e-3f)
                {
                    kept.Add(points[i]);
                    walked = 0f;
                }
            }

            kept.Add(points[points.Length - 1]);
            return kept.ToArray();
        }
    }
}
