using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Milestones;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Views;
using Mogul.Tests.Maintenance;
using Mogul.Tests.Saving;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Milestones
{
    /// <summary>Saving the milestones in format 31 (game-play-milestones task 5.1).</summary>
    public sealed class MilestoneSaveTests
    {
        private static GameSession RoundTrip(GameSession session, Mogul.Simulation.Terrain.HeightField field) =>
            GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), field, new MapCover());

        [Test]
        public void RoundTrip_KeepsStatesAndDates()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = GameSession.FromMap(field.Clone(), new MapCover());
            session.InPlayArea = _ => true;
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f); // completes first-lift
            session.Calendar.Set(session.Calendar.GameSeconds + 7_200);
            session.Milestones.DebugComplete(MilestoneCatalogue.FirstSlopeId);
            session.Calendar.Set(session.Calendar.GameSeconds + 3_600);
            Assert.IsTrue(session.Milestones.Claim(MilestoneCatalogue.FirstSlopeId));
            session.Visitors.DailyVisitors.Record(5);
            session.Visitors.DailyVisitors.Record(6);
            var before = session.Milestones.CaptureStates().ToList();

            var loaded = RoundTrip(session, field);

            Assert.AreEqual(MilestoneStatus.Completed, loaded.Milestones.StatusOf(MilestoneCatalogue.FirstLiftId), "still waiting to be claimed");
            Assert.AreEqual(MilestoneStatus.Claimed, loaded.Milestones.StatusOf(MilestoneCatalogue.FirstSlopeId));
            CollectionAssert.AreEqual(before, loaded.Milestones.CaptureStates().ToList(), "the same states and dates");
            Assert.AreEqual(session.Milestones.NextNotificationId, loaded.Milestones.NextNotificationId);
            Assert.AreEqual(2, loaded.Visitors.DailyVisitors.TodayCount, "today's visitors so far");
        }

        [Test]
        public void OlderFixtureWithTwoLifts_Loads_AndCompletesFirstLift()
        {
            var file = Path.Combine(SaveMigrationTests.FixturesFolder, "v30.mgl");
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(file));
            Assert.AreEqual(30, header.FormatVersion);
            Assert.IsNotNull(snapshot.Milestones, "the migration gives an empty record");
            CollectionAssert.IsEmpty(snapshot.Milestones.States);
            Assert.GreaterOrEqual(snapshot.TowLifts.Count + snapshot.ChairLifts.Count + snapshot.DetachableLifts.Count, 2, "the fixture has lifts");

            var loaded = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            var raised = new List<Notification>();
            loaded.Milestones.Raised += raised.Add; // the HUD connects after the load and still gets the notification
            Assert.IsTrue(loaded.Milestones.IsCompleted(MilestoneCatalogue.FirstLiftId));
            Assert.IsTrue(raised.Any(n => n.Title == "Milestone reached: Open your first lift"));
        }

        [Test]
        public void UnknownSavedIds_AreIgnored()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = GameSession.FromMap(field.Clone(), new MapCover());
            var snapshot = SaveFormat.FromJson(SaveFormat.ToJson(session.Capture()));
            snapshot.Milestones.States.Add(new MilestoneSnapshot { Id = "retired-milestone", CompletedAt = 100, ClaimedAt = 200 });
            snapshot.Milestones.States.RemoveAll(s => s.Id == MilestoneCatalogue.FirstSlopeId); // a missing id starts not completed

            var loaded = GameSession.Restore(snapshot, field, new MapCover());

            Assert.IsFalse(loaded.Milestones.CaptureStates().Any(s => s.Id == "retired-milestone"));
            Assert.AreEqual(MilestoneStatus.Active, loaded.Milestones.StatusOf(MilestoneCatalogue.FirstSlopeId));
            Assert.AreEqual(0, loaded.Milestones.UnclaimedCount);
        }

        [Test]
        public void RestoringLifts_DoesNotEvaluateUntilTheEnd_SoChainsAdvanceOneStep()
        {
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var session = GameSession.FromMap(field.Clone(), new MapCover());
            session.InPlayArea = _ => true;
            for (var i = 0; i < 3; i++)
            {
                MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f + 400f * i, 400f), 400f);
            }

            var snapshot = SaveFormat.FromJson(SaveFormat.ToJson(session.Capture()));
            snapshot.Milestones = new MilestonesSnapshot(); // as an older save
            var loaded = GameSession.Restore(snapshot, field, new MapCover());
            Assert.IsTrue(loaded.Milestones.IsCompleted(MilestoneCatalogue.FirstLiftId));
            Assert.IsFalse(loaded.Milestones.IsCompleted(MilestoneCatalogue.Lifts3Id), "one evaluation after the restore");
        }
    }
}
