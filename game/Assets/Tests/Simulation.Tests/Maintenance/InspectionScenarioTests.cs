using System.Linq;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Tests.Saving;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>
    /// The save-and-continue half of the inspections scenario (game-play-lift-inspections task 7.2; the Game scene half is
    /// InspectionScenarioPlayTests): two lifts from 20 September to 2 November, saved and loaded midway, give the same
    /// results as the game that was never saved.
    /// </summary>
    public sealed class InspectionScenarioTests
    {
        private static long At(int year, int month, int day, int hour = 0, int minute = 0) => InspectionTests.At(year, month, day, hour, minute);

        private static GameSession Scenario(out int garageId)
        {
            var session = InspectionTests.World(At(2027, 9, 20, 10));
            var poor = MaintenanceTestWorld.Chair(session, new float2(300f, 300f), 400f);
            MaintenanceTestWorld.Chair(session, new float2(800f, 300f), 400f);
            session.Maintenance.SetCondition(poor.Id, 40.0);
            garageId = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot).Id;
            session.Inspections.StreamState = InspectionTests.FailSeed;
            session.Inspections.Sync();
            return session;
        }

        /// <summary>Runs to 2 November 09:00, hiring the mechanic on 4 October 08:00 (after the yearly inspections).</summary>
        private static void Continue(GameSession session, int garageId)
        {
            var hired = session.Maintenance.State.MechanicCount > 0;
            while (session.Calendar.GameSeconds < At(2027, 11, 2, 9))
            {
                session.Step();
                if (!hired && session.Calendar.GameSeconds >= At(2027, 10, 4, 8))
                {
                    hired = true;
                    new HireMechanicCommand(garageId).Execute(session);
                }
            }
        }

        private static string Outcome(GameSession session) =>
            session.BalanceTaler + "|" + string.Join(";", session.Inspections.Certificates.Select(c =>
                c.LiftId + ":" + c.State + ":" + c.ExpiresAt + ":" + session.Maintenance.ConditionOf(c.LiftId).Lift.IsDriveOn + ":"
                + string.Join(",", c.History.Select(h => h.Kind + "/" + h.Passed + "/" + h.At))));

        [Test]
        public void SavingAndLoadingMidway_GivesTheSameResults()
        {
            var original = Scenario(out var garageId);
            while (original.Calendar.GameSeconds < At(2027, 10, 2, 12))
            {
                original.Step();
            }

            var restored = InspectionSaveTests.SaveAndLoad(original);
            restored.Inspections.RidersOnLine = original.Inspections.RidersOnLine;

            Continue(original, garageId);
            Continue(restored, restored.ServiceBuildings.All[0].Id);

            Assert.AreEqual(Outcome(original), Outcome(restored));
            var poor = original.Inspections.CertificateOf(original.Inspections.Certificates[0].LiftId);
            Assert.IsFalse(poor.History.First(h => h.Kind == InspectionKind.Yearly).Passed, "the Poor lift failed");
            Assert.IsTrue(poor.History.Any(h => h.Kind == InspectionKind.Reinspection), "and was re-inspected");
            foreach (var c in original.Inspections.Certificates)
            {
                Assert.AreEqual(c.State == CertificateState.Valid, original.Maintenance.ConditionOf(c.LiftId).Lift.IsDriveOn, "a lift without a valid certificate is closed");
            }
        }
    }
}
