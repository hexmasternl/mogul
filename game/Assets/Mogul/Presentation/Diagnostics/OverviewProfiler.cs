#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Mogul.Presentation.Terrain;
using Mogul.Presentation.Weather;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mogul.Presentation.Diagnostics
{
    /// <summary>
    /// Development-build profiling of the overview (task 9.1). Started with <c>-mogulProfileOverview &lt;report path&gt;</c>:
    /// switches to the Medium quality level, starts a game, turns heavy snow on, lets it settle, records CPU and
    /// GPU frame times for 600 frames with the frame timing manager, writes a report and quits.
    /// </summary>
    public sealed class OverviewProfiler : MonoBehaviour
    {
        private const string Flag = "-mogulProfileOverview";
        private const int Frames = 300;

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

            var go = new GameObject("Overview profiler");
            DontDestroyOnLoad(go);
            go.AddComponent<OverviewProfiler>()._report = args[at + 1];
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

            var watch = System.Diagnostics.Stopwatch.StartNew();
            var load = SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single);
            while (!load.isDone)
            {
                yield return null;
            }

            var sceneSeconds = watch.Elapsed.TotalSeconds;
            var loader = FindAnyObjectByType<BaseMapLoader>();
            SnowPresenter.Current.SetRate(SnowPresenter.HeavyRateCmPerHour);
            yield return new WaitForSecondsRealtime(5f); // the snow fills its box (4 s lifetime) or dies out

            var flakes = SnowPresenter.Current.ParticleCount;
            var lods = string.Join(" / ", loader.Trees.VisiblePerLod);
            var phases = new StringBuilder();

            // 1. Everything, with heavy snow.
            yield return Measure("Everything, heavy snow", phases);

            // 2. Snow off (particles gone).
            SnowPresenter.Current.SetRate(0f);
            yield return new WaitForSecondsRealtime(5f); // the snow fills its box (4 s lifetime) or dies out

            yield return Measure("Snow off", phases);

            // 3. Terrain trees and rocks off (both are terrain tree instances).
            loader.Trees.enabled = false;

            yield return Measure("Snow off, no trees or rocks", phases);

            // 4. No terrain, shacks or backdrop: sky, UI and the frame's fixed cost.
            foreach (var terrain in loader.Terrains)
            {
                terrain.drawHeightmap = false;
            }

            foreach (var shack in loader.Shacks)
            {
                shack.SetActive(false);
            }

            loader.Backdrop.SetActive(false);
            yield return Measure("Sky and UI only", phases);

            var text = new StringBuilder();
            text.AppendLine($"Mogul overview profile, {System.DateTime.Now:yyyy-MM-dd HH:mm}");
            text.AppendLine($"Device: {SystemInfo.deviceModel}; CPU {SystemInfo.processorType}; GPU {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType})");
            text.AppendLine($"Screen {Screen.width}x{Screen.height}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, vSync {QualitySettings.vSyncCount}");
            text.AppendLine($"Heavy snow: {flakes} flakes alive; trees and rocks drawn per LOD: {lods} of {loader.Trees.InstanceCount}");
            text.AppendLine(string.Format(CultureInfo.InvariantCulture, "Base map load (BaseMapLoader): {0:F2} s; whole Game scene: {1:F2} s", loader.LoadSeconds, sceneSeconds));
            text.Append(phases);
            File.WriteAllText(_report, text.ToString());
            Application.Quit();
        }

        private static IEnumerator Measure(string phase, StringBuilder into)
        {
            for (var i = 0; i < 30; i++)
            {
                yield return null;
            }

            var cpu = new double[Frames];
            var gpu = new double[Frames];
            var timings = new FrameTiming[1];
            for (var i = 0; i < Frames; i++)
            {
                yield return null;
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
        }

        private static string Line(string what, double[] values)
        {
            var valid = values.Where(v => v > 0).OrderBy(v => v).ToArray();
            if (valid.Length == 0)
            {
                return what + ": no timings (frame timing stats off?)";
            }

            return string.Format(CultureInfo.InvariantCulture, "{0} ms: median {1:F2}, p95 {2:F2}, max {3:F2} ({4} frames)",
                what, valid[valid.Length / 2], valid[(int)(valid.Length * 0.95)], valid[valid.Length - 1], valid.Length);
        }
    }
}
#endif
