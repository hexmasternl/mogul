using System.IO;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Tests.Saving;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>Reputation in the save file (resort-reputation spec "Reputation is saved"; task 5.4).</summary>
    public sealed class ReputationSaveTests
    {
        [Test]
        public void SaveAndLoad_KeepsReputationTrendAndCounters()
        {
            var session = SaveTestWorld.RichWithSkiSchool(out _, out _);
            var history = new[] { 44.0, 45, 45.5, 46, 46.5, 47, 47.2 };
            session.ResortValue.Restore(47.3, history, new[] { 2, 1 });
            var trend = session.ResortValue.Reputation.Trend;
            var snapshot = session.Capture();
            var file = SaveFormat.Encode(SaveTestWorld.Header(session), snapshot, SaveFormat.Deflate);
            var (_, decoded) = SaveFormat.Decode(file);
            var loaded = GameSession.Restore(decoded, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(47.3, loaded.ResortValue.Reputation.Value);
            Assert.AreEqual(trend, loaded.ResortValue.Reputation.Trend);
            Assert.AreEqual(ReputationTrend.Rising, loaded.ResortValue.Reputation.Trend);
            CollectionAssert.AreEqual(history, loaded.ResortValue.Reputation.History());
            Assert.AreEqual(2, loaded.ResortValue.EarlyLeave.LowAppealNights(0));
            Assert.AreEqual(1, loaded.ResortValue.EarlyLeave.LowAppealNights(1));
            Assert.AreEqual(session.ResortValue.Recompute().Value, loaded.ResortValue.Recompute().Value, "the value is recomputed from the same state");
        }

        [Test]
        public void AVersion6Save_LoadsWithTheDefaults()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v6.mgl")));
            Assert.AreEqual(6, header.FormatVersion);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(20.0, session.ResortValue.Reputation.Value);
            Assert.AreEqual(0, session.ResortValue.Reputation.Nights);
            Assert.AreEqual(ReputationTrend.Steady, session.ResortValue.Reputation.Trend);
            for (var s = 0; s < SegmentTable.SegmentCount; s++)
            {
                Assert.AreEqual(0, session.ResortValue.EarlyLeave.LowAppealNights(s));
            }
        }

        [Test]
        public void TheVersion7Fixture_HasAReputationAfterThreeNights()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v7.mgl")));
            Assert.AreEqual(7, header.FormatVersion);
            Assert.AreEqual(3, snapshot.ResortValue.ReputationHistory.Length);
            Assert.AreNotEqual(20.0, snapshot.ResortValue.Reputation);
        }
    }
}
