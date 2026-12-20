using System.IO;
using System.Linq;
using Mogul.Simulation.Rescue;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Maintenance;
using Mogul.Tests.Saving;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Rescue.RescueTestWorld;

namespace Mogul.Tests.Rescue
{
    /// <summary>ski-patrol "Saving ski patrol", visitor-injuries "Saving injuries" and medical-treatment "Saving patients" (task 6.1).</summary>
    public sealed class RescueSaveTests
    {
        private static readonly float2 StationAt = new float2(1200f, 150f);
        private static readonly float2 ClinicAt = new float2(1000f, 120f);

        private static GameSession SaveAndLoad(GameSession session)
        {
            var snapshot = session.Capture();
            SaveTestWorld.AddPresentation(snapshot);
            var file = SaveFormat.Encode(SaveTestWorld.Header(session), snapshot, SaveFormat.Deflate);
            var (_, decoded) = SaveFormat.Decode(file);
            return GameSession.Restore(decoded, MaintenanceTestWorld.ValleyAndSlope(), new MapCover());
        }

        [Test]
        public void APatrollerRidingDownWithAPatient_ContinuesToTheSameMedicalCentre()
        {
            var s = Session();
            var clinic = Clinic(s, ClinicAt);
            var p = s.Rescue.Hire(Station(s, StationAt).Id);
            var v = Injured(s, StationAt + new float2(100f, 600f), At(11.0));
            var t = RunUntil(s, At(11.0), () => p.Activity == PatrollerActivity.RidingDown && p.RemainingSeconds < 30.0, At(12.0));
            var position = p.Position;

            var loaded = SaveAndLoad(s);
            var q = loaded.Rescue.Patrollers.Single();
            var w = loaded.Visitors.Registry.Find(v.Id);
            Assert.AreEqual(PatrollerActivity.RidingDown, q.Activity);
            Assert.AreEqual(clinic.Id, q.DestinationId);
            Assert.AreEqual(v.Id, q.PatientVisitorId, "the same patient");
            Assert.Less(math.distance(position, q.Position), 0.01f, "from the same point");
            Assert.AreEqual(VisitorState.Carried, w.State);
            RunUntil(loaded, t, () => w.State == VisitorState.InTreatment, t + 1200, 1, true);
            Assert.AreEqual(clinic.Id, w.ClinicId, "at the same medical centre");
        }

        [Test]
        public void AnInjuredVisitor_StillLiesAtTheSamePoint_WithTheAlarmOpen()
        {
            var s = Session();
            var v = Injured(s, StationAt + new float2(0f, 400f), At(11.0));
            var loaded = SaveAndLoad(s);
            var w = loaded.Visitors.Registry.Find(v.Id);
            Assert.AreEqual(VisitorState.Injured, w.State);
            Assert.AreEqual(InjurySeverity.Moderate, w.Injury);
            Assert.AreEqual(v.Position, w.Position);
            var r = loaded.Rescue.Rescues.Single();
            Assert.AreEqual(v.Id, r.VisitorId);
            Assert.AreEqual(At(11.0), r.AlarmTime);
            Assert.IsTrue(r.Valley, "no patrol: the valley rescue keeps it");
        }

        [Test]
        public void APatientWith40MinutesLeft_Finishes40MinutesLater_WithOneFee()
        {
            var s = Session();
            var clinic = Clinic(s, ClinicAt);
            var v = Injured(s, ClinicAt, At(11.0));
            s.Visitors.Admit(v, clinic.Id, ClinicAt, At(11.0));
            var t = At(11.0) + 80 * 60;
            var loaded = SaveAndLoad(s);
            var w = loaded.Visitors.Registry.Find(v.Id);
            Assert.AreEqual(VisitorState.InTreatment, w.State);
            var fees = 0L;
            loaded.Visitors.TreatmentFinished += (_, _, _, fee, _) => fees += fee;
            var end = t;
            while (w.State == VisitorState.InTreatment && end < t + 3600)
            {
                loaded.Visitors.Step(loaded.VisitorWorld, end, end + 6);
                end += 6;
            }

            Assert.AreEqual(40 * 60, end - t, 6, "40 minutes later");
            for (var k = 0; k < 100; k++, end += 6)
            {
                loaded.Visitors.Step(loaded.VisitorWorld, end, end + 6);
            }

            Assert.AreEqual(VisitorSystem.ModerateFeeTaler, fees, "one fee");
        }

        [Test]
        public void AnOlderSave_LoadsWithNoPatrol_RescuesOrInjuries()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v5.mgl")));
            Assert.Less(header.FormatVersion, SaveFormat.Current);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(0, session.Rescue.Patrollers.Count);
            Assert.AreEqual(0, session.Rescue.Rescues.Count);
            Assert.AreEqual(0, session.Visitors.MinorInjuriesToday + session.Visitors.ModerateInjuriesToday);
            Assert.IsFalse(session.Visitors.Registry.All.Any(v => v.Injury != InjurySeverity.None));
        }
    }
}
