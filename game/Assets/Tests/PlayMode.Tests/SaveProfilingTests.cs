using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Saving;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace Mogul.Tests
{
    /// <summary>
    /// The cost of saving an MVP-size resort on the real base map (game-save-game task 3.5, design §6): the snapshot on
    /// the main thread stays under 8 ms, and no frame during a save runs more than 16 ms over the frames before it.
    /// Writes Builds/TestResults/save-profile.txt.
    /// </summary>
    public sealed class SaveProfilingTests : SaveFixture
    {
        public const double SnapshotBudgetMs = 8.0;
        public const double FrameSpikeBudgetMs = 16.0;
        public const int MvpTowLifts = 6;
        public const int MvpFlattens = 3;

        [UnityTest]
        public IEnumerator SavingAnMvpResort_StaysInsideTheFrameBudget()
        {
            yield return NewGame();
            var lifts = BuildMvpResort(out var flattens);
            Assert.GreaterOrEqual(lifts, 3, "enough tow lifts for an MVP resort were placed");
            PlayOn(120.0);

            // Snapshot: the main-thread part (Capture plus the map, snow and camera view). The first pays JIT.
            Service.Snapshot(Game);
            var snapshotMs = new List<double>();
            for (var i = 0; i < 10; i++)
            {
                var watch = Stopwatch.StartNew();
                Service.Snapshot(Game);
                watch.Stop();
                snapshotMs.Add(watch.Elapsed.TotalMilliseconds);
            }

            // Frames: a baseline of plain frames, then the frames while a save runs.
            yield return SaveAndWait(); // warm up the encoder and the file system
            var baseline = new List<double>();
            for (var i = 0; i < 60; i++)
            {
                var start = Time.realtimeSinceStartupAsDouble;
                yield return null;
                baseline.Add((Time.realtimeSinceStartupAsDouble - start) * 1000.0);
            }

            var during = new List<double>();
            var saveCall = Stopwatch.StartNew();
            Service.Save(SaveReason.Autosave);
            saveCall.Stop();
            while (Service.IsSaving)
            {
                var start = Time.realtimeSinceStartupAsDouble;
                yield return null;
                during.Add((Time.realtimeSinceStartupAsDouble - start) * 1000.0);
                Assert.Less(during.Count, 5000, "the save finishes");
            }

            var size = new FileInfo(MainFile).Length;
            var worstBaseline = baseline.Max();
            var worstDuring = during.Count > 0 ? during.Max() : 0.0;
            var report =
                $"Save profile (game-save-game task 3.5), real base map, {lifts} tow lifts, {flattens} flattens, {Game.Clock.Steps} steps\n"
                + $"snapshot (main thread): mean {snapshotMs.Average():0.000} ms, worst {snapshotMs.Max():0.000} ms (budget {SnapshotBudgetMs} ms)\n"
                + $"Save() call on the main thread: {saveCall.Elapsed.TotalMilliseconds:0.000} ms\n"
                + $"frames before: worst {worstBaseline:0.00} ms; frames during the save ({during.Count}): worst {worstDuring:0.00} ms "
                + $"(spike budget +{FrameSpikeBudgetMs} ms)\n"
                + $"file: {size} bytes ({SaveFormat.PreferredCodec})\n";
            Debug.Log(report);
            var folder = Path.Combine(Application.dataPath, "..", "..", "Builds", "TestResults");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "save-profile.txt"), report);

            Assert.Less(snapshotMs.Average(), SnapshotBudgetMs, "mean snapshot");
            Assert.Less(snapshotMs.Max(), SnapshotBudgetMs, "worst snapshot");
            Assert.Less(saveCall.Elapsed.TotalMilliseconds, SnapshotBudgetMs + 2.0, "the Save() call is the snapshot plus starting the worker");
            Assert.Less(worstDuring, worstBaseline + FrameSpikeBudgetMs, "no frame during the save is more than 16 ms over the frames before");
        }

        /// <summary>Places up to <see cref="MvpTowLifts"/> T-bars and <see cref="MvpFlattens"/> flattens on the real map.</summary>
        private static int BuildMvpResort(out int flattens)
        {
            var session = Game;
            session.InPlayArea = _ => true;
            var field = session.Field;
            var centre = new float2(field.WidthMetres, field.DepthMetres) * 0.5f;
            var built = 0;
            for (var z = 200f; z < field.DepthMetres - 400f && built < MvpTowLifts; z += 140f)
            {
                for (var x = 200f; x < field.WidthMetres - 200f && built < MvpTowLifts; x += 140f)
                {
                    var p = new float2(x, z);
                    var uphill = new float2(field.AltitudeAt(x + 4f, z) - field.AltitudeAt(x - 4f, z), field.AltitudeAt(x, z + 4f) - field.AltitudeAt(x, z - 4f));
                    if (math.lengthsq(uphill) < 1e-4f)
                    {
                        continue;
                    }

                    foreach (var type in new[] { TowLiftCatalogue.ButtonId, TowLiftCatalogue.TBarId })
                    {
                        if (new BuildTowLiftCommand(type, p, p + math.normalize(uphill) * 250f).Execute(session).Built)
                        {
                            built++;
                            break;
                        }
                    }
                }
            }

            flattens = 0;
            for (var i = 0; i < 40 && flattens < MvpFlattens; i++)
            {
                var spot = centre + new float2(97f * (i % 7) - 300f, 113f * (i / 7) - 300f);
                if (session.Flatten(session.PlanFlatten(spot, 24f)).Applied)
                {
                    flattens++;
                }
            }

            return built;
        }
    }
}
