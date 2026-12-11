using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>The terrain-cover audit checks: each passes on the default map and fails when its rule is broken.</summary>
    public sealed class MapAuditCoverTests
    {
        private static GeneratedMap Map => GeneratorFixture.Coarse;

        private static AuditSamples Samples => new AuditSamples(Map.Heights, Map.Regions);

        private static MapCover Copy()
        {
            var cover = new MapCover();
            cover.Tracks.AddRange(Map.Cover.Tracks);
            cover.Shacks.AddRange(Map.Cover.Shacks);
            cover.Viewpoints.AddRange(Map.Cover.Viewpoints);
            cover.Trees.AddRange(Map.Cover.Trees);
            cover.Rocks.AddRange(Map.Cover.Rocks);
            return cover;
        }

        /// <summary>A mountain point at roughly the given altitude, searched on a coarse grid.</summary>
        private static float2 PointAt(float altitude, float maxSteepness = 90f, float minSteepness = 0f)
        {
            for (var z = 600f; z < MapAltitude.MapSize - 300f; z += 16f)
            {
                for (var x = 400f; x < MapAltitude.MapSize - 400f; x += 16f)
                {
                    var steep = Map.Heights.SteepnessAt(x, z);
                    if (math.abs(Map.Heights.AltitudeAt(x, z) - altitude) < 5f && steep <= maxSteepness && steep >= minSteepness)
                    {
                        return new float2(x, z);
                    }
                }
            }

            Assert.Fail($"no point near {altitude} m");
            return default;
        }

        [Test]
        public void FullReport_ListsLandformAndCoverChecks()
        {
            var report = MapAudit.Run(Samples, Map.Cover);
            Assert.AreEqual(24, report.Checks.Count);
            foreach (var name in new[] { MapAudit.ForestShare, MapAudit.Treeline, MapAudit.RoadGradient, MapAudit.Shacks, MapAudit.Paths })
            {
                Assert.IsTrue(report[name].Passed, report[name].ToString());
            }
        }

        [Test]
        public void Treeline_FailsWhenATreeStandsAbove2200()
        {
            var cover = Copy();
            cover.Trees.Add(new TreePlacement { Species = TreeSpecies.Larch, Position = PointAt(2400f), Scale = 1f });
            Assert.IsFalse(MapAudit.CheckTreeline(Samples, cover).Passed);
        }

        [Test]
        public void ForestShare_FailsWithoutMostTrees()
        {
            var cover = Copy();
            cover.Trees.RemoveRange(0, cover.Trees.Count * 3 / 4);
            Assert.IsFalse(MapAudit.CheckForestShare(Samples, cover).Passed);
        }

        [Test]
        public void TreeKinds_FailsWithoutLarch()
        {
            var cover = Copy();
            cover.Trees.RemoveAll(t => t.Species == TreeSpecies.Larch);
            Assert.IsFalse(MapAudit.CheckTreeKinds(cover).Passed);
        }

        [Test]
        public void ForestThins_FailsWhenTheTreelineIsDense()
        {
            var cover = Copy();
            var p = PointAt(2150f, 30f);
            for (var i = 0; i < 20000; i++)
            {
                cover.Trees.Add(new TreePlacement { Position = p + new float2(i % 100, i / 100) * 0.1f });
            }

            Assert.IsFalse(MapAudit.CheckForestThins(Samples, cover).Passed);
        }

        [Test]
        public void TreeExclusions_FailForTreesOnTheRoadTheValleyNearShacksOrOnCliffs()
        {
            var road = Map.Cover.Road.Points[Map.Cover.Road.Points.Count / 2];
            var places = new[]
            {
                road,
                new float2(MapAltitude.MapSize * 0.5f, 100f),
                Map.Cover.Shacks[0].Position + new float2(4f, 0f),
                PointAt(2300f, 90f, 45f),
            };
            foreach (var p in places)
            {
                var cover = Copy();
                cover.Trees.Add(new TreePlacement { Position = p });
                Assert.IsFalse(MapAudit.CheckTreeExclusions(Samples, cover).Passed, $"tree at {p}");
            }
        }

        [Test]
        public void Rocks_FailOnTheRoadOrWithMoreBouldersDownLow()
        {
            var cover = Copy();
            var road = Map.Cover.Road.Points[Map.Cover.Road.Points.Count / 3];
            cover.Rocks.Add(new RockPlacement { Kind = RockKind.Boulder, Position = road });
            Assert.IsFalse(MapAudit.CheckRockExclusions(Samples, cover).Passed);

            cover = Copy();
            var low = PointAt(1600f, 30f);
            for (var i = 0; i < 20000; i++)
            {
                cover.Rocks.Add(new RockPlacement { Kind = RockKind.Boulder, Position = low + new float2(i % 100, i / 100) * 0.1f });
            }

            Assert.IsFalse(MapAudit.CheckBoulderAltitude(Samples, cover).Passed);
        }

        [Test]
        public void Outcrops_FailAwayFromRockWalls()
        {
            var cover = Copy();
            cover.Rocks.Add(new RockPlacement { Kind = RockKind.Outcrop, Position = new float2(MapAltitude.MapSize * 0.5f, 700f) });
            Assert.IsFalse(MapAudit.CheckOutcrops(Samples, cover).Passed);
        }

        [Test]
        public void RoadChecks_FailForASteepOrShortRoad()
        {
            var cover = Copy();
            var road = cover.Road;
            var start = road.Start;
            var fallLine = new TerrainTrack(TrackKind.Road, road.Width, new[] { start, start + new float2(0f, 1500f) });
            cover.Tracks[cover.Tracks.IndexOf(road)] = fallLine;
            Assert.IsFalse(MapAudit.CheckRoadGradient(Samples, cover).Passed, "straight up the fall line");
            Assert.IsFalse(MapAudit.CheckRoadReach(Samples, cover).Passed, "stops below the treeline");
            Assert.IsFalse(MapAudit.CheckServiceRoad(Samples, cover).Passed, "not level across");
        }

        [Test]
        public void Paths_FailWhenOneLeadsNowhereOrThereIsOnlyOne()
        {
            var cover = Copy();
            var path = cover.Tracks.Find(t => t.Kind == TrackKind.Path);
            cover.Tracks.Add(new TerrainTrack(TrackKind.Path, 2f, new[] { path.Start, path.Start + new float2(60f, 0f) }));
            Assert.IsFalse(MapAudit.CheckPaths(cover).Passed, "a path ending nowhere");

            cover = Copy();
            cover.Tracks.RemoveAll(t => t.Kind == TrackKind.Path && t != path);
            Assert.IsFalse(MapAudit.CheckPaths(cover).Passed, "a single path");
        }

        [Test]
        public void Shacks_FailOnSteepGroundOrTooMany()
        {
            var cover = Copy();
            cover.Shacks[0] = new ShackPlacement { Position = PointAt(2000f, 90f, 30f) };
            Assert.IsFalse(MapAudit.CheckShacks(Samples, cover).Passed, "a shack on steep ground away from the road");

            cover = Copy();
            for (var i = 0; i < 4; i++)
            {
                cover.Shacks.Add(cover.Shacks[0]);
            }

            Assert.IsFalse(MapAudit.CheckShacks(Samples, cover).Passed, "more than six");
        }
    }
}
