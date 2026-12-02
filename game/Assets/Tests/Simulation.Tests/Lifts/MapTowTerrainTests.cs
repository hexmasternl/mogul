using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;

namespace Mogul.Tests.Lifts
{
    /// <summary>The tow terrain adapter over the committed base map (tow lift task 2.1).</summary>
    public sealed class MapTowTerrainTests
    {
        public const string MapPath = "Assets/Mogul/Content/Maps/Base/BaseMap.asset";

        public static BaseMapDefinition Map => AssetDatabase.LoadAssetAtPath<BaseMapDefinition>(MapPath);

        [Test]
        public void Adapter_ReturnsTheHeightFieldAltitudes()
        {
            var map = Map;
            Assert.IsNotNull(map, MapPath);
            var field = map.LoadHeightField();
            var terrain = new MapTowTerrain(field, map.BuildCover());
            var random = new Unity.Mathematics.Random(42);
            for (var i = 0; i < 100; i++)
            {
                var p = random.NextFloat2(new float2(0f), terrain.Size);
                Assert.AreEqual(field.AltitudeAt(p.x, p.y), terrain.AltitudeAt(p.x, p.y), 0f, $"at {p}");
            }

            Assert.AreEqual(field.Spacing, terrain.Spacing);
        }

        [Test]
        public void Adapter_FindsCoverAndSkipsRemovedTrees()
        {
            var map = Map;
            var cover = map.BuildCover();
            Assert.Greater(cover.Trees.Count, 0);
            var tree = cover.Trees[0].Position;
            var removed = new HashSet<int>();
            var terrain = new MapTowTerrain(map.LoadHeightField(), cover, removed);
            var found = new List<TowObstacle>();
            terrain.QueryObstacles(tree - 0.5f, tree + 0.5f, found);
            Assert.IsTrue(found.Any(o => o.Kind == TowObstacleKind.Tree && o.Index == 0));
            removed.Add(0);
            found.Clear();
            terrain.QueryObstacles(tree - 0.5f, tree + 0.5f, found);
            Assert.IsFalse(found.Any(o => o.Kind == TowObstacleKind.Tree && o.Index == 0), "a removed tree is gone");

            var shack = cover.Shacks[0];
            found.Clear();
            terrain.QueryObstacles(shack.Position - 1f, shack.Position + 1f, found);
            Assert.IsTrue(found.Any(o => o.Kind == TowObstacleKind.Shack && o.Radius == MapTowTerrain.ShackRadius));
            Assert.IsTrue(terrain.RoadWithin(cover.Road.Points[cover.Road.Points.Count / 2], 0.1f));
        }

        [Test]
        public void WalkingPaths_AreNotObstacles()
        {
            var map = Map;
            var cover = map.BuildCover();
            var terrain = new MapTowTerrain(map.LoadHeightField(), cover);
            var pathPoints = cover.Tracks.Where(t => t.Kind == Mogul.Simulation.Terrain.Generation.TrackKind.Path)
                .SelectMany(t => t.Points).ToList();
            Assert.Greater(pathPoints.Count, 0, "the base map has walking paths");
            var checkedPoints = 0;
            foreach (var p in pathPoints)
            {
                if (cover.Road.Points.Min(r => math.distance(r, p)) < 30f)
                {
                    continue; // where a path meets the road
                }

                Assert.IsFalse(terrain.RoadWithin(p, 1f), $"path point {p}");
                var found = new List<TowObstacle>();
                terrain.QueryObstacles(p - 0.5f, p + 0.5f, found);
                Assert.IsFalse(found.Any(o => o.Kind != TowObstacleKind.Tree && math.distance(o.Position, p) < 0.5f));
                checkedPoints++;
            }

            Assert.Greater(checkedPoints, 0);
        }
    }
}
