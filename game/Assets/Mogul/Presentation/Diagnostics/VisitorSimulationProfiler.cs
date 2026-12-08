#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Presentation.Session;
using Mogul.Presentation.Viewing;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Visitors;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mogul.Presentation.Diagnostics
{
    /// <summary>
    /// Development-build profiling of 500 visitors as full agents (game-play-visitor-spawning 8.2). Started with
    /// <c>-mogulProfileVisitors &lt;report path&gt;</c>: Medium quality at 1920x1080, loads the Game scene, builds up to
    /// three T-bar loops (a T-bar and a slope from its top back to its base) on the real terrain near the start view,
    /// a hotel beside each, puts 500 stay guests in them the evening before a January Tuesday, runs the night through,
    /// and measures frame times, the simulation step and the visitor drawing at 1x and 3x game speed with the camera on
    /// the first loop. The profiler drives the session itself (runner speed 0) so it can time the steps.
    /// </summary>
    public sealed class VisitorSimulationProfiler : MonoBehaviour
    {
        private const string Flag = "-mogulProfileVisitors";
        private const int VisitorCount = 500;
        private const int Frames = 600;
        private const int Loops = 3;

        private string _report;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfAsked()
        {
            var args = System.Environment.GetCommandLineArgs();
            var at = System.Array.IndexOf(args, Flag);
            if (at < 0 || at + 1 >= args.Length)
            {
                return;
            }

            var go = new GameObject("Visitor simulation profiler");
            DontDestroyOnLoad(go);
            go.AddComponent<VisitorSimulationProfiler>()._report = args[at + 1];
        }

        private IEnumerator Start()
        {
            QualitySettings.SetQualityLevel(QualitySettings.names.ToList().IndexOf("Medium"), true);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            for (var i = 0; i < 10; i++)
            {
                yield return null;
            }

            var load = SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            for (var i = 0; i < 10; i++)
            {
                yield return null;
            }

            var text = new StringBuilder();
            text.AppendLine($"Mogul visitor simulation profile, {System.DateTime.Now:yyyy-MM-dd HH:mm}");
            text.AppendLine($"Device: {SystemInfo.deviceModel}; CPU {SystemInfo.processorType}; GPU {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType})");
            text.AppendLine($"Screen {Screen.width}x{Screen.height}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, vSync {QualitySettings.vSyncCount}");

            var runner = SimulationRunner.Current;
            var session = runner != null ? runner.EnsureSession() : null;
            var rig = CameraRig.Current;
            var source = runner != null ? runner.GetComponent<VisitorRenderSource>() : null;
            if (session == null || rig == null || source == null)
            {
                text.AppendLine("No game session, camera rig or visitor render source: not measured");
                Finish(text);
                yield break;
            }

            runner.GameSpeed = 0f; // this profiler advances the session itself
            session.InPlayArea = _ => true;
            session.BalanceTaler = 100_000_000;

            var loops = BuildLoops(session, rig.Settings.StartView.Focus, Loops, text);
            if (loops.Count == 0)
            {
                text.AppendLine("No T-bar loop could be built near the start view: not measured");
                Finish(text);
                yield break;
            }

            text.AppendLine(string.Format(CultureInfo.InvariantCulture, "Ski loop: {0}; network {1} nodes, {2} edges",
                session.VisitorWorld.Network.HasSkiLoop, session.VisitorWorld.Network.Nodes.Count, session.VisitorWorld.Network.Edges.Count));

            // The camera on the first loop, close enough that the visitors are drawn at LOD0/LOD1.
            var first = loops[0];
            var mid = (first.Base + first.Top) * 0.5f;
            var heading = math.degrees(math.atan2(first.Top.x - first.Base.x, first.Top.y - first.Base.y)) + 90f;
            rig.SetView(new Simulation.Viewing.CameraView(mid, heading, 35f, 260f));

            // Baseline: the same view without visitors.
            yield return Measure("Loops built, no visitors, 1x", session, source, 1f, text);

            // 500 stay guests arrive the evening before a January Tuesday and go out in the morning.
            var target = VisitorSystem.At(VisitorSim(2027, 1, 12), 0.0);
            session.Calendar.Set(VisitorSystem.At(VisitorSystem.DayOf(target) - 1, 19.0));
            var world = session.VisitorWorld;
            var homes = world.Accommodations.Where(h => h.Kind == VisitorHomeKind.Hotel).ToList();
            var spawned = 0;
            var g = 0;
            while (spawned < VisitorCount)
            {
                var size = math.min(4, VisitorCount - spawned);
                session.Visitors.Spawn(world, VisitorKind.StayGuest, homes[g % homes.Count], size, 7, session.Calendar.GameSeconds);
                spawned += size;
                g++;
            }

            foreach (var v in session.Visitors.Registry.All)
            {
                v.Skill = VisitorSkill.Expert; // every guest may ski every slope colour the terrain gave
            }

            var watch = System.Diagnostics.Stopwatch.StartNew();
            var until = VisitorSystem.At(VisitorSystem.DayOf(target), 10.5);
            var steps = 0;
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
                steps++;
                if (steps % 2000 == 0)
                {
                    yield return null;
                }
            }

            text.AppendLine(string.Format(CultureInfo.InvariantCulture, "Fast-forward 19:00 to 10:30: {0} steps in {1:F2} s ({2:F3} ms a step)",
                steps, watch.Elapsed.TotalSeconds, watch.Elapsed.TotalMilliseconds / math.max(1, steps)));
            text.AppendLine(States(session));

            yield return Measure($"{session.Visitors.Registry.Count} visitors, 10:30, 1x", session, source, 1f, text);
            text.AppendLine(States(session));
            yield return Measure($"{session.Visitors.Registry.Count} visitors, 3x", session, source, 3f, text);
            text.AppendLine(States(session));
            // Hyper speed (game-hud-time-controls 6.1): the top factor of the speed table.
            var hyper = session.Speed.FactorOf(GameSpeed.Hyper);
            var stepsBefore = session.Clock.Steps;
            var simulatedBefore = session.Clock.SimulatedSeconds;
            yield return Measure($"{session.Visitors.Registry.Count} visitors, Hyper speed {hyper:0}x", session, source, hyper, text);
            text.AppendLine(string.Format(CultureInfo.InvariantCulture, "  ({0} steps for {1:F1} simulated seconds: no due step skipped)",
                session.Clock.Steps - stepsBefore, session.Clock.SimulatedSeconds - simulatedBefore));
            text.AppendLine(States(session));

            // The 16:00 homeward rush: everyone finishes rides, skis to the zone nearest home and walks back.
            var rush = VisitorSystem.At(VisitorSystem.DayOf(target), 15.9);
            while (session.Calendar.GameSeconds < rush)
            {
                session.Step();
            }

            yield return Measure($"{session.Visitors.Registry.Count} visitors, 15:54 to the homeward walk, 1x", session, source, 1f, text);
            text.AppendLine(States(session));
            Finish(text);
        }

        /// <summary>The local day index of a calendar date (as <see cref="VisitorSystem.DayOf"/> counts days).</summary>
        private static long VisitorSim(int year, int month, int dayOfMonth)
        {
            var target = new System.DateTime(year, month, dayOfMonth);
            for (long d = 0; d < 4000; d++)
            {
                if (Simulation.Time.GameCalendar.LocalDateTimeAt(VisitorSystem.At(d, 12.0)).Date == target)
                {
                    return d;
                }
            }

            return 0;
        }

        private void Finish(StringBuilder text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_report)) ?? ".");
            File.WriteAllText(_report, text.ToString());
            Application.Quit();
        }

        private static string States(GameSession session)
        {
            var counts = session.Visitors.Registry.All.GroupBy(v => v.State).OrderBy(x => x.Key)
                .Select(x => $"{x.Key} {x.Count()}");
            return "  (states at " + VisitorSystem.HourOf(session.Calendar.GameSeconds).ToString("F2", CultureInfo.InvariantCulture) + " h: "
                   + string.Join(", ", counts) + ")";
        }

        private readonly struct Loop
        {
            public Loop(float2 @base, float2 top)
            {
                Base = @base;
                Top = top;
            }

            public float2 Base { get; }

            public float2 Top { get; }
        }

        /// <summary>
        /// Builds up to <paramref name="count"/> T-bars of 300 to 400 m up the fall line (the T-bar minimum is 300 m), nearest to <paramref name="near"/>
        /// first, each with a slope from beside its top back to beside its base and a small hotel 80 m beside the base.
        /// </summary>
        private static List<Loop> BuildLoops(GameSession session, float2 near, int count, StringBuilder into)
        {
            var field = session.Field;
            var loops = new List<Loop>();
            var candidates = new List<(float Distance, float2 At)>();
            for (var z = 80f; z < field.DepthMetres - 80f; z += 40f)
            {
                for (var x = 80f; x < field.WidthMetres - 80f; x += 40f)
                {
                    var d = math.distance(new float2(x, z), near);
                    if (d < 900f)
                    {
                        candidates.Add((d, new float2(x, z)));
                    }
                }
            }

            var tried = 0;
            var towIssues = new Dictionary<string, int>();
            var slopeIssues = new Dictionary<string, int>();
            void Count(Dictionary<string, int> into2, string key) => into2[key] = into2.TryGetValue(key, out var n) ? n + 1 : 1;
            var skippedSteep = 0;
            foreach (var (_, at) in candidates.OrderBy(c => c.Distance))
            {
                if (loops.Count >= count || tried > 600)
                {
                    break;
                }

                if (loops.Any(l => math.distance(l.Base, at) < 250f || math.distance(l.Top, at) < 250f))
                {
                    continue;
                }

                var steep = field.SteepnessAt(at.x, at.y);
                if (steep < 5f || steep > 30f)
                {
                    skippedSteep++;
                    continue;
                }

                var fall = field.FallDirectionAt(at.x, at.y);
                if (math.lengthsq(fall) < 1e-6f)
                {
                    continue;
                }

                tried++;
                var up = -math.normalize(fall);
                var side = new float2(up.y, -up.x);
                foreach (var length in new[] { 400f, 330f })
                {
                    var top = at + up * length;
                    session.DebugInvent(Mogul.Simulation.Research.ResearchCatalogue.TBarLiftId); // the T-bar needs research (game-play-research-panel)
                    var tow = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, at, top).Execute(session);
                    if (!tow.Built)
                    {
                        Count(towIssues, tow.Plan.Issues.Count > 0 ? tow.Plan.Issues[0].Kind.ToString() : "not paid");
                        continue;
                    }

                    var ends = session.LiftEnds().First(e => e.LiftId == tow.Lift.Id);
                    SlopeBuildResult slope = null;
                    foreach (var s in new[] { 1f, -1f })
                    {
                        slope = session.BuildSlope(new SlopeRequest(ends.Exit + s * side * 40f + up * 30f, 120f, ends.Entrance + s * side * 40f - up * 30f, 120f));
                        if (slope.Built)
                        {
                            break;
                        }

                        Count(slopeIssues, slope.Estimate?.Plan?.Issues?.Count > 0 ? slope.Estimate.Plan.Issues[0].Text : slope.Paid.Kind.ToString());
                    }

                    if (!slope.Built)
                    {
                        break; // the T-bar stays, unused; try the next site
                    }

                    session.AddHotel(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular), 18, ends.Entrance - side * 80f - up * 20f);
                    loops.Add(new Loop(at, top));
                    into.AppendLine(string.Format(CultureInfo.InvariantCulture,
                        "Loop {0}: T-bar {1:F0} m from ({2:F0}, {3:F0}) at {4:F1} deg, slope {5} {6:F0} m",
                        loops.Count, length, at.x, at.y, steep, slope.Slope.Colour, slope.Slope.Length));
                    break;
                }
            }

            into.AppendLine(string.Format(CultureInfo.InvariantCulture, "Loop search: {0} candidates, {1} too flat or steep, {2} tried; T-bar refusals: {3}; slope refusals: {4}",
                candidates.Count, skippedSteep, tried, string.Join(", ", towIssues.Select(p => p.Key + " " + p.Value)),
                string.Join(", ", slopeIssues.Select(p => p.Key + " " + p.Value))));
            return loops;
        }

        private static IEnumerator Measure(string phase, GameSession session, VisitorRenderSource source, float speed, StringBuilder into)
        {
            var step = new double[Frames];
            var draw = new double[Frames];
            var cpu = new double[Frames];
            var gpu = new double[Frames];
            var drawn = new double[Frames];
            var timings = new FrameTiming[1];
            var watch = new System.Diagnostics.Stopwatch();
            for (var i = -30; i < Frames; i++)
            {
                watch.Restart();
                session.Advance(Time.deltaTime * speed);
                var ms = watch.Elapsed.TotalMilliseconds;
                yield return null;
                if (i < 0)
                {
                    continue;
                }

                step[i] = ms;
                draw[i] = source.LastFrameMilliseconds;
                drawn[i] = source.Count;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
                {
                    cpu[i] = timings[0].cpuFrameTime;
                    gpu[i] = timings[0].gpuFrameTime;
                }
            }

            into.AppendLine(phase + ":");
            into.AppendLine("  " + Line("CPU frame", cpu));
            into.AppendLine("  " + Line("GPU frame", gpu));
            into.AppendLine("  " + Line("Simulation (session.Advance)", step, true));
            into.AppendLine("  " + Line("Visitor fill + draw", draw, true));
            into.AppendLine(string.Format(CultureInfo.InvariantCulture, "  (visitors drawn: median {0:F0}, max {1:F0})",
                drawn.OrderBy(d => d).ElementAt(Frames / 2), drawn.Max()));
        }

        private static string Line(string what, double[] values, bool keepZeros = false)
        {
            var valid = values.Where(v => keepZeros ? v >= 0 : v > 0).OrderBy(v => v).ToArray();
            if (valid.Length == 0)
            {
                return what + ": no timings (frame timing stats off?)";
            }

            return string.Format(CultureInfo.InvariantCulture, "{0} ms: median {1:F2}, mean {2:F2}, p95 {3:F2}, max {4:F2} ({5} frames)",
                what, valid[valid.Length / 2], valid.Average(), valid[(int)(valid.Length * 0.95)], valid[valid.Length - 1], valid.Length);
        }
    }
}
#endif
