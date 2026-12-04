using System.Collections.Generic;
using System.IO;
using Mogul.Simulation.Saving;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>Where saves go on each platform (game-save-game task 3.1, design §5).</summary>
    public sealed class SavePathsTests
    {
        private static string Env(Dictionary<string, string> values, string name) => values.TryGetValue(name, out var v) ? v : null;

        private static string Expected(params string[] parts) => Path.Combine(Path.Combine(parts), "Mogul", "SaveGames");

        [TearDown]
        public void ClearOverride() => SavePaths.Override = null;

        [Test]
        public void Windows_UsesRoamingAppData()
        {
            var dir = SavePaths.DirectoryFor(SavePlatform.Windows, _ => null, @"C:\Users\ann\AppData\Roaming", @"C:\Users\ann");
            Assert.AreEqual(Expected(@"C:\Users\ann\AppData\Roaming"), dir);
        }

        [Test]
        public void Windows_WithoutAppData_FallsBackUnderTheHomeFolder()
        {
            var dir = SavePaths.DirectoryFor(SavePlatform.Windows, _ => null, "", @"C:\Users\ann");
            Assert.AreEqual(Expected(@"C:\Users\ann", "AppData", "Roaming"), dir);
        }

        [Test]
        public void MacOS_UsesApplicationSupport()
        {
            var dir = SavePaths.DirectoryFor(SavePlatform.MacOS, _ => null, "/Users/ann/.config", "/Users/ann");
            Assert.AreEqual(Expected("/Users/ann", "Library", "Application Support"), dir);
        }

        [Test]
        public void Linux_UsesXdgDataHome_WhenSet()
        {
            var env = new Dictionary<string, string> { ["XDG_DATA_HOME"] = "/data/ann" };
            var dir = SavePaths.DirectoryFor(SavePlatform.Linux, n => Env(env, n), "/home/ann/.config", "/home/ann");
            Assert.AreEqual(Expected("/data/ann"), dir);
        }

        [Test]
        public void Linux_FallsBackToLocalShare([Values(null, "", "relative/path")] string xdg)
        {
            // The XDG spec: an unset, empty or relative XDG_DATA_HOME is ignored.
            var env = new Dictionary<string, string> { ["XDG_DATA_HOME"] = xdg };
            var dir = SavePaths.DirectoryFor(SavePlatform.Linux, n => Env(env, n), "/home/ann/.config", "/home/ann");
            Assert.AreEqual(Expected("/home/ann", ".local", "share"), dir);
        }

        [Test]
        public void TheOverride_RedirectsEverySave()
        {
            var temp = Path.Combine(Path.GetTempPath(), "mogul-save-paths-test");
            SavePaths.Override = temp;
            Assert.AreEqual(temp, SavePaths.Directory);
            SavePaths.Override = null;
            StringAssert.EndsWith(Path.Combine("Mogul", "SaveGames"), SavePaths.Directory);
        }

        [Test]
        public void FileNames_ComeFromTheSlug()
        {
            Assert.AreEqual(Path.Combine("dir", "alpenrose.mgl"), SavePaths.FileFor("dir", "alpenrose"));
            Assert.AreEqual(Path.Combine("dir", "alpenrose.mgl.bak"), SavePaths.BackupFor("dir", "alpenrose"));
            Assert.AreEqual(Path.Combine("dir", "alpenrose.mgl.tmp"), SavePaths.TempFor("dir", "alpenrose"));
        }

        [Test]
        public void ThisMachine_IsWindows_InTheEditorUsedForTheseTests()
        {
            // The project's editor and CI run on Windows; the rule itself is covered per platform above.
            if (System.Environment.OSVersion.Platform == System.PlatformID.Win32NT)
            {
                Assert.AreEqual(SavePlatform.Windows, SavePaths.Current);
            }
            else
            {
                Assert.AreNotEqual(SavePlatform.Windows, SavePaths.Current);
            }
        }
    }
}
