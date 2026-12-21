using System;
using System.Text;
using Mogul.Editor.Balance;
using NUnit.Framework;

namespace Mogul.Tests.Setup
{
    /// <summary>
    /// Spec game-difficulty "Normal changes nothing" / "Same as before" (game-play-new-game-setup 2.5): the starter-resort
    /// daily money report of a short January slice on Normal equals the output recorded before difficulty existed. The
    /// fixed-seed weather season on Normal is covered by <c>WeatherHarshnessTests</c> against
    /// the base-map fingerprint recorded before the climate presets.
    /// </summary>
    public sealed class NormalDifficultyUnchangedTests
    {
        /// <summary>
        /// The fingerprint of the daily report rows (<see cref="Mogul.Tests.Economy.StarterResortRunTests.RowText"/>) of
        /// 10–12 January 2027, recorded from the game before game-play-new-game-setup changed any code.
        /// </summary>
        private const ulong RecordedReport = 2714798783630060197UL;

        [Test]
        [Timeout(300_000)]
        public void StarterResortDailyReport_OnNormal_EqualsThePreChangeOutput()
        {
            var run = StarterResortRun.Run(new DateTime(2027, 1, 10), new DateTime(2027, 1, 12));
            var hash = 14695981039346656037UL;
            foreach (var d in run.Days)
            {
                var row = Mogul.Tests.Economy.StarterResortRunTests.RowText(d);
                TestContext.WriteLine(row);
                foreach (var b in Encoding.UTF8.GetBytes(row + "\n"))
                {
                    hash = (hash ^ b) * 1099511628211UL;
                }
            }

            Assert.AreEqual(3, run.Days.Count);
            Assert.AreEqual(RecordedReport, hash, "the daily money report on Normal");
        }
    }
}
