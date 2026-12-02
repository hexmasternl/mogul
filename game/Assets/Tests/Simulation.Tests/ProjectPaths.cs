using System.IO;
using UnityEngine;

namespace Mogul.Tests
{
    internal static class ProjectPaths
    {
        /// <summary>The Unity project root (<c>game/</c>).</summary>
        public static string Project => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        /// <summary>The repository root.</summary>
        public static string Repository => Path.GetFullPath(Path.Combine(Project, ".."));

        public static string MogulAssets => Path.Combine(Application.dataPath, "Mogul");
    }
}
