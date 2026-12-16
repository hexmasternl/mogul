using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Balance
{
    /// <summary>
    /// <c>Mogul ▸ Balance ▸ Run starter resort season</c> (starter-resort-economy "Export from the editor", design D4): runs
    /// the starter resort's first season and writes its daily money report as <c>Logs/starter-resort-&lt;timestamp&gt;.csv</c>
    /// under the project folder, logging the path. Editor only, so no player build carries it.
    /// </summary>
    public static class StarterResortMenu
    {
        public const string MenuPath = "Mogul/Balance/Run starter resort season";

        [MenuItem(MenuPath)]
        public static void RunSeason()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Starter resort", "Running the first season (a few minutes)…", 0.5f);
                Export(StarterResortRun.Season());
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>Writes <paramref name="run"/>'s report under <paramref name="folder"/> (the project's Logs folder when null) and logs the path.</summary>
        public static string Export(StarterResortRun run, string folder = null)
        {
            var report = StarterResortReport.Of(run);
            folder ??= Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Logs");
            var path = Path.Combine(folder, "starter-resort-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".csv");
            report.WriteCsv(path);
            Debug.Log($"Starter resort season report ({run.Days.Count} days, run {run.Elapsed.TotalSeconds:0} s, targets {(report.AllTargetsMet ? "met" : "NOT met")}): {path}");
            return path;
        }
    }
}
