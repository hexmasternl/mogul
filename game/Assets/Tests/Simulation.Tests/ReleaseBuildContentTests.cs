using System;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Player;

namespace Mogul.Tests
{
    /// <summary>
    /// Development-only code stays out of release builds (task 7.4): the player scripts compiled as a release
    /// build (what Mogul.Editor.Build ships) have no snow debug panel, no camera read-out and no HUD debug panel; a
    /// development build has them.
    /// </summary>
    public sealed class ReleaseBuildContentTests
    {
        private const string PanelType = "SnowDebugPanel";

        [Test]
        [Category("Slow")]
        public void TheSnowDebugPanelIsOnlyInDevelopmentBuilds() => AssertOnlyInDevelopmentBuilds(PanelType);

        /// <summary>The camera read-out (navigation task 5.2) is development-only too.</summary>
        [Test]
        [Category("Slow")]
        public void TheCameraDebugPanelIsOnlyInDevelopmentBuilds() => AssertOnlyInDevelopmentBuilds("CameraDebugPanel");

        /// <summary>The HUD's sample notifications and balance nudges (game-player-hud task 6.1) are development-only too.</summary>
        [Test]
        [Category("Slow")]
        public void TheHudDebugPanelIsOnlyInDevelopmentBuilds() => AssertOnlyInDevelopmentBuilds("HudDebugPanel");

        /// <summary>The performance overlay and its sampler (game-ui-performance-overlay task 4.2) are development-only too.</summary>
        [Test]
        [Category("Slow")]
        public void ThePerformanceOverlayIsOnlyInDevelopmentBuilds() => AssertOnlyInDevelopmentBuilds("PerformanceOverlay");

        [Test]
        [Category("Slow")]
        public void ThePerformanceSamplerIsOnlyInDevelopmentBuilds() => AssertOnlyInDevelopmentBuilds("PerformanceSampler");

        /// <summary>The "Injure a visitor" control (game-play-ski-patrol-rescue task 5.2) is development-only too.</summary>
        [Test]
        [Category("Slow")]
        public void TheInjureAVisitorControlIsOnlyInDevelopmentBuilds() => AssertOnlyInDevelopmentBuilds("InjureVisitorName");

        private static void AssertOnlyInDevelopmentBuilds(string type)
        {
            // The defines (DEVELOPMENT_BUILD or not) do not depend on the scripting backend; compile with Mono when
            // this editor has no IL2CPP player module, and put the project's setting back afterwards.
            var standalone = NamedBuildTarget.Standalone;
            var backend = PlayerSettings.GetScriptingBackend(standalone);
            try
            {
                PlayerSettings.SetScriptingBackend(standalone, ScriptingImplementation.Mono2x);
                Assert.That(Contains(ScriptCompilationOptions.None, type), Is.False, "release build");
                Assert.That(Contains(ScriptCompilationOptions.DevelopmentBuild, type), Is.True, "development build");
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(standalone, backend);
            }
        }

        /// <summary>Whether the compiled Mogul.UI.dll names the type (type names live in the metadata's string heap).</summary>
        private static bool Contains(ScriptCompilationOptions options, string typeName)
        {
            var output = Path.Combine(Path.GetTempPath(), "mogul-player-scripts-" + Guid.NewGuid().ToString("N"));
            try
            {
                var settings = new ScriptCompilationSettings
                {
                    target = BuildTarget.StandaloneWindows64,
                    group = BuildTargetGroup.Standalone,
                    options = options,
                };
                var result = PlayerBuildInterface.CompilePlayerScripts(settings, output);
                var dll = Path.Combine(output, "Mogul.UI.dll");
                Assert.That(File.Exists(dll), Is.True,
                    $"Mogul.UI.dll compiled ({options}): assemblies [{string.Join(", ", result.assemblies)}], files [{string.Join(", ", Directory.Exists(output) ? Directory.GetFiles(output, "*", SearchOption.AllDirectories) : Array.Empty<string>())}]");
                var bytes = File.ReadAllBytes(dll);
                var needle = Encoding.UTF8.GetBytes(typeName);
                for (var i = 0; i + needle.Length <= bytes.Length; i++)
                {
                    var match = true;
                    for (var j = 0; j < needle.Length && match; j++)
                    {
                        match = bytes[i + j] == needle[j];
                    }

                    if (match)
                    {
                        return true;
                    }
                }

                return false;
            }
            finally
            {
                if (Directory.Exists(output))
                {
                    Directory.Delete(output, true);
                }
            }
        }
    }
}
