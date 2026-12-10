using System.Collections.Generic;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.Amenities
{
    /// <summary>A place amenities should reach: a lift base station or a slope end zone, and whether it is covered.</summary>
    public readonly struct CoveragePoint
    {
        public CoveragePoint(float2 position, bool liftBase, int refId, string name, bool covered)
        {
            Position = position;
            IsLiftBase = liftBase;
            RefId = refId;
            Name = name;
            Covered = covered;
        }

        public float2 Position { get; }

        /// <summary>True for a lift base station (<see cref="RefId"/> the lift), false for a slope end zone (the zone).</summary>
        public bool IsLiftBase { get; }

        public int RefId { get; }

        public string Name { get; }

        public bool Covered { get; }
    }

    /// <summary>
    /// The 300 m coverage rule (amenity-coverage spec, game-play-guest-amenities design §7): a point is covered for a kind
    /// when a built amenity of that kind stands within 300 m straight-line; toilets also count food and drink venues.
    /// The points of interest are lift base stations and slope end zones.
    /// </summary>
    public static class AmenityCoverage
    {
        public const float RadiusM = AmenityTuning.CoverageRadiusM;

        /// <summary>The places covering <paramref name="kind"/>: the amenities of the kind (and venues for toilets), plus an optional preview.</summary>
        public static List<float2> Sources(AmenityKind kind, IReadOnlyList<VisitorAmenity> amenities, IReadOnlyList<VisitorVenue> venues,
            float2? preview = null)
        {
            var list = new List<float2>();
            if (amenities != null)
            {
                foreach (var a in amenities)
                {
                    if (a.Kind == kind)
                    {
                        list.Add(a.Entrance);
                    }
                }
            }

            if (kind == AmenityKind.Toilets && venues != null)
            {
                foreach (var v in venues)
                {
                    list.Add(v.Position);
                }
            }

            if (preview.HasValue)
            {
                list.Add(preview.Value);
            }

            return list;
        }

        /// <summary>Whether <paramref name="point"/> is within 300 m of one of <paramref name="sources"/>.</summary>
        public static bool Covered(float2 point, IReadOnlyList<float2> sources)
        {
            foreach (var s in sources)
            {
                if (math.distancesq(point, s) <= RadiusM * RadiusM)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The lift base stations (one per lift; gondola legs by group) and slope end zones of <paramref name="network"/>.</summary>
        public static List<CoveragePoint> PointsOfInterest(ResortNetwork network) => Evaluate(network, null);

        /// <summary>The points of interest with whether each is covered by <paramref name="sources"/> (null: none).</summary>
        public static List<CoveragePoint> Evaluate(ResortNetwork network, IReadOnlyList<float2> sources)
        {
            var points = new List<CoveragePoint>();
            if (network == null)
            {
                return points;
            }

            var bases = new SortedDictionary<int, NetworkLift>();
            foreach (var lift in network.Lifts.Values)
            {
                if (!lift.Down && lift.FromStation == 0)
                {
                    bases[lift.GroupId >= 0 ? lift.GroupId : lift.Id] = lift;
                }
            }

            foreach (var pair in bases)
            {
                var p = pair.Value.Entrance;
                points.Add(new CoveragePoint(p, true, pair.Key, pair.Value.Name, sources != null && Covered(p, sources)));
            }

            var ends = new SortedSet<int>();
            foreach (var e in network.Edges)
            {
                if (e.Kind == NetworkEdgeKind.Slope && network.Node(e.To) is { Kind: NetworkNodeKind.Zone } zone)
                {
                    ends.Add(e.To);
                }
            }

            foreach (var index in ends)
            {
                var zone = network.Nodes[index];
                points.Add(new CoveragePoint(zone.Position, false, zone.RefId, zone.Name, sources != null && Covered(zone.Position, sources)));
            }

            return points;
        }

        /// <summary>The share of points of interest covered for <paramref name="kind"/> in <paramref name="world"/>, 0–100; 0 without points.</summary>
        public static float SharePercent(AmenityKind kind, IVisitorWorld world)
        {
            var points = Evaluate(world?.Network, Sources(kind, (world as IAmenityWorld)?.Amenities, world?.Venues));
            if (points.Count == 0)
            {
                return 0f;
            }

            var covered = 0;
            foreach (var p in points)
            {
                covered += p.Covered ? 1 : 0;
            }

            return 100f * covered / points.Count;
        }
    }
}
