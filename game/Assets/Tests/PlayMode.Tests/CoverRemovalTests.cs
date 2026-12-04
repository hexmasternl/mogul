using System.Collections;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.UI.Game;
using Mogul.UI.Shell;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>Removing rocks as well as trees from the drawn terrain (game-play-terrain-editor task 2.1).</summary>
    public sealed class CoverRemovalTests : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        internal static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        internal IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader is { IsLoaded: true }
                                       && Object.FindAnyObjectByType<GameSceneController>() != null
                                       && SimulationRunner.Current != null && SimulationRunner.Current.Session != null, "Game scene");
            yield return null;
        }

        private static float2 InstancePosition(int tile, int instance)
        {
            var terrain = Loader.Terrains[tile];
            var p = terrain.terrainData.GetTreeInstance(instance).position;
            var origin = terrain.transform.position;
            return new float2(origin.x + p.x * terrain.terrainData.size.x, origin.z + p.z * terrain.terrainData.size.z);
        }

        [UnityTest]
        public IEnumerator RemovingRockZero_HidesExactlyThatInstance_AndTreeIndicesKeepTheirMeaning()
        {
            yield return NewGame();
            var loader = Loader;
            var cover = loader.Map.BuildCover();
            Assert.AreEqual(cover.Rocks.Count, loader.CoverRockCount);
            Assert.AreEqual(cover.Trees.Count, loader.CoverTreeCount);
            Assert.Greater(cover.Rocks.Count, 0);

            var (tile, instance) = loader.RockInstanceOf(0);
            Assert.Less(math.distance(cover.Rocks[0].Position, InstancePosition(tile, instance)), 0.1f, "rock 0 is that instance");
            var tree = cover.Trees.Count / 2;
            var treeSlot = loader.TreeInstanceOf(tree);
            var counts = new int[loader.Terrains.Length];
            for (var i = 0; i < counts.Length; i++)
            {
                counts[i] = loader.Terrains[i].terrainData.treeInstanceCount;
            }

            Assert.AreEqual(1, loader.RemoveRocks(new[] { 0 }));
            Assert.AreEqual(0, loader.RemoveRocks(new[] { 0 }), "removing it again does nothing");
            yield return null;
            for (var i = 0; i < counts.Length; i++)
            {
                Assert.AreEqual(counts[i] - (i == tile ? 1 : 0), loader.Terrains[i].terrainData.treeInstanceCount, "tile " + i);
            }

            var data = loader.Terrains[tile].terrainData;
            for (var i = 0; i < data.treeInstanceCount; i++)
            {
                Assert.Greater(math.distance(cover.Rocks[0].Position, InstancePosition(tile, i)), 0.01f, "rock 0 is gone");
            }

            Assert.AreEqual(treeSlot, loader.TreeInstanceOf(tree), "tree indices still mean the same trees");
            var treeTile = loader.TreeInstanceOf(tree).Tile;
            var before = loader.Terrains[treeTile].terrainData.treeInstanceCount;
            Assert.AreEqual(1, loader.RemoveTrees(new[] { tree }));
            Assert.AreEqual(before - 1, loader.Terrains[treeTile].terrainData.treeInstanceCount);
        }
    }
}
