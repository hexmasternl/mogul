using System;
using System.IO;
using System.Linq;
using Mogul.Editor.Balance;
using NUnit.Framework;
using UnityEditor;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// <c>Mogul ▸ Balance ▸ Run starter resort season</c> (starter-resort-economy "Export from the editor";
    /// game-economy-early-game-balance 2.3). The menu item runs the whole season (minutes), so this calls its export step
    /// with a three-day run into a temporary folder.
    /// </summary>
    public sealed class StarterResortMenuTests
    {
        [Test]
        public void TheMenuItem_IsRegistered()
        {
            var method = typeof(StarterResortMenu).GetMethod(nameof(StarterResortMenu.RunSeason));
            var item = (MenuItem)Attribute.GetCustomAttribute(method, typeof(MenuItem));
            Assert.IsNotNull(item);
            Assert.AreEqual("Mogul/Balance/Run starter resort season", item.menuItem);
        }

        [Test]
        [Timeout(300_000)]
        public void ExportFromTheEditor_WritesTheCsvWithARowPerDay_AndLogsItsPath()
        {
            var folder = Path.Combine(Path.GetTempPath(), "mogul-starter-resort-" + Guid.NewGuid().ToString("N"));
            try
            {
                var run = StarterResortRun.Run(new DateTime(2027, 1, 10), new DateTime(2027, 1, 12));
                UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Log, new System.Text.RegularExpressions.Regex("Starter resort season report .*starter-resort-.*\\.csv"));
                var path = StarterResortMenu.Export(run, folder);
                Assert.IsTrue(File.Exists(path), path);
                StringAssert.StartsWith("starter-resort-", Path.GetFileName(path));
                var lines = File.ReadAllLines(path);
                Assert.AreEqual(3, lines.Count(l => l.StartsWith("2027-01-")), "a row per day");
                StringAssert.StartsWith("Date,", lines[0]);
                Assert.AreEqual("Target,Required,Measured,Met", lines.Where(l => l.Length > 0).Reverse().Skip(3).First());
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }
    }
}
