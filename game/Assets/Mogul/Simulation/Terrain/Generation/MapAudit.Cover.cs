using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>The terrain-cover checks: forest, treeline, rocks, road, paths and shacks.</summary>
    public static partial class MapAudit
    {
        public const string ForestShare = "Forest share";
        public const string TreeKinds = "Mixed tree kinds";
        public const string Treeline = "Nothing above the treeline";
        public const string ForestThins = "Forest thins out";
        public const string TreeExclusions = "Where trees never grow";
        public const string BoulderAltitude = "More rock up high";
        public const string RockExclusions = "Rocks clear of the valley and roads";
        public const string Outcrops = "Outcrops at rock walls";
        public const string ServiceRoad = "Service road";
        public const string RoadReach = "Road reaches above the treeline";
        public const string RoadGradient = "Road gradient";
        public const string Paths = "Walking paths";
        public const string Shacks = "Mountain shacks";

        /// <summary>Centre distance kept clear of trees around a shack: up to 5 m of building plus the spec's 6 m.</summary>
        public const float ShackClearance = 11f;

        /// <summary>How close a path or branch end must be to the shack or viewpoint it leads to.</summary>
        public const float ArrivalDistance = 15f;

        private static void AddCoverChecks(AuditReport report, AuditSamples s, MapCover cover)
        {
            report.Checks.Add(CheckForestShare(s, cover));
            report.Checks.Add(CheckTreeKinds(cover));
            report.Checks.Add(CheckTreeline(s, cover));
            report.Checks.Add(CheckForestThins(s, cover));
            report.Checks.Add(CheckTreeExclusions(s, cover));
            report.Checks.Add(CheckBoulderAltitude(s, cover));
            report.Checks.Add(CheckRockExclusions(s, cover));
            report.Checks.Add(CheckOutcrops(s, cover));
            report.Checks.Add(CheckServiceRoad(s, cover));
            report.Checks.Add(CheckRoadReach(s, cover));
            report.Checks.Add(CheckRoadGradient(s, cover));
            report.Checks.Add(CheckPaths(cover));
            report.Checks.Add(CheckShacks(s, cover));
        }

        /// <summary>At least 40% of the mountain below the treeline lies in a stand (within 10 m of a tree).</summary>
        public static AuditCheck CheckForestShare(AuditSamples s, MapCover cover)
        {
            var trees = new PointGrid(16f);
            cover.Trees.ForEach(t => trees.Add(t.Position));
            int belt = 0, forest = 0;
            for (var i = 0; i < s.Count; i++)
            {
                if (s.Region[i] != MapRegion.Mountain || s.Altitude[i] >= s.Profile.Treeline)
                {
                    continue;
                }

                belt++;
                if (trees.AnyWithin(s.Position(i), 10f))
                {
                    forest++;
                }
            }

            var share = belt == 0 ? 0f : (float)forest / belt;
            return new AuditCheck(ForestShare, share >= 0.4f, $"{share:P1} of the mountain below {s.Profile.Treeline:0} m is forest (≥ 40%)");
        }

        public static AuditCheck CheckTreeKinds(MapCover cover)
        {
            var total = math.max(1, cover.Trees.Count);
            var shares = new[] { TreeSpecies.Spruce, TreeSpecies.Pine, TreeSpecies.Larch }
                .Select(k => (kind: k, share: (float)cover.Trees.Count(t => t.Species == k) / total)).ToList();
            return new AuditCheck(TreeKinds, cover.Trees.Count > 0 && shares.All(x => x.share >= 0.1f),
                string.Join(", ", shares.Select(x => $"{x.kind} {x.share:P1}")) + $" of {cover.Trees.Count} trees (each ≥ 10%)");
        }

        public static AuditCheck CheckTreeline(AuditSamples s, MapCover cover)
        {
            var above = cover.Trees.Where(t => s.Field.AltitudeAt(t.Position.x, t.Position.y) > s.Profile.Treeline).ToList();
            var highest = cover.Trees.Count == 0 ? 0f : cover.Trees.Max(t => s.Field.AltitudeAt(t.Position.x, t.Position.y));
            return new AuditCheck(Treeline, above.Count == 0,
                $"{above.Count} trees above {s.Profile.Treeline:0} m{(above.Count > 0 ? $", e.g. at {above[0].Position}" : "")}; highest at {highest:0} m");
        }

        public static AuditCheck CheckForestThins(AuditSamples s, MapCover cover)
        {
            var upper = PerHectare(s, cover.Trees.Select(t => t.Position), s.Profile.Treeline - 100f, s.Profile.Treeline);
            var lower = PerHectare(s, cover.Trees.Select(t => t.Position), s.Profile.Treeline - 500f, s.Profile.Treeline - 300f);
            return new AuditCheck(ForestThins, lower > 0f && upper <= lower * 0.5f,
                $"{upper:0.0} trees/ha at {s.Profile.Treeline - 100f:0}–{s.Profile.Treeline:0} m vs {lower:0.0} at {s.Profile.Treeline - 500f:0}–{s.Profile.Treeline - 300f:0} m (≤ half)");
        }

        public static AuditCheck CheckTreeExclusions(AuditSamples s, MapCover cover)
        {
            var tracks = new TrackIndex(cover);
            var shacks = new PointGrid(32f);
            cover.Shacks.ForEach(x => shacks.Add(x.Position));
            var valley = 0;
            var steep = 0;
            var onTrack = 0;
            var nearShack = 0;
            foreach (var tree in cover.Trees)
            {
                var p = tree.Position;
                if (s.Regions.Classify(p.x, p.y) != MapRegion.Mountain)
                {
                    valley++;
                }
                else if (s.Field.SteepnessAt(p.x, p.y) > 40f)
                {
                    steep++;
                }
                else if (tracks.OnTrack(p))
                {
                    onTrack++;
                }
                else if (shacks.AnyWithin(p, ShackClearance))
                {
                    nearShack++;
                }
            }

            return new AuditCheck(TreeExclusions, valley + steep + onTrack + nearShack == 0,
                $"{valley} on the valley or apron, {steep} on ground > 40°, {onTrack} on a road or path, {nearShack} within 6 m of a shack");
        }

        public static AuditCheck CheckBoulderAltitude(AuditSamples s, MapCover cover)
        {
            var boulders = cover.Rocks.Where(r => r.Kind == RockKind.Boulder).Select(r => r.Position).ToList();
            var above = PerHectare(s, boulders, s.Profile.Treeline, float.MaxValue);
            var below = PerHectare(s, boulders, float.MinValue, s.Profile.Treeline);
            return new AuditCheck(BoulderAltitude, above > below,
                $"{above:0.00} boulders/ha above {s.Profile.Treeline:0} m vs {below:0.00} below ({boulders.Count} boulders)");
        }

        public static AuditCheck CheckRockExclusions(AuditSamples s, MapCover cover)
        {
            var tracks = new TrackIndex(cover);
            var valley = cover.Rocks.Count(r => s.Regions.Classify(r.Position.x, r.Position.y) != MapRegion.Mountain);
            var onTrack = cover.Rocks.Count(r => tracks.OnTrack(r.Position));
            return new AuditCheck(RockExclusions, valley + onTrack == 0,
                $"{valley} rocks on the valley or apron, {onTrack} on a road or path, of {cover.Rocks.Count}");
        }

        /// <summary>Every outcrop has a rock wall (≥ 45°) within 20 m.</summary>
        public static AuditCheck CheckOutcrops(AuditSamples s, MapCover cover)
        {
            var outcrops = cover.Rocks.Where(r => r.Kind == RockKind.Outcrop).ToList();
            var away = outcrops.Count(r => !NearWall(s.Field, r.Position, 20f, 45f));
            return new AuditCheck(Outcrops, outcrops.Count > 0 && away == 0, $"{outcrops.Count} outcrops, {away} not at a rock wall");
        }

        /// <summary>5–6 m wide, starts at the valley edge, level across, and a branch reaches a shack.</summary>
        public static AuditCheck CheckServiceRoad(AuditSamples s, MapCover cover)
        {
            var road = cover.Road;
            if (road == null)
            {
                return new AuditCheck(ServiceRoad, false, "no service road");
            }

            var widthOk = road.Width >= 5f && road.Width <= 6f;
            var fromEdge = road.Start.y - s.Regions.ValleyEdgeZ(road.Start.x);
            var startOk = math.abs(fromEdge) <= 30f;
            var crossFall = MaxCrossFallDegrees(s.Field, road);
            var branches = cover.Tracks.Where(t => t.Kind == TrackKind.Road && t != road).ToList();
            var branchOk = branches.Any(b => cover.Shacks.Any(x => math.distance(b.End, x.Position) <= ArrivalDistance));
            return new AuditCheck(ServiceRoad, widthOk && startOk && crossFall <= 3f && branchOk,
                $"{road.Width:0.0} m wide (5–6), starts {fromEdge:0} m from the valley edge (± 30), cross-fall up to {crossFall:0.0}° (≤ 3), " +
                $"{(branchOk ? "a branch reaches a shack" : "no branch reaches a shack")}");
        }

        public static AuditCheck CheckRoadReach(AuditSamples s, MapCover cover)
        {
            var road = cover.Road;
            var top = road == null ? 0f : road.Points.Max(p => s.Field.AltitudeAt(p.x, p.y));
            return new AuditCheck(RoadReach, top > s.Profile.Treeline, $"road tops out at {top:0} m (> {s.Profile.Treeline:0})");
        }

        public static AuditCheck CheckRoadGradient(AuditSamples s, MapCover cover)
        {
            var worst = 0f;
            var at = float2.zero;
            var roads = cover.Tracks.Where(t => t.Kind == TrackKind.Road).ToList();
            foreach (var road in roads)
            {
                var (grade, where) = TrackCarver.SteepestStretch(s.Field, road.Points, 20f);
                if (grade > worst)
                {
                    worst = grade;
                    at = where;
                }
            }

            return new AuditCheck(RoadGradient, roads.Count > 0 && worst <= 0.12f,
                $"steepest 20 m stretch {worst:P1} at ({at.x:0}, {at.y:0}) over {roads.Count} road tracks (≤ 12%)");
        }

        public static AuditCheck CheckPaths(MapCover cover)
        {
            var paths = cover.Tracks.Where(t => t.Kind == TrackKind.Path).ToList();
            var badWidth = paths.Count(p => p.Width < 1.5f || p.Width > 2.5f);
            var nowhere = paths.Count(p => !cover.Shacks.Any(x => math.distance(p.End, x.Position) <= ArrivalDistance)
                                           && !cover.Viewpoints.Any(v => math.distance(p.End, v) <= ArrivalDistance));
            return new AuditCheck(Paths, paths.Count >= 2 && badWidth == 0 && nowhere == 0,
                $"{paths.Count} paths (≥ 2), {badWidth} not 1.5–2.5 m wide, {nowhere} not ending at a shack or viewpoint");
        }

        public static AuditCheck CheckShacks(AuditSamples s, MapCover cover)
        {
            var tracks = new PolylineIndex();
            cover.Tracks.ForEach(t => tracks.Add(t.Points));
            var offMountain = 0;
            var steep = 0;
            var remote = 0;
            foreach (var shack in cover.Shacks)
            {
                var p = shack.Position;
                if (s.Regions.Classify(p.x, p.y) != MapRegion.Mountain)
                {
                    offMountain++;
                }

                if (s.Field.SteepnessAt(p.x, p.y) > 10f)
                {
                    steep++;
                }

                if (float.IsPositiveInfinity(tracks.Distance(p, 15f)))
                {
                    remote++;
                }
            }

            var count = cover.Shacks.Count;
            return new AuditCheck(Shacks, count >= 3 && count <= 6 && offMountain + steep + remote == 0,
                $"{count} shacks (3–6), {offMountain} on the valley or apron, {steep} on ground > 10°, {remote} more than 15 m from a road or path");
        }

        private static float PerHectare(AuditSamples s, IEnumerable<float2> positions, float from, float to)
        {
            var cells = 0;
            for (var i = 0; i < s.Count; i++)
            {
                if (s.Region[i] == MapRegion.Mountain && s.Altitude[i] >= from && s.Altitude[i] < to)
                {
                    cells++;
                }
            }

            var count = positions.Count(p =>
            {
                var a = s.Field.AltitudeAt(p.x, p.y);
                return a >= from && a < to && s.Regions.Classify(p.x, p.y) == MapRegion.Mountain;
            });
            var hectares = cells * s.CellArea / 10000f;
            return hectares <= 0f ? 0f : count / hectares;
        }

        private static bool NearWall(HeightField field, float2 p, float distance, float wallSteepness)
        {
            for (var r = distance / 2f; r <= distance; r += distance / 2f)
            {
                for (var k = 0; k < 8; k++)
                {
                    var angle = k * math.PI / 4f;
                    var q = p + new float2(math.cos(angle), math.sin(angle)) * r;
                    if (field.SteepnessAt(q.x, q.y) >= wallSteepness)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Largest tilt across the road surface, measured every 10 m over its full width.</summary>
        private static float MaxCrossFallDegrees(HeightField field, TerrainTrack road)
        {
            var points = TrackCarver.Resample(road.Points, 10f);
            var worst = 0f;
            for (var i = 1; i < points.Count - 1; i++)
            {
                var along = points[i + 1] - points[i - 1];
                if (math.lengthsq(along) < 1e-6f)
                {
                    continue;
                }

                along = math.normalize(along);
                var across = new float2(-along.y, along.x) * (road.Width * 0.5f);
                var a = field.AltitudeAt(points[i].x + across.x, points[i].y + across.y);
                var b = field.AltitudeAt(points[i].x - across.x, points[i].y - across.y);
                worst = math.max(worst, math.degrees(math.atan(math.abs(a - b) / road.Width)));
            }

            return worst;
        }

        /// <summary>"On a road or path": within half the track's width of its centre line.</summary>
        private sealed class TrackIndex
        {
            private readonly PolylineIndex _roads = new PolylineIndex();
            private readonly PolylineIndex _paths = new PolylineIndex();
            private readonly float _roadHalf;
            private readonly float _pathHalf;

            public TrackIndex(MapCover cover)
            {
                foreach (var track in cover.Tracks)
                {
                    if (track.Kind == TrackKind.Road)
                    {
                        _roads.Add(track.Points);
                        _roadHalf = math.max(_roadHalf, track.Width * 0.5f);
                    }
                    else
                    {
                        _paths.Add(track.Points);
                        _pathHalf = math.max(_pathHalf, track.Width * 0.5f);
                    }
                }
            }

            public bool OnTrack(float2 p) =>
                !float.IsPositiveInfinity(_roads.Distance(p, _roadHalf)) || !float.IsPositiveInfinity(_paths.Distance(p, _pathHalf));
        }
    }
}
