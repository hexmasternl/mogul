using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using Debug = UnityEngine.Debug;

namespace Mogul.Editor
{
    /// <summary>
    /// Command-line build entry points, one per platform build profile:
    /// <code>Unity -batchmode -quit -projectPath game -executeMethod Mogul.Editor.Build.BuildWindows -logFile -</code>
    /// Each builds to <c>&lt;repo&gt;/Builds/&lt;platform&gt;/</c>, stamps the version from the latest Git tag
    /// (or <c>0.0.0-dev</c>), restores the project's version afterwards, and exits non-zero on any failure.
    /// </summary>
    public static class Build
    {
        public const string DevelopmentVersion = "0.0.0-dev";
        public const string ProfilesFolder = "Assets/Settings/Build Profiles";

        private static readonly Regex TagVersion = new(@"^v?(?<version>\d+\.\d+\.\d+)$");

        public static void BuildWindows() => Run("Windows", BuildTarget.StandaloneWindows64, "Mogul.exe");
        public static void BuildMacOS() => Run("macOS", BuildTarget.StandaloneOSX, "Mogul.app");
        public static void BuildLinux() => Run("Linux", BuildTarget.StandaloneLinux64, "Mogul.x86_64");

        public static string RepositoryRoot =>
            Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", ".."));

        private static void Run(string platform, BuildTarget target, string executable)
        {
            var exitCode = 1;
            try
            {
                exitCode = BuildPlatform(platform, target, executable) ? 0 : 1;
            }
            catch (Exception e)
            {
                Debug.LogError($"Mogul build ({platform}) failed: {e}");
            }

            if (UnityEngine.Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        private static bool BuildPlatform(string platform, BuildTarget target, string executable)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            {
                Debug.LogError($"Mogul build ({platform}): the {target} build module is not installed. " +
                               $"Add '{platform} Build Support (IL2CPP)' to this editor in Unity Hub.");
                return false;
            }

            var profilePath = $"{ProfilesFolder}/{platform}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(profilePath);
            if (profile == null)
            {
                Debug.LogError($"Mogul build ({platform}): build profile not found at {profilePath}");
                return false;
            }

            var outputFolder = Path.Combine(RepositoryRoot, "Builds", platform);
            Directory.CreateDirectory(outputFolder);

            var version = VersionFromGit();
            var previousVersion = PlayerSettings.bundleVersion;
            PlayerSettings.bundleVersion = version;
            try
            {
                Debug.Log($"Mogul build ({platform}): version {version} → {outputFolder}");
                var report = BuildPipeline.BuildPlayer(new BuildPlayerWithProfileOptions
                {
                    buildProfile = profile,
                    locationPathName = Path.Combine(outputFolder, executable),
                    options = BuildOptions.None,
                });

                var summary = report.summary;
                if (summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError($"Mogul build ({platform}) {summary.result}: {summary.totalErrors} error(s). See the log above.");
                    return false;
                }

                Debug.Log($"Mogul build ({platform}) succeeded: {summary.totalSize / (1024 * 1024)} MB in {summary.totalTime}");
                return true;
            }
            finally
            {
                // Never leave the stamped version in ProjectSettings.
                PlayerSettings.bundleVersion = previousVersion;
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>The latest <c>major.minor.patch</c> tag (an optional leading <c>v</c> is dropped), or <c>0.0.0-dev</c>.</summary>
        public static string VersionFromGit()
        {
            try
            {
                var start = new ProcessStartInfo("git", "describe --tags --abbrev=0")
                {
                    WorkingDirectory = RepositoryRoot,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                using var process = Process.Start(start);
                var output = process!.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit(10000);
                return ParseTag(process.ExitCode == 0 ? output : null);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Mogul build: could not read Git tags ({e.Message}); using {DevelopmentVersion}");
                return DevelopmentVersion;
            }
        }

        public static string ParseTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                return DevelopmentVersion;
            }

            var match = TagVersion.Match(tag.Trim());
            return match.Success ? match.Groups["version"].Value : DevelopmentVersion;
        }
    }
}
