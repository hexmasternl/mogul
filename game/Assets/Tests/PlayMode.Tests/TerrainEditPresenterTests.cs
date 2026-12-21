using System.Collections;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Viewing;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>Terrain edits reaching the drawn tiles (game-play-terrain-editor task 2.2).</summary>
    public sealed class TerrainEditPresenterTests : MogulUiFixture
    {
        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        private static GameSession Session => SimulationRunner.Current.Session;

        private IEnumerator NewGame()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => CoverRemovalTests.Loader is { IsLoaded: true } && SimulationRunner.Current != null
                                       && SimulationRunner.Current.Session != null
                                       && Object.FindAnyObjectByType<TerrainEditPresenter>() != null, "Game scene with the terrain edit presenter");
            yield return null;
            Session.InPlayArea = _ => true;
        }

        /// <summary>A spot near <paramref name="near"/> where a flatten of <paramref name="side"/> m is valid.</summary>
        internal static FlattenPlan ValidPlan(GameSession session, float2 near, float side)
        {
            for (var r = 0f; r < 600f; r += 24f)
            {
                for (var a = 0; a < 12; a++)
                {
                    var p = near + r * new float2(math.cos(a * math.PI / 6f), math.sin(a * math.PI / 6f));
                    var plan = session.PlanFlatten(p, side);
                    if (plan.Volume > 10f && session.CheckFlatten(plan).Count == 0)
                    {
                        return plan;
                    }
                }
            }

            Assert.Fail("no valid flatten spot found");
            return null;
        }

        private static float TileHeight(BaseMapLoader loader, int x, int z, out bool found)
        {
            // Any tile that holds the sample (border samples are in two or four).
            foreach (var (tile, tx, tz) in Tiles(loader))
            {
                var res = tile.terrainData.heightmapResolution;
                var lx = x - tx * (res - 1);
                var lz = z - tz * (res - 1);
                if (lx >= 0 && lz >= 0 && lx < res && lz < res)
                {
                    found = true;
                    return tile.terrainData.GetHeight(lx, lz);
                }
            }

            found = false;
            return float.NaN;
        }

        private static (UnityEngine.Terrain Tile, int Tx, int Tz)[] Tiles(BaseMapLoader loader) =>
            Enumerable.Range(0, loader.Terrains.Length)
                .Select(i => (loader.Terrains[i], i % BaseMapDefinition.TilesPerSide, i / BaseMapDefinition.TilesPerSide)).ToArray();

        [UnityTest]
        public IEnumerator AfterAFlatten_TheTilesAndTheCameraReadTheFlatHeight_AndNothingOutsideChanges()
        {
            yield return NewGame();
            var loader = CoverRemovalTests.Loader;
            var plan = ValidPlan(Session, new float2(1500f, 1500f), 24f);
            var r = plan.Region;
            var ring = new (int X, int Z, float H)[(r.Width + 2) * 2 + r.Height * 2];
            var k = 0;
            for (var x = r.XMin - 1; x <= r.XMax; x++)
            {
                ring[k++] = (x, r.YMin - 1, TileHeight(loader, x, r.YMin - 1, out _));
                ring[k++] = (x, r.YMax, TileHeight(loader, x, r.YMax, out _));
            }

            for (var z = r.YMin; z < r.YMax; z++)
            {
                ring[k++] = (r.XMin - 1, z, TileHeight(loader, r.XMin - 1, z, out _));
                ring[k++] = (r.XMax, z, TileHeight(loader, r.XMax, z, out _));
            }

            Assert.IsTrue(Session.Flatten(plan).Applied);
            yield return null;

            var worldFlat = Mogul.Simulation.Terrain.MapProfile.Base.ToWorldY(plan.FlatHeight);
            foreach (var offset in new[] { float2.zero, new float2(8f, 0f), new float2(-6f, 9f), new float2(10f, -10f) })
            {
                var p = plan.Centre + offset;
                var tile = loader.Terrains.First(t => p.x >= t.transform.position.x && p.y >= t.transform.position.z
                                                      && p.x <= t.transform.position.x + t.terrainData.size.x
                                                      && p.y <= t.transform.position.z + t.terrainData.size.z);
                var sampled = tile.SampleHeight(new Vector3(p.x, 0f, p.y)) + tile.transform.position.y;
                Assert.AreEqual(worldFlat, sampled, 0.05f, $"the drawn ground at {p} is flat");
            }

            foreach (var (x, z, h) in ring)
            {
                Assert.AreEqual(h, TileHeight(loader, x, z, out _), 1e-6f, $"sample {x}, {z} outside the region is unchanged");
            }

            var rig = Object.FindAnyObjectByType<CameraRig>();
            Assert.IsNotNull(rig);
            Assert.AreEqual(worldFlat, rig.GroundY(plan.Centre), 0.05f, "the camera reads the new ground");
        }

        [UnityTest]
        public IEnumerator AFlattenAcrossTheFourTileCorner_KeepsTheBordersEqual()
        {
            yield return NewGame();
            var loader = CoverRemovalTests.Loader;
            var field = Session.Field;
            var corner = new float2(field.WidthMetres, field.DepthMetres) * 0.5f;
            var plan = TerrainFlatten.Plan(field, corner, 40f, Session.FlattenLimits);
            plan.ApplyTo(field);
            Assert.AreEqual(4, TerrainEditPresenter.WriteTiles(loader, field, plan.Region), "all four tiles are written");
            yield return null;

            var res = loader.Terrains[0].terrainData.heightmapResolution;
            var border = res - 1;
            var r = plan.Region;
            for (var i = r.YMin; i < r.YMax; i++)
            {
                // Vertical border x = border: tile (0, tz) right column and tile (1, tz) left column.
                var tz = i < border ? 0 : 1;
                var lz = i - tz * border;
                Assert.AreEqual(loader.Terrains[tz * 2].terrainData.GetHeight(border, lz), loader.Terrains[tz * 2 + 1].terrainData.GetHeight(0, lz), 1e-4f,
                    $"row {i}");
                var expected = (field[border, i] - Mogul.Simulation.Terrain.MapProfile.Base.StoredMin) / Mogul.Simulation.Terrain.MapProfile.Base.StoredRange * Mogul.Simulation.Terrain.MapProfile.Base.StoredRange;
                Assert.AreEqual(expected, loader.Terrains[tz * 2 + 1].terrainData.GetHeight(0, lz), 0.05f);
            }

            for (var i = r.XMin; i < r.XMax; i++)
            {
                var tx = i < border ? 0 : 1;
                var lx = i - tx * border;
                Assert.AreEqual(loader.Terrains[tx].terrainData.GetHeight(lx, border), loader.Terrains[2 + tx].terrainData.GetHeight(lx, 0), 1e-4f,
                    $"column {i}");
            }
        }
    }
}
