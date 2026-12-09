using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Maintenance;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>
    /// Saving inspections (game-play-lift-inspections task 6.1, format 23): lift-inspections "Inspections are saved" with
    /// its "Save with a booked re-inspection" and "Old save" scenarios.
    /// </summary>
    public sealed class InspectionSaveTests
    {
        private static long At(int year, int month, int day, int hour = 0, int minute = 0) => InspectionTests.At(year, month, day, hour, minute);

        internal static GameSession SaveAndLoad(GameSession session, System.Action<SaveSnapshot> edit = null)
        {
            var snapshot = SaveFormat.FromJson(SaveFormat.ToJson(session.Capture()));
            edit?.Invoke(snapshot);
            var restored = GameSession.Restore(snapshot, MaintenanceTestWorld.ValleyAndSlope(), new MapCover());
            restored.InPlayArea = _ => true;
            restored.Maintenance.BreakdownScale = 0.0;
            restored.Maintenance.WearScale = 0.0;
            return restored;
        }

        [Test]
        public void ABookedReinspection_SurvivesALoad_AndRunsAtTheSavedTime()
        {
            var session = InspectionTests.FailedWorld(out var liftId, out _);
            session.Maintenance.FindWorkForIdleMechanics();
            session.Calendar.Set(At(2027, 10, 2, 14, 30));
            session.Maintenance.AdvanceMechanics(1_000_000);
            var before = session.Inspections.CertificateOf(liftId);
            Assert.AreEqual(At(2027, 10, 3, 7), before.BookedAt);

            var restored = SaveAndLoad(session);

            var c = restored.Inspections.CertificateOf(liftId);
            Assert.AreEqual(CertificateState.Withdrawn, c.State);
            Assert.IsTrue(c.HasBooking);
            Assert.AreEqual(InspectionKind.Reinspection, c.BookedKind);
            Assert.AreEqual(At(2027, 10, 3, 7), c.BookedAt);
            Assert.IsTrue(c.WorkDone);
            Assert.AreEqual(RequiredWork.FullService, c.Work);
            CollectionAssert.AreEqual(before.Findings, c.Findings);
            Assert.AreEqual(before.History.Count, c.History.Count);
            Assert.AreEqual(session.Inspections.StreamState, restored.Inspections.StreamState);
            Assert.AreEqual(before.ExpiresAt, c.ExpiresAt);
            Assert.IsFalse(restored.Maintenance.ConditionOf(liftId).Lift.IsDriveOn, "still stopped");

            restored.Inspections.StreamState = InspectionTests.PassSeed;
            InspectionTests.RunTo(restored, At(2027, 10, 3, 9));

            Assert.AreEqual(CertificateState.Valid, c.State);
            Assert.AreEqual(At(2028, 11, 1), c.ExpiresAt);
            Assert.IsTrue(restored.Maintenance.ConditionOf(liftId).Lift.IsDriveOn);
        }

        [Test]
        public void TheSameLoad_TwiceTheSameRun_GivesTheSameResults()
        {
            var session = InspectionTests.World(At(2027, 9, 30, 12));
            for (var i = 0; i < 4; i++)
            {
                var lift = MaintenanceTestWorld.Chair(session, new Unity.Mathematics.float2(300f + 250f * i, 300f), 400f);
                session.Maintenance.SetCondition(lift.Id, 60.0);
            }

            session.Inspections.Sync();
            var a = SaveAndLoad(session);
            var b = SaveAndLoad(session);
            InspectionTests.RunTo(a, At(2027, 10, 12, 9));
            InspectionTests.RunTo(b, At(2027, 10, 12, 9));

            var resultsA = string.Join(";", System.Linq.Enumerable.Select(a.Inspections.Certificates, c => c.LiftId + c.State.ToString() + c.History.Count));
            var resultsB = string.Join(";", System.Linq.Enumerable.Select(b.Inspections.Certificates, c => c.LiftId + c.State.ToString() + c.History.Count));
            Assert.AreEqual(resultsA, resultsB);
        }

        [Test]
        public void AnOpenBreakdown_KeepsItsStartAndTheBreakdownHistory()
        {
            var session = InspectionTests.World(At(2027, 1, 12, 10));
            var lift = InspectionTests.TBar(session);
            session.Maintenance.BreakDown(lift.Id);

            var restored = SaveAndLoad(session);

            var c = restored.Inspections.CertificateOf(lift.Id);
            Assert.AreEqual(At(2027, 1, 12, 10), c.BreakdownStartedAt);
            CollectionAssert.AreEqual(new[] { At(2027, 1, 12, 10) }, c.BreakdownTimes);
        }

        [Test]
        public void AnOlderSaveFromJanuary_LoadsEveryLiftValidUntil31October_WithAnEmptyHistory()
        {
            var session = InspectionTests.World(At(2027, 1, 10, 10));
            var lift = InspectionTests.TBar(session);

            var restored = SaveAndLoad(session, s => s.Inspections = new InspectionSnapshot());

            var c = restored.Inspections.CertificateOf(lift.Id);
            Assert.AreEqual(CertificateState.Valid, c.State);
            Assert.AreEqual(At(2027, 11, 1), c.ExpiresAt, "valid until 31 October 2027");
            Assert.AreEqual(0, c.History.Count);
            Assert.IsFalse(c.HasBooking);
            Assert.IsTrue(restored.Maintenance.ConditionOf(lift.Id).Lift.IsDriveOn);
        }

        [Test]
        public void AnOlderSaveFromOctober_StillGetsItsYearlyInspection()
        {
            var session = InspectionTests.World(At(2027, 10, 1, 10));
            var lift = InspectionTests.TBar(session);

            var restored = SaveAndLoad(session, s => s.Inspections = new InspectionSnapshot());

            Assert.AreEqual(At(2027, 11, 1), restored.Inspections.CertificateOf(lift.Id).ExpiresAt, "this October's inspection still comes");
        }

        [Test]
        public void TheMigrationFromFormat22_AddsAnEmptyInspectionSection()
        {
            var body = Newtonsoft.Json.Linq.JObject.Parse("{\"a\":1}");

            var migrated = Migrations.Run(body, SaveFormat.Current - 1);

            Assert.IsNotNull(migrated["Inspections"]);
            Assert.AreEqual(0, ((Newtonsoft.Json.Linq.JArray)migrated["Inspections"]["Certificates"]).Count);
        }
    }
}
