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

            return new SlopeMergeCandidate(host, along, mergePoint, hostDistance, centre, diameter, zoneId);
        }
    }
}
