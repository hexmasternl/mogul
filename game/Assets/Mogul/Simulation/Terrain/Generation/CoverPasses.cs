using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Terrain.Generation
{
    /// <summary>
    /// Man-made cover (design §3 passes 8–10): the service road, the shacks with their levelled pads,
    /// the road branch and the walking paths.
    /// </summary>
    internal static class CoverPasses
    {
        /// <summary>Pass 8: a switchback road from the valley edge to above the treeline.</summary>
        public static void ServiceRoad(GeneratedMap map)
        {
            var s = map.Settings;
            var field = map.Heights;
            var planner = new PathPlanner(field, s.RoadPlanSpacing);
            var start = new float2(s.RoadStartX, map.Regions.ValleyEdgeZ(s.RoadStartX) - 10f);

            var route = planner.Find(
                start,
                (cell, altitude) =>
                {
                    if (altitude < s.RoadTopAltitude)
                    {
                        return false;
                    }

                    var p = planner.ToWorld(cell);
                    return map.Regions.Classify(p.x, p.y) == MapRegion.Mountain && field.SteepnessAt(p.x, p.y) <= 12f;
                },
                AvoidCorridor(map, RoadCost(s.RoadPlanGrade, s.RoadHardGrade)),
                RoadGround(map, planner),
                s.RoadTurnPenalty,
                maxTurnSteps: 4);

            if (route.Count < 2)
            {
                var highest = 0f;
                var highestAt = float2.zero;
                planner.Find(start, (cell, altitude) =>
                {
                    if (altitude > highest)
                    {
                        highest = altitude;
                        highestAt = planner.ToWorld(cell);
                    }

                    return false;
                }, AvoidCorridor(map, RoadCost(s.RoadPlanGrade, s.RoadHardGrade)), RoadGround(map, planner), s.RoadTurnPenalty, 4);
                map.Warnings.Add($"Service road: no route found to the road top; the highest reachable ground is {highest:0} m at {highestAt}.");
                return;
            }

            var line = TrackCarver.Resample(TrackCarver.Smooth(TrackCarver.Resample(route, 16f), 4), 2f);
            CarveRoad(map, line, s.RoadWidth, CorridorLock(map));
            map.Tracks.Insert(0, new TerrainTrack(TrackKind.Road, s.RoadWidth, line));

            map.Notes.Add($"Service road: {TrackCarver.Length(line):0} m long, top {field.AltitudeAt(line[line.Count - 1].x, line[line.Count - 1].y):0} m, " +
                          $"steepest 20 m stretch {TrackCarver.MaxGrade(field, line, 20f):P1} at {TrackCarver.SteepestStretch(field, line, 20f).at}");
        }

        private static PathPlanner.StepCost RoadCost(float softGrade, float hardGrade) => (from, to, length, a, b) =>
        {
            var grade = math.abs(b - a) / length;
            if (grade > hardGrade)
            {
                return float.PositiveInfinity;
            }

            var over = math.max(0f, grade - softGrade) / softGrade;
            return length * (1f + 40f * over * over + 3f * over);
        };

        /// <summary>Roads stay off the easy corridor (they would ride its bench), rock bands and very steep ground, where switchback legs would stack up.</summary>
        private static System.Func<int2, bool> RoadGround(GeneratedMap map, PathPlanner planner)
        {
            var corridor = CorridorIndex(map);
            var clearance = CorridorClearance(map.Settings);
            return cell =>
            {
                var p = planner.ToWorld(cell);
                var i = SampleIndex(map.Heights, p);
                return map.CliffMask[i] < 0.2f && map.CorridorFootprint[i] <= 0f && corridor.Distance(p, clearance) >= clearance &&
                       map.Heights.SteepnessAt(p.x, p.y) <= map.Settings.RoadMaxGround;
            };
        }

        /// <summary>
        /// Keeps the road, its embankments and the smoothing of its line clear of the easy corridor and its blend:
        /// a step whose midpoint comes too close is not allowed (the planner only tests cells 24 m apart).
        /// </summary>
        private static PathPlanner.StepCost AvoidCorridor(GeneratedMap map, PathPlanner.StepCost cost)
        {
            var corridor = CorridorIndex(map);
            var clearance = CorridorClearance(map.Settings);
            return (from, to, length, a, b) =>
            {
                if (corridor.Distance((from + to) * 0.5f, clearance) < clearance)
                {
                    return float.PositiveInfinity;
                }

                var step = cost(from, to, length, a, b);
                return map.CorridorFootprint[SampleIndex(map.Heights, to)] > 0.3f ? step * 20f : step;
            };
        }

        /// <summary>Distance the road centre line keeps from the corridor centre line: the corridor bench and blend, the road and its embankment, and 20 m to spare.</summary>
        public static float CorridorClearance(BaseMapSettings s) => s.CorridorHalfWidth + s.CorridorBlend + s.RoadWidth * 0.5f + s.RoadEmbankment + 20f;

        private static PolylineIndex CorridorIndex(GeneratedMap map)
        {
            var index = new PolylineIndex(64f);
            if (map.Corridor.Count > 1)
            {
                index.Add(map.Corridor);
            }

            return index;
        }

        private static void CarveRoad(GeneratedMap map, List<float2> line, float width, bool[] locked = null, float gradeScale = 1f)
        {
            var s = map.Settings;
            var field = map.Heights;
            var landings = TrackCarver.TurnLandings(line, 20f, 0.15f);
            var profile = TrackCarver.Profile(field, line, s.RoadMaxGrade * gradeScale, 20f, float.MinValue, landings);

            var half = RoadLevelHalf(width, field.Spacing);
            var blend = math.max(s.RoadEmbankment, field.Spacing * 1.5f);
            TrackCarver.Carve(field, line, profile, half, blend, locked, map.RoadFootprint);
        }

        /// <summary>
        /// Half the width of the level part of a road: one grid cell more than half the road, so the road edges
        /// (sampled between grid points) only read level cells; at coarse test resolutions at least 1.5 cells.
        /// </summary>
        private static float RoadLevelHalf(float width, float spacing) => math.max(width * 0.5f + spacing, spacing * 1.5f);

        /// <summary>The spec limit for any 20 m stretch of road (12%).</summary>
        private const float RoadGradeLimit = 0.12f;

        /// <summary>Passes 9 and 10: shack sites and pads, the road branch, and the walking paths.</summary>
        public static void ShacksAndPaths(GeneratedMap map)
        {
            var s = map.Settings;
            var field = map.Heights;
            if (map.Tracks.Count == 0)
            {
                map.Warnings.Add("Shacks and paths: no service road to start from.");
                return;
            }

            var road = map.Tracks[0];
            var roadIndex = new PolylineIndex();
            roadIndex.Add(road.Points);
            var planner = new PathPlanner(field, s.PlanSpacing);
            var candidates = Candidates(map, planner, roadIndex);

            // 1. A mountain hut beside the top of the road.
            var roadEnd = road.End;
            var top = Pick(candidates, c => math.distance(c.Position, roadEnd) <= 120f && c.Steepness <= 12f && c.RoadDistance >= 8f && c.RoadDistance <= 14f,
                c => -math.distance(c.Position, roadEnd), map.Shacks, 0f);
            if (top.HasValue)
            {
                AddShack(map, top.Value.Position);
            }
            else
            {
                map.Warnings.Add("Shacks: no level spot beside the road top.");
            }

            // 2. A hut on a short branch off the road, mid-mountain. The branch stays near the hut;
            // when the best site has no short, gentle route, the next best one is tried.
            var locked = RoadLock(map, 0.999f); // only the level surface: a branch cuts through the embankment where it joins
            var hairpins = new PolylineIndex();
            var turns = TrackCarver.TurnLandings(road.Points, 20f, 0.15f);
            for (var i = 0; i < road.Points.Count; i++)
            {
                if (turns[i] < 0.8f)
                {
                    hairpins.Add(new[] { road.Points[i], road.Points[i] + new float2(0.01f, 0f) });
                }
            }

            // Per road segment, how far the nearest other leg of the road is (more than 80 m further along).
            var segments = new PolylineIndex();
            var clearance = new float[road.Points.Count];
            for (var i = 0; i < road.Points.Count - 1; i++)
            {
                segments.Add(new[] { road.Points[i], road.Points[i + 1] }, i);
                clearance[i] = float.PositiveInfinity;
            }

            const int legGap = 40; // points, 2 m apart
            for (var i = 0; i < road.Points.Count; i += 2)
            {
                for (var j = i + legGap; j < road.Points.Count; j += 2)
                {
                    var d = math.distance(road.Points[i], road.Points[j]);
                    clearance[i] = math.min(clearance[i], d);
                    clearance[j] = math.min(clearance[j], d);
                }
            }

            for (var i = 1; i < road.Points.Count; i += 2)
            {
                clearance[i] = math.min(clearance[i - 1], i + 1 < road.Points.Count ? clearance[i + 1] : float.PositiveInfinity);
            }

            // Join on a straight stretch with no other leg nearby: elsewhere the road's legs lie at different heights.
            bool IsJunction(int2 cell) => segments.Distance(planner.ToWorld(cell), 6f) < 6f && InJunctionZone(cell);

            // The road and its embankments (wider at coarse test resolutions): a branch only enters them where it joins.
            var band = RoadLevelHalf(s.RoadWidth, field.Spacing) + math.max(s.RoadEmbankment, field.Spacing * 1.5f) + field.Spacing;
            bool InJunctionZone(int2 cell)
            {
                var p = planner.ToWorld(cell);
                var (distance, segment) = segments.Nearest(p, band);
                return distance <= band && clearance[segment] > 40f && float.IsPositiveInfinity(hairpins.Distance(p, 60f));
            }

            var corridor = CorridorIndex(map);
            var corridorGap = CorridorClearance(s);
            bool BranchGround(int2 cell)
            {
                var p = planner.ToWorld(cell);
                return corridor.Distance(p, corridorGap) >= corridorGap && (float.IsPositiveInfinity(segments.Distance(p, band)) || InJunctionZone(cell));
            }

            var roadCost = RoadCost(s.RoadPlanGrade, s.RoadHardGrade);
            float BranchCost(float2 from, float2 to, float length, float a, float b) =>
                roadCost(from, to, length, a, b) * (float.IsPositiveInfinity(segments.Distance(to, band)) ? 1f : 4f);

            var tried = new List<ShackPlacement>();
            var branched = false;
            for (var attempt = 0; attempt < 16 && !branched; attempt++)
            {
                var branchSite = Pick(candidates, c => c.Altitude >= s.Profile.Treeline - 550f && c.Altitude <= s.Profile.Treeline - 50f && c.Steepness <= 10f && c.RoadDistance >= 60f && c.RoadDistance <= 350f && c.Clear
                         && math.abs(c.Altitude - c.RoadAltitude) <= c.RoadDistance * 0.07f
                         && !tried.Exists(t => math.distance(t.Position, c.Position) < 80f),
                    c => c.Score, map.Shacks, 300f);
                if (!branchSite.HasValue)
                {
                    break;
                }

                var site = branchSite.Value.Position;
                var reach = branchSite.Value.RoadDistance * 3f + 200f;
                tried.Add(new ShackPlacement { Position = site });
                var branch = planner.Find(site, (cell, _) => IsJunction(cell), BranchCost,
                    cell => math.distance(planner.ToWorld(cell), site) <= reach && BranchGround(cell), turnPenalty: 4f);
                if (branch.Count < 2)
                {
                    map.Notes.Add($"Branch attempt {attempt}: no route from {site} (road {branchSite.Value.RoadDistance:0} m away)");
                    continue;
                }

                branch.Reverse(); // from the road to the hut
                var line = TrackCarver.Resample(TrackCarver.Smooth(TrackCarver.Resample(branch, 16f), 4), 2f);
                line = TrimEnd(line, site, s.ShackSetback);
                var rise = math.abs(field.AltitudeAt(line[line.Count - 1].x, line[line.Count - 1].y) - field.AltitudeAt(line[0].x, line[0].y));
                if (rise > s.RoadMaxGrade * 0.7f * TrackCarver.Length(line))
                {
                    map.Notes.Add($"Branch attempt {attempt}: rise {rise:0} m over {TrackCarver.Length(line):0} m from {site}");
                    continue;
                }

                // Carve, then check; a branch that comes out too steep is undone and the next site is tried.
                var heights = (float[])field.Heights.Clone();
                var footprint = (float[])map.RoadFootprint.Clone();
                CarveRoad(map, line, s.RoadWidth, locked, 0.85f); // margin: a short branch on coarse ground overshoots its profile
                var (grade, at) = TrackCarver.SteepestStretch(field, line, 20f);
                if (grade > RoadGradeLimit)
                {
                    map.Notes.Add($"Branch attempt {attempt}: {grade:P1} at {at}, undone");
                    System.Array.Copy(heights, field.Heights, heights.Length);
                    System.Array.Copy(footprint, map.RoadFootprint, footprint.Length);
                    continue;
                }

                map.Notes.Add($"Branch: {TrackCarver.Length(line):0} m to the hut at {site}, steepest 20 m stretch {grade:P1}");
                map.Tracks.Add(new TerrainTrack(TrackKind.Road, s.RoadWidth, line));
                AddShack(map, site);
                branched = true;
            }

            if (!branched)
            {
                map.Warnings.Add("Shacks: no short branch route from the road to a mid-mountain hut.");
            }

            // 3 and 4. Shacks in the forest reached by walking paths; then a lookout above the road top.
            var pathSites = new List<float2>();
            for (var i = 0; i < 2; i++)
            {
                var site = Pick(candidates, c => c.Altitude >= s.Profile.ValleyFloor + 250f && c.Altitude <= s.Profile.Treeline && c.Steepness <= 7f && c.RoadDistance >= 80f && c.Clear,
                    c => c.Score, map.Shacks, 400f);
                if (site.HasValue)
                {
                    AddShack(map, site.Value.Position);
                    pathSites.Add(site.Value.Position);
                }
            }

            var viewpoint = Pick(candidates, c => c.Altitude >= s.Profile.Treeline + 150f && c.Steepness <= 22f && c.Cliff < 0.3f && c.RoadDistance >= 40f && math.distance(c.Position, roadEnd) <= 700f,
                c => c.Altitude, map.Shacks, 0f);

            LevelPads(map, RoadLock(map)); // fresh lock: the branch is road too

            var pathCost = PathCost(s.PathPlanGrade, s.PathHardGrade);
            if (pathSites.Count > 0)
            {
                // From the apron straight below the first forest shack.
                var x = math.clamp(pathSites[0].x, s.EdgeMargin + 50f, s.MapSize - s.EdgeMargin - 50f);
                var apron = new float2(x, map.Regions.ValleyEdgeZ(x) + s.ApronDepth * 0.7f);
                AddPath(map, planner, apron, pathSites[0], pathCost, true);
            }

            if (pathSites.Count > 1)
            {
                // From the nearest stretch of road.
                var route = planner.Find(pathSites[1], (cell, _) => roadIndex.Distance(planner.ToWorld(cell), 6f) < 6f, pathCost, turnPenalty: 10f);
                if (route.Count >= 2)
                {
                    route.Reverse();
                    AddPathLine(map, route, pathSites[1], true);
                }
                else
                {
                    map.Warnings.Add("Paths: no route from the road to a forest shack.");
                }
            }

            if (viewpoint.HasValue)
            {
                map.Viewpoints.Add(viewpoint.Value.Position);
                AddPath(map, planner, roadEnd, viewpoint.Value.Position, pathCost, false);
            }
            else
            {
                map.Warnings.Add("Paths: no viewpoint above the road top.");
            }

            map.Notes.Add($"Shacks: {map.Shacks.Count}, paths: {map.Tracks.FindAll(t => t.Kind == TrackKind.Path).Count}, viewpoints: {map.Viewpoints.Count}");
        }

        private static PathPlanner.StepCost PathCost(float softGrade, float hardGrade) => (from, to, length, a, b) =>
        {
            var grade = math.abs(b - a) / length;
            if (grade > hardGrade)
            {
                return float.PositiveInfinity;
            }

            var over = math.max(0f, grade - softGrade) / softGrade;
            return length * (1f + 10f * over * over + over);
        };

        private static void AddPath(GeneratedMap map, PathPlanner planner, float2 from, float2 to, PathPlanner.StepCost cost, bool toShack)
        {
            var goal = planner.ToCell(to);
            var route = planner.Find(from, (cell, _) => math.all(cell == goal), cost, turnPenalty: 10f);
            if (route.Count < 2)
            {
                map.Warnings.Add($"Paths: no route to ({to.x:0}, {to.y:0}).");
                return;
            }

            AddPathLine(map, route, to, toShack);
        }

        private static void AddPathLine(GeneratedMap map, List<float2> route, float2 destination, bool toShack)
        {
            route.Add(destination);
            var line = TrackCarver.Resample(TrackCarver.Smooth(TrackCarver.Resample(route, 12f), 3), 2f);
            if (toShack)
            {
                line = TrimEnd(line, destination, map.Settings.ShackSetback);
            }

            map.Tracks.Add(new TerrainTrack(TrackKind.Path, map.Settings.PathWidth, line));
        }

        /// <summary>Stops a line <paramref name="setback"/> metres short of a building so it ends at its door, not inside it.</summary>
        private static List<float2> TrimEnd(List<float2> line, float2 site, float setback)
        {
            var end = line.Count;
            while (end > 2 && math.distance(line[end - 1], site) < setback)
            {
                end--;
            }

            return line.GetRange(0, end);
        }

        private static void AddShack(GeneratedMap map, float2 position)
        {
            var field = map.Heights;
            var altitude = field.AltitudeAt(position.x, position.y);
            var fall = field.FallDirectionAt(position.x, position.y);
            var yaw = math.lengthsq(fall) > 0f ? math.degrees(math.atan2(fall.x, fall.y)) : 0f;
            map.Shacks.Add(new ShackPlacement
            {
                Kind = altitude < map.Settings.Profile.Treeline - 400f ? ShackKind.HayBarn : ShackKind.MountainHut,
                Position = position,
                Altitude = altitude,
                RotationDegrees = yaw,
            });
        }

        private static void LevelPads(GeneratedMap map, bool[] locked)
        {
            var field = map.Heights;
            for (var i = 0; i < map.Shacks.Count; i++)
            {
                var shack = map.Shacks[i];
                var p = shack.Position;
                var line = new List<float2> { p, p + new float2(0.01f, 0f) };
                var altitude = field.AltitudeAt(p.x, p.y);
                TrackCarver.Carve(field, line, new[] { altitude, altitude }, math.max(9f, field.Spacing), 12f, locked);
                shack.Altitude = altitude;
                map.Shacks[i] = shack;
            }
        }

        /// <summary>The level part of the easy corridor, which the road may cross but not reshape.</summary>
        private static bool[] CorridorLock(GeneratedMap map)
        {
            var locked = new bool[map.CorridorFootprint.Length];
            for (var i = 0; i < locked.Length; i++)
            {
                locked[i] = map.CorridorFootprint[i] > 0.5f;
            }

            return locked;
        }

        private static bool[] RoadLock(GeneratedMap map, float threshold = 0.5f)
        {
            var locked = new bool[map.RoadFootprint.Length];
            for (var i = 0; i < locked.Length; i++)
            {
                locked[i] = map.RoadFootprint[i] >= threshold;
            }

            return locked;
        }

        private struct Candidate
        {
            public float2 Position;
            public float Altitude;
            public float Steepness;
            public float RoadDistance;
            public float RoadAltitude;
            public float Cliff;
            public bool Clear;
            public uint Score;
        }

        private static List<Candidate> Candidates(GeneratedMap map, PathPlanner planner, PolylineIndex roadIndex)
        {
            var field = map.Heights;
            var list = new List<Candidate>();
            var corridor = CorridorIndex(map);
            var corridorGap = CorridorClearance(map.Settings);
            for (var z = 0; z < planner.Size; z++)
            {
                for (var x = 0; x < planner.Size; x++)
                {
                    var p = planner.ToWorld(new int2(x, z));
                    if (map.Regions.Classify(p.x, p.y) != MapRegion.Mountain || !map.Regions.InsideSideMargins(p.x))
                    {
                        continue;
                    }

                    // A shack's pad (and a branch to it) must not reshape the easy corridor or its blend.
                    var steepness = field.SteepnessAt(p.x, p.y);
                    if (steepness > 22f || corridor.Distance(p, corridorGap) < corridorGap)
                    {
                        continue;
                    }

                    var index = SampleIndex(field, p);
                    var (roadDistance, _, roadPoint) = roadIndex.NearestPoint(p, 400f);
                    list.Add(new Candidate
                    {
                        Position = p,
                        Altitude = field.AltitudeAt(p.x, p.y),
                        Steepness = steepness,
                        RoadDistance = math.min(roadDistance, 400f),
                        RoadAltitude = field.AltitudeAt(roadPoint.x, roadPoint.y),
                        Cliff = map.CliffMask[index],
                        Clear = map.CorridorFootprint[index] < 0.05f && map.CliffMask[index] <= 0f && map.RoadFootprint[index] <= 0f,
                        Score = math.hash(new int3(x, z, map.Settings.Seed)),
                    });
                }
            }

            return list;
        }

        internal static int SampleIndex(HeightField field, float2 p)
        {
            var x = math.clamp((int)math.round(p.x / field.Spacing), 0, field.SizeX - 1);
            var z = math.clamp((int)math.round(p.y / field.Spacing), 0, field.SizeZ - 1);
            return z * field.SizeX + x;
        }

        private static Candidate? Pick<T>(List<Candidate> candidates, System.Func<Candidate, bool> filter, System.Func<Candidate, T> score, List<ShackPlacement> existing, float spacing)
            where T : System.IComparable<T>
        {
            Candidate? best = null;
            var bestScore = default(T);
            foreach (var c in candidates)
            {
                if (!filter(c) || existing.Exists(e => math.distance(e.Position, c.Position) < spacing))
                {
                    continue;
                }

                var value = score(c);
                if (best == null || value.CompareTo(bestScore) > 0)
                {
                    best = c;
                    bestScore = value;
                }
            }

            return best;
        }
    }
}
