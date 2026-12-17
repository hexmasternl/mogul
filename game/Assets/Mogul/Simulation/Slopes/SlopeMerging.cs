using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Slopes
{
    /// <summary>
    /// A built slope a new slope can merge into (slope-junctions "Merge candidate"), with the merge point where the new
    /// centre line first enters its strip and the junction the merge would end in.
    /// </summary>
    public sealed class SlopeMergeCandidate
    {
        public SlopeMergeCandidate(Slope host, float along, float2 mergePoint, float hostDistance, float2 junctionCentre, float junctionDiameter,
            int junctionZoneId)
        {
            Host = host ?? throw new ArgumentNullException(nameof(host));
            Along = along;
            MergePoint = mergePoint;
            HostDistance = hostDistance;
            JunctionCentre = junctionCentre;
            JunctionDiameter = junctionDiameter;
            JunctionZoneId = junctionZoneId;
        }

        /// <summary>The built slope the new slope would join.</summary>
        public Slope Host { get; }

        /// <summary>Distance along the new centre line of the merge point (m).</summary>
        public float Along { get; }

        /// <summary>Where the new centre line first enters the host's strip (map X/Z): marked on the preview.</summary>
        public float2 MergePoint { get; }

        /// <summary>Metres along the host's run, from its official start, of the junction.</summary>
        public float HostDistance { get; }

        /// <summary>The junction zone's centre: on the host's centre line nearest the merge point (or an existing junction's centre).</summary>
        public float2 JunctionCentre { get; }

        public float JunctionDiameter { get; }

        /// <summary>The existing junction zone on the host the merge joins, or 0 for a new junction zone.</summary>
        public int JunctionZoneId { get; }

        /// <summary>The colour of the way on from the junction (slope-junctions "Way-on colour").</summary>
        public Mogul.Simulation.Economy.ResortValue.PisteColour WayOnColour { get; internal set; }
    }

    /// <summary>
    /// Finds the merge candidate of a planned slope (game-play-slope-merging design D2): a built slope ending in the
    /// same zone whose strip the new centre line enters above the built slope's last end section. Walking the new line
    /// from its official start down, the first entry into any such strip wins.
    /// </summary>
    public static class SlopeMerging
    {
        /// <summary>The merge candidate of <paramref name="plan"/>, or null.</summary>
        public static SlopeMergeCandidate Candidate(SlopeNetwork network, SlopePlan plan)
        {
            if (network == null || plan == null || plan.Request.EndZoneId <= 0)
            {
                return null;
            }

            var endZoneId = plan.Request.EndZoneId;
            var hosts = network.SlopesInto(endZoneId);
            if (hosts.Count == 0)
            {
                return null;
            }

            var points = plan.Profile.Points;
            var distances = plan.Profile.Distances;
            var from = plan.Sections.OfficialStart;
            // Only an entry counts: a line that starts beside a host (a shared start zone) must leave its strip first.
            var outside = new bool[hosts.Count];
            for (var i = 0; i < points.Length; i++)
            {
                if (distances[i] < from)
                {
                    continue;
                }

                var p = points[i];
                for (var h = 0; h < hosts.Count; h++)
                {
                    var host = hosts[h];
                    var o = host.Outline;
                    if (p.x < o.Min.x - o.HalfWidth || p.y < o.Min.y - o.HalfWidth || p.x > o.Max.x + o.HalfWidth || p.y > o.Max.y + o.HalfWidth)
                    {
                        outside[h] = true;
                        continue;
                    }

                    var (distance, hostAlong) = o.Nearest(p);
                    if (distance > host.HalfWidth)
                    {
                        outside[h] = true;
                        continue;
                    }

                    if (!outside[h])
                    {
                        continue;
                    }

                    outside[h] = false;

                    // Above the host's last end section the entry is a candidate; lower down, the line is at the bottom of it.
                    var sections = network.SectionsOf(host);
                    if (hostAlong < sections.OfficialStart || hostAlong >= sections.MiddleEnd)
                    {
                        continue;
                    }

                    var candidate = Junction(network, plan, host, distances[i], p, hostAlong - sections.OfficialStart);
                    if (candidate != null)
                    {
                        return candidate;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// The request of <paramref name="request"/> merged into <paramref name="candidate"/> (slope-junctions "Merge point and
        /// junction zone"): the bend points below the merge point are dropped and the slope ends in the junction zone, a
        /// new one on the host or the existing one it joins.
        /// </summary>
        public static SlopeRequest Cut(SlopeRequest request, SlopePlan plan, SlopeMergeCandidate candidate)
        {
            if (request == null || plan == null || candidate == null)
            {
                throw new ArgumentNullException(request == null ? nameof(request) : plan == null ? nameof(plan) : nameof(candidate));
            }

            var kept = new System.Collections.Generic.List<float2>();
            foreach (var bend in request.BendPoints)
            {
                if (plan.Outline.Nearest(bend).Along < candidate.Along)
                {
                    kept.Add(bend);
                }
            }

            return new SlopeRequest(request.StartCentre, request.StartDiameter, candidate.JunctionCentre, candidate.JunctionDiameter, kept, request.Width,
                request.StartZoneId, candidate.JunctionZoneId, candidate.JunctionZoneId > 0 ? 0 : candidate.Host.Id,
                candidate.JunctionZoneId > 0 ? 0f : candidate.HostDistance);
        }

        /// <summary>The host slope a request ends on: the host of its joined junction zone or of its new junction zone, or null.</summary>
        public static Slope HostOf(SlopeNetwork network, SlopeRequest request)
        {
            if (network == null || request == null)
            {
                return null;
            }

            if (request.EndZoneId > 0)
            {
                var zone = network.FindZone(request.EndZoneId);
                return zone != null && zone.IsJunction ? network.FindSlope(zone.HostSlopeId) : null;
            }

            return request.EndHostSlopeId > 0 ? network.FindSlope(request.EndHostSlopeId) : null;
        }

        /// <summary>Metres along the host's run where a request's junction lies (see <see cref="HostOf"/>).</summary>
        public static float HostDistanceOf(SlopeNetwork network, SlopeRequest request)
        {
            if (request.EndZoneId > 0)
            {
                return network.FindZone(request.EndZoneId)?.HostDistance ?? 0f;
            }

            return request.EndHostDistance;
        }

        /// <summary>
        /// The colour a planned slope would have (slope-junctions "Merged slope colour"): its steepness colour, raised to
        /// the way-on colour when it ends on a host.
        /// </summary>
        public static Mogul.Simulation.Economy.ResortValue.PisteColour ColourOf(SlopeNetwork network, SlopePlan plan)
        {
            var colour = plan.Profile.Colour;
            var host = HostOf(network, plan.Request);
            if (host != null)
            {
                var wayOn = network.WayOnColour(host, HostDistanceOf(network, plan.Request));
                if (wayOn > colour)
                {
                    colour = wayOn;
                }
            }

            return colour;
        }

        /// <summary>The junction a merge at <paramref name="along"/> would end in, or null when the merged run would vanish.</summary>
        private static SlopeMergeCandidate Junction(SlopeNetwork network, SlopePlan plan, Slope host, float along, float2 mergePoint, float hostDistance)
        {
            var centre = host.Profile.PointAt(network.HostAlong(host, hostDistance));
            var diameter = SlopeLimits.JunctionDiameter(host.Width);
            var zoneId = 0;
            foreach (var zone in network.JunctionZonesOn(host.Id))
            {
                if (zone.Contains(centre))
                {
                    zoneId = zone.Id;
                    centre = zone.Centre;
                    diameter = zone.Diameter;
                    hostDistance = zone.HostDistance;
                    break;
                }
            }

            // The merged slope needs a run between its start zone and the junction zone.
            if (math.distance(plan.Request.StartCentre, centre) <= plan.Request.StartDiameter * 0.5f + diameter * 0.5f)
            {
                return null;
            }

            return new SlopeMergeCandidate(host, along, mergePoint, hostDistance, centre, diameter, zoneId)
            {
                WayOnColour = network.WayOnColour(host, hostDistance),
            };
        }
    }
}
