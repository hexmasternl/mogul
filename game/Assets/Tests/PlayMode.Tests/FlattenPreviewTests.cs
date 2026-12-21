using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>The flatten preview mesh and the cover highlight (game-play-terrain-editor task 3.2).</summary>
    public sealed class FlattenPreviewTests : MogulUiFixture
    {
        private Material _material;

        [UnityTearDown]
        public IEnumerator LeaveTheGame()
        {
            if (_material != null)
            {
                Object.Destroy(_material);
            }

            yield return LeaveToEmptyScene();
        }

        private static GameSession Session => SimulationRunner.Current.Session;

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => CoverRemovalTests.Loader is { IsLoaded: true } && SimulationRunner.Current?.Session != null, "Game scene");
            yield return null;
            Session.InPlayArea = _ => true;
            _material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        }

        /// <summary>A valid 40 m flatten that would clear trees (and so needs a forest).</summary>
        private static FlattenPlan ForestPlan(GameSession session)
        {
            var field = session.Field;
            for (var z = 200f; z < field.DepthMetres - 200f; z += 150f)
            {
                for (var x = 200f; x < field.WidthMetres - 200f; x += 150f)
                {
                    var plan = session.PlanFlatten(new float2(x, z), 40f);
                    if (session.CheckFlatten(plan).Count == 0 && session.CoverToClear(plan).Trees.Length >= 3)
                    {
                        return plan;
                    }
                }
            }

            Assert.Fail("no valid forest flatten found");
            return null;
        }

        private static float[,] TileHeights(BaseMapLoader loader, int tile) =>
            loader.Terrains[tile].terrainData.GetHeights(0, 0, loader.Terrains[tile].terrainData.heightmapResolution,
                loader.Terrains[tile].terrainData.heightmapResolution);

        [UnityTest]
        public IEnumerator BuildingAndDisposingThePreview_LeavesTheWorldExactlyAsBefore()
        {
            yield return NewGame();
            var loader = CoverRemovalTests.Loader;
            var plan = ForestPlan(Session);
            var field = (float[])Session.Field.Heights.Clone();
            var tiles = Enumerable.Range(0, loader.Terrains.Length).Select(t => TileHeights(loader, t)).ToArray();
            var instances = loader.Terrains.Select(t => t.terrainData.treeInstanceCount).ToArray();
            var removedTrees = Session.RemovedTrees.Count();
            var removedRocks = Session.RemovedRocks.Count();
            var operations = Session.Flattens.Count;

            var preview = FlattenPreview.Create(null, _material);
            Assert.IsFalse(preview.IsShowing);
            preview.Show(plan, Mogul.Simulation.Terrain.MapProfile.Base);
            Assert.IsTrue(preview.IsShowing);
            Assert.AreEqual(plan.Region.Width * plan.Region.Height, preview.VertexCount);
            var mesh = preview.GetComponent<MeshFilter>().sharedMesh;
            var r = plan.Region;
            var centre = mesh.vertices[(r.Height / 2) * r.Width + r.Width / 2];
            Assert.AreEqual(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(plan.FlatHeight) + FlattenPreview.Raise, centre.y, 0.01f, "the preview shows the flat height");
            var (trees, rocks) = Session.CoverToClear(plan);
            loader.HighlightCover(trees, rocks);
            yield return null;

            preview.Hide();
            preview.Dispose();
            loader.HighlightCover(null, null);
            yield return null;

            Assert.IsTrue(preview == null, "the preview is gone");
            CollectionAssert.AreEqual(field, Session.Field.Heights, "the height field is unchanged");
            for (var t = 0; t < tiles.Length; t++)
            {
                CollectionAssert.AreEqual(tiles[t], TileHeights(loader, t), $"tile {t} is unchanged");
                Assert.AreEqual(instances[t], loader.Terrains[t].terrainData.treeInstanceCount, $"tile {t} keeps its trees and rocks");
            }

            Assert.AreEqual(removedTrees, Session.RemovedTrees.Count());
            Assert.AreEqual(removedRocks, Session.RemovedRocks.Count());
            Assert.AreEqual(operations, Session.Flattens.Count);
            Assert.AreEqual(0, loader.Trees.HighlightedCount);
        }

        [UnityTest]
        public IEnumerator TheHighlightedCover_IsThePlansAffectedTreesAndRocks()
        {
            yield return NewGame();
            var loader = CoverRemovalTests.Loader;
            var plan = ForestPlan(Session);
            var (trees, rocks) = Session.CoverToClear(plan);
            loader.Trees.HighlightMarker = _material;
            loader.HighlightCover(trees, rocks);
            yield return null;

            Assert.AreEqual(trees.Length + rocks.Length, loader.Trees.HighlightedCount, "every affected tree and rock, and nothing else");
            var cover = loader.Map.BuildCover();
            var expected = trees.Select(i => cover.Trees[i].Position).Concat(rocks.Select(i => cover.Rocks[i].Position)).ToList();
            foreach (var p in loader.Trees.HighlightedPositions)
            {
                var q = new float2(p.x, p.z);
                Assert.IsTrue(plan.Affects(q), $"highlighted {q} is inside the square or band");
                Assert.IsTrue(expected.Any(e => math.distance(e, q) < 0.1f), $"highlighted {q} is an affected tree or rock");
            }

            // Applying removes exactly the highlighted cover.
            var before = loader.Terrains.Sum(t => t.terrainData.treeInstanceCount);
            Assert.IsTrue(Session.Flatten(plan).Applied);
            yield return null;
            Assert.AreEqual(before - trees.Length - rocks.Length, loader.Terrains.Sum(t => t.terrainData.treeInstanceCount));
            loader.HighlightCover(null, null);
            Assert.AreEqual(0, loader.Trees.HighlightedCount);
        }
    }
}
