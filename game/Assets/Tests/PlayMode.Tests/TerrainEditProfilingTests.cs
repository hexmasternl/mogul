using System.Collections;
using System.Diagnostics;
using System.IO;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace Mogul.Tests
{
    /// <summary>
    /// The cost of the largest flatten (80 m square, 30 m band) across the four-tile corner
    /// (game-play-terrain-editor task 2.3). Writes Builds/TestResults/flatten-profile.txt.
    /// </summary>
    public sealed class TerrainEditProfilingTests : MogulUiFixture
    {
        /// <summary>Above this the tile sync would move to the next frame (design, Risks).</summary>
        public const double FrameBudgetMs = 8.0;

        [UnityTearDown]
        public IEnumerator LeaveTheGame() => LeaveToEmptyScene();

        [UnityTest]
        public IEnumerator LargestFlatten_AcrossTheFourTileCorner_StaysUnder8Ms()
        {
            Boot();
            yield return LoadMainMenu();
            Click(Q("new-game"));
            yield return WaitFor(() => CoverRemovalTests.Loader is { IsLoaded: true } && SimulationRunner.Current?.Session != null, "Game scene");
            yield return null;
            var session = SimulationRunner.Current.Session;
            var loader = CoverRemovalTests.Loader;
            var corner = new float2(session.Field.WidthMetres, session.Field.DepthMetres) * 0.5f;

            var report = "";
            var tiles = 0;
            double editMs = 0, syncMs = 0;
            // The first edit in a game pays one-off costs (JIT, first heightmap upload); the second is the steady cost.
            foreach (var (label, offset) in new[] { ("first edit", 0f), ("second edit", 6f) })
            {
                var planWatch = Stopwatch.StartNew();
                var plan = TerrainFlatten.Plan(session.Field, corner + offset, 80f, session.FlattenLimits);
                planWatch.Stop();
                Assert.AreEqual(80f, plan.Side);

                var applyWatch = Stopwatch.StartNew();
                plan.ApplyTo(session.Field);
                applyWatch.Stop();
                var tilesWatch = Stopwatch.StartNew();
                var pending = new System.Collections.Generic.List<TerrainData>();
                tiles = TerrainEditPresenter.WriteTiles(loader, session.Field, plan.Region, pending);
                tilesWatch.Stop();
                // The presenter syncs one tile per frame; measure each.
                var perTile = new System.Collections.Generic.List<string>();
                var worstTile = 0.0;
                var allTiles = 0.0;
                foreach (var data in pending)
                {
                    var syncWatch = Stopwatch.StartNew();
                    data.SyncHeightmap();
                    syncWatch.Stop();
                    var ms = syncWatch.Elapsed.TotalMilliseconds;
                    perTile.Add(ms.ToString("0.00"));
                    worstTile = System.Math.Max(worstTile, ms);
                    allTiles += ms;
                    yield return null;
                }

                var frameStart = Time.realtimeSinceStartupAsDouble;
                yield return null;
                var nextFrameMs = (Time.realtimeSinceStartupAsDouble - frameStart) * 1000.0;

                editMs = applyWatch.Elapsed.TotalMilliseconds + tilesWatch.Elapsed.TotalMilliseconds;
                syncMs = System.Math.Max(syncMs, worstTile);
                report +=
                    $"{label}: 80 m square, {plan.Band:0} m band, {plan.Region.Width} x {plan.Region.Height} samples, across the four-tile corner\n"
                    + $"  plan: {planWatch.Elapsed.TotalMilliseconds:0.00} ms (while the mask is pinned, not on the apply frame)\n"
                    + $"  apply to height field: {applyWatch.Elapsed.TotalMilliseconds:0.00} ms\n"
                    + $"  write {tiles} tiles (SetHeightsDelayLOD): {tilesWatch.Elapsed.TotalMilliseconds:0.00} ms\n"
                    + $"  apply frame total: {editMs:0.00} ms (budget {FrameBudgetMs} ms)\n"
                    + $"  sync {pending.Count} tiles (SyncHeightmap, one per frame after the edit): {string.Join(", ", perTile)} ms (total {allTiles:0.00} ms)\n"
                    + $"  next frame: {nextFrameMs:0.0} ms (editor, batch mode)\n";
            }
            Debug.Log("[FlattenProfile]\n" + report);
            var folder = Path.Combine(Application.dataPath, "..", "..", "Builds", "TestResults");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "flatten-profile.txt"), report);

            Assert.AreEqual(4, tiles);
            Assert.Less(editMs, FrameBudgetMs, report);
            Assert.Less(syncMs, FrameBudgetMs, "worst single-tile sync\n" + report);
        }
    }
}
