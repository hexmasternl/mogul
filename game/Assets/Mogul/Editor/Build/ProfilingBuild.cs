using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using Debug = UnityEngine.Debug;

namespace Mogul.Editor
{
    /// <summary>
    /// A Windows development player for profiling the overview (task 9.1): Mono (so it builds without the IL2CPP
    /// module), frame timing stats on, written to Builds/Profiling. Player settings are put back afterwards.
    /// Run it, then start the player with <c>-mogulProfileOverview &lt;report&gt;</c>.
    /// </summary>
    public static class ProfilingBuild
    {
        public static string OutputFolder => Path.Combine(Build.RepositoryRoot, "Builds", "Profiling");

        [MenuItem("Mogul/Build/Windows profiling player")]
        public static void BuildWindowsProfilingPlayer()
        {
            var ok = BuildPlayer();
            if (UnityEngine.Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        /// <summary>Batch mode: build, run the profile at 1920x1080 and print the report.</summary>
        public static void BuildAndProfile() => BuildAndRun("-mogulProfileOverview", "overview-profile.txt");

        /// <summary>Batch mode: build, run 500 visitors as full agents (game-play-visitor-spawning 8.2) and print the report.</summary>
        public static void BuildAndProfileVisitors() => BuildAndRun("-mogulProfileVisitors", "visitor-profile.txt");

        private static void BuildAndRun(string flag, string reportName)
        {
            var ok = BuildPlayer();
            if (ok)
            {
                var report = Path.Combine(Build.RepositoryRoot, "Builds", "TestResults", reportName);
                if (File.Exists(report))
                {
                    File.Delete(report);
                }

                var player = Process.Start(new ProcessStartInfo
                {
                    FileName = Path.Combine(OutputFolder, "Mogul.exe"),
                    Arguments = $"-screen-width 1920 -screen-height 1080 -screen-fullscreen 0 {flag} \"{report}\"",
                    UseShellExecute = false,
                });
                ok = player.WaitForExit(5 * 60 * 1000) && File.Exists(report);
                Debug.Log(ok ? "[Profile]\n" + File.ReadAllText(report) : "[Profile] the player wrote no report");
            }

            if (UnityEngine.Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }

        private static bool BuildPlayer()
        {
            var standalone = NamedBuildTarget.Standalone;
            var backend = PlayerSettings.GetScriptingBackend(standalone);
            var frameTiming = PlayerSettings.enableFrameTimingStats;
            try
            {
                PlayerSettings.SetScriptingBackend(standalone, ScriptingImplementation.Mono2x);
                PlayerSettings.enableFrameTimingStats = true;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    target = BuildTarget.StandaloneWindows64,
                    targetGroup = BuildTargetGroup.Standalone,
                    locationPathName = Path.Combine(OutputFolder, "Mogul.exe"),
                    options = BuildOptions.Development,
                });
                Debug.Log($"[Profile] build {report.summary.result} in {report.summary.totalTime}");
                return report.summary.result == BuildResult.Succeeded;
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(standalone, backend);
                PlayerSettings.enableFrameTimingStats = frameTiming;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
