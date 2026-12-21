using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using Mogul.UI.Shell;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The Game scene with the base map (task 7.2): New game loads it, the valley and apron are where the spec
    /// puts them, every game is the same map, and play never changes the committed tiles.
    /// </summary>
    public sealed class BaseMapGameTests : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static BaseMapLoader Loader => Object.FindAnyObjectByType<BaseMapLoader>();

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded, "Game scene with the base map");
            yield return null;
        }

        [UnityTest]
        public IEnumerator NewGameLoadsTheBaseMap()
        {
            yield return NewGame();
            var loader = Loader;
            var map = loader.Map;
            yield return ShowTheOverview(loader);
            Assert.That(loader.Terrains.All(t => t != null), "four tiles");
            Assert.That(loader.Terrains.Select(t => t.terrainData).Distinct().Count(), Is.EqualTo(4));
            for (var i = 0; i < 4; i++)
            {
                Assert.That(loader.Terrains[i].terrainData, Is.Not.SameAs(map.Tiles[i]), "the live terrain uses a clone");
                Assert.That(loader.Terrains[i].terrainData.treeInstanceCount, Is.EqualTo(map.Tiles[i].treeInstanceCount));
            }

            Assert.That(loader.Terrains[0].rightNeighbor, Is.SameAs(loader.Terrains[1]));
            Assert.That(loader.Terrains[0].topNeighbor, Is.SameAs(loader.Terrains[2]));
            Assert.That(loader.Shacks.Count, Is.EqualTo(map.Shacks.Count).And.InRange(3, 6));
            Assert.That(loader.Backdrop, Is.Not.Null);

            // Trees and rocks stay in the terrain data but are drawn by the instanced renderer.
            Assert.That(loader.Terrains.All(t => !t.drawTreesAndFoliage), "terrain tree drawing is off");
            Assert.That(loader.Trees.InstanceCount, Is.EqualTo(loader.Terrains.Sum(t => t.terrainData.treeInstanceCount)));
            Assert.That(loader.Trees.VisiblePerLod.Sum(), Is.GreaterThan(10000), "the overview shows the forest");
            Assert.That(loader.Heights, Is.Not.Null);
            Assert.That(Shader.GetGlobalTexture("_MogulSnowMask"), Is.SameAs(map.SnowMask));

            // The rendered terrain and the simulation's height field agree.
            foreach (var p in new[] { new Vector3(2048f, 0f, 300f), new Vector3(1500f, 0f, 2500f), new Vector3(3100f, 0f, 3300f) })
            {
                var terrain = loader.Terrains.First(t => Contains(t, p));
                var rendered = terrain.SampleHeight(p) + terrain.transform.position.y;
                Assert.That(rendered, Is.EqualTo(Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(loader.AltitudeAt(p))).Within(0.5f), $"height at {p}");
            }
        }

        [UnityTest]
        public IEnumerator TheValleyIsAtTheReferenceAltitudeAndTheApronIsGentle()
        {
            yield return NewGame();
            var loader = Loader;
            var regions = new MapRegions(loader.Map.Settings.Settings);
            var x = MapAltitude.MapSize * 0.5f;
            var valleyCentre = new Vector3(x, 0f, regions.ValleyEdgeZ(x) * 0.5f);
            Assert.That(loader.AltitudeAt(valleyCentre), Is.EqualTo(Mogul.Simulation.Terrain.MapProfile.Base.ValleyFloor).Within(15f));

            // The apron outside the start area: the foot there was reshaped into a longer climb from about 120 m above
            // the valley edge (game-terrain-gentler-mountain-foot), so the gentle apron is measured along the whole strip.
            var gentle = 0f;
            for (var ax = loader.Map.Settings.Settings.EdgeMargin; ax <= MapAltitude.MapSize - loader.Map.Settings.Settings.EdgeMargin; ax += 50f)
            {
                var az = regions.ValleyEdgeZ(ax) + loader.Map.Settings.Settings.ApronDepth * 0.5f;
                if (loader.Heights.SteepnessAt(ax, az) <= 10f)
                {
                    gentle += 50f;
                }
            }

            Assert.That(gentle, Is.GreaterThanOrEqualTo(400f), "metres of apron at 10° or gentler halfway up");
        }

        /// <summary>
        /// The base map's own checks look from the overview pose of game-play-scene; a new game now opens at the start
        /// view, so they put the camera rig there first (with Ignore limits, as the profiler does).
        /// </summary>
        private static IEnumerator ShowTheOverview(BaseMapLoader loader)
        {
            Assert.That(CameraRig.Current, Is.Not.Null, "the Game scene has the camera rig");
            CameraOverview.Apply(CameraRig.Current, loader.Heights, loader.Profile);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheOverviewShowsTheValleyInFrontAndTheSummit()
        {
            yield return NewGame();
            var loader = Loader;
            yield return ShowTheOverview(loader);
            var camera = Camera.main;
            Assert.That(camera, Is.Not.Null);

            var field = loader.Heights;
            var summit = Vector3.zero;
            var best = float.MinValue;
            for (var z = 0; z < field.SizeZ; z += 8)
            {
                for (var x = 0; x < field.SizeX; x += 8)
                {
                    if (field.Heights[z * field.SizeX + x] > best)
                    {
                        best = field.Heights[z * field.SizeX + x];
                        summit = new Vector3(x * field.Spacing, Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(best), z * field.Spacing);
                    }
                }
            }

            var regions = new MapRegions(loader.Map.Settings.Settings);
            var valley = new Vector3(2048f, 0f, regions.ValleyEdgeZ(2048f) * 0.5f);
            AssertInView(camera, summit, "summit");
            AssertInView(camera, valley, "valley centre");
            Assert.That(camera.WorldToViewportPoint(valley).y, Is.LessThan(0.5f), "the valley is in the lower half, in front");
            Assert.That(camera.farClipPlane, Is.GreaterThan(9000f), "the backdrop is drawn");
        }

        [UnityTest]
        public IEnumerator TwoNewGamesShowTheSameMap()
        {
            yield return NewGame();
            var first = Snapshot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNavigator.GameScene && Loader != null && Loader.IsLoaded, "second game");
            var second = Snapshot();
            Assert.That(second.trees, Is.EqualTo(first.trees));
            Assert.That(second.shacks, Is.EqualTo(first.shacks));
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator EditingTheLiveTerrainLeavesTheCommittedTilesAlone()
        {
            yield return NewGame();
            var loader = Loader;
            var committed = loader.Map.Tiles[0];
            var path = UnityEditor.AssetDatabase.GetAssetPath(committed);
            var fileBefore = FileHash(path);
            var dataBefore = DataHash(committed);

            // Dig a hole and fell a tree in the live game.
            var live = loader.Terrains[0].terrainData;
            var patch = new float[16, 16];
            live.SetHeights(512, 512, patch);
            var trees = live.treeInstances.ToList();
            trees.RemoveAt(0);
            live.SetTreeInstances(trees.ToArray(), false);
            Assert.That(live.treeInstanceCount, Is.EqualTo(committed.treeInstanceCount - 1));
            yield return null;

            // Leaving the game destroys the clones; the asset in memory and on disk is unchanged.
            yield return LoadScene(SceneNavigator.MainMenuScene);
            UnityEditor.AssetDatabase.SaveAssets();
            Assert.That(DataHash(committed), Is.EqualTo(dataBefore));
            Assert.That(FileHash(path), Is.EqualTo(fileBefore));
        }

        private static string FileHash(string assetPath)
        {
            using var md5 = MD5.Create();
            return System.BitConverter.ToString(md5.ComputeHash(File.ReadAllBytes(Path.GetFullPath(assetPath))));
        }
#endif

        private static string DataHash(TerrainData data)
        {
            var heights = data.GetHeights(0, 0, data.heightmapResolution, data.heightmapResolution);
            var sum = 0d;
            for (var z = 0; z < heights.GetLength(0); z += 3)
            {
                for (var x = 0; x < heights.GetLength(1); x += 3)
                {
                    sum += heights[z, x] * (1 + (x * 31 + z) % 97);
                }
            }

            var treeSum = data.treeInstances.Sum(t => (double)t.position.x + t.position.z * 3 + t.prototypeIndex);
            return $"{sum:R}/{data.treeInstanceCount}/{treeSum:R}";
        }

        private static (int trees, List<Vector3> shacks) Snapshot()
        {
            var loader = Loader;
            var trees = loader.Terrains.Sum(t => t.terrainData.treeInstanceCount);
            var shacks = loader.Shacks.Select(s => s.transform.position).ToList();
            return (trees, shacks);
        }

        private static bool Contains(Terrain terrain, Vector3 p)
        {
            var origin = terrain.transform.position;
            var size = terrain.terrainData.size;
            return p.x >= origin.x && p.z >= origin.z && p.x < origin.x + size.x && p.z < origin.z + size.z;
        }

        private static void AssertInView(Camera camera, Vector3 world, string what)
        {
            var v = camera.WorldToViewportPoint(world);
            Assert.That(v.z > 0f && v.x > 0.02f && v.x < 0.98f && v.y > 0.02f && v.y < 0.98f, Is.True, $"{what} at viewport {v}");
        }
    }
}
