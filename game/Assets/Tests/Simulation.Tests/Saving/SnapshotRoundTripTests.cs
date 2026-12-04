using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>Capture and Restore (game-save-game task 1.2): a save restores the game exactly.</summary>
    public sealed class SnapshotRoundTripTests
    {
        [Test]
        public void CaptureRestoreCapture_GivesTheSameSnapshot()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            var first = session.Capture();
            SaveTestWorld.AddPresentation(first);
            var json = SaveFormat.ToJson(first);

            var restored = GameSession.Restore(SaveFormat.FromJson(json), baseField, cover);
            var second = restored.Capture();
            SaveTestWorld.CopyPresentation(first, second);
            Assert.AreEqual(json, SaveFormat.ToJson(second));

            Assert.AreEqual("Alpenrose", restored.Resort.Name);
            Assert.AreEqual(1, restored.Lifts.TowLifts.Count);
            Assert.AreEqual(1, restored.Lifts.ChairLifts.Count);
            Assert.AreEqual(1, restored.Lifts.DetachableLifts.Count);
            Assert.IsTrue(restored.Lifts.DetachableLifts[0].HasCovers, "the covers stay fitted");
            Assert.AreEqual(1, restored.Apartments.Count);
            Assert.AreEqual(session.Clock.Steps, restored.Clock.Steps);
            Assert.AreEqual(987_654, restored.BalanceTaler);
            CollectionAssert.AreEqual(session.Field.Heights, restored.Field.Heights, "the ground is restored exactly");
        }

        [Test]
        public void CaptureEncodeDecodeRestoreCaptureEncode_IsByteIdentical()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            var first = session.Capture();
            SaveTestWorld.AddPresentation(first);
            var file = SaveFormat.Encode(SaveTestWorld.Header(session), first, SaveFormat.Deflate);

            var (header, decoded) = SaveFormat.Decode(file);
            var restored = GameSession.Restore(decoded, baseField, cover);
            var second = restored.Capture();
            SaveTestWorld.CopyPresentation(decoded, second);
            var again = SaveFormat.Encode(header, second, header.Codec);
            CollectionAssert.AreEqual(file, again);
        }

        [Test]
        public void TheOriginalAndTheRestoredGame_StayEqualFor600Steps()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            var restored = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);
            for (var i = 0; i < 600; i++)
            {
                session.Advance(session.Clock.StepSeconds);
                restored.Advance(restored.Clock.StepSeconds);
            }

            Assert.AreEqual(SaveFormat.ToJson(session.Capture()), SaveFormat.ToJson(restored.Capture()));
        }

        [Test]
        public void Restore_RaisesTheBuildEvents_SoPresentersDrawTheLoadedGame()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            var snapshot = SaveFormat.FromJson(SaveFormat.ToJson(session.Capture()));
            var fresh = GameSession.FromMap(baseField.Clone(), cover);
            int tow = 0, apartments = 0, edits = 0, trees = 0, rocks = 0;
            fresh.TowLiftBuilt += _ => tow++;
            fresh.ApartmentBuilt += _ => apartments++;
            fresh.TerrainEdited += _ => edits++;
            fresh.TreesCleared += t => trees += t.Length;
            fresh.RocksCleared += r => rocks += r.Length;
            fresh.RestoreFrom(snapshot);
            Assert.AreEqual(1, tow);
            Assert.AreEqual(1, apartments);
            Assert.Greater(edits, 0);
            Assert.AreEqual(snapshot.Cover.RemovedTrees.Length, trees, "every removed tree is reported once");
            Assert.AreEqual(snapshot.Cover.RemovedRocks.Length, rocks);
        }
    }
}
