using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Saving;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>maintenance-mechanics spec "Saving mechanics" and lift-condition "Deterministic" across a save (design §8).</summary>
    public sealed class MaintenanceSaveTests
    {
        private static GameSession SaveAndLoad(GameSession session)
        {
            var snapshot = session.Capture();
            SaveTestWorld.AddPresentation(snapshot);
            var file = SaveFormat.Encode(SaveTestWorld.Header(session), snapshot, SaveFormat.Deflate);
            var (_, decoded) = SaveFormat.Decode(file);
            return GameSession.Restore(decoded, MaintenanceTestWorld.ValleyAndSlope(), new MapCover());
        }

        [Test]
        public void MechanicTwentyMinutesIntoAFortyFiveMinuteService_ResumesWithTwentyFiveLeft()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0;
            var garage = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            var tbar = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(1200f, 400f), 600f);
            var m = session.Maintenance;
            var mechanic = new HireMechanicCommand(garage.Id).Execute(session);
            m.SetCondition(tbar.Id, 70.0);
            m.FindWorkForIdleMechanics();
            m.AdvanceMechanics(mechanic.RemainingSeconds + 10.0 + 1e-6);
            Assert.AreEqual(MechanicActivity.Working, mechanic.Activity);
            Assert.AreEqual(45 * 60.0, mechanic.RemainingSeconds, 1e-3);
            m.AdvanceMechanics(20 * 60.0);

            var restored = SaveAndLoad(session);

            var r = restored.Maintenance.State.FindMechanic(mechanic.Id);
            Assert.IsNotNull(r);
            Assert.AreEqual(MechanicActivity.Working, r.Activity);
            Assert.AreEqual(MechanicJob.Service, r.Job);
            Assert.AreEqual(25 * 60.0, r.RemainingSeconds, 1e-3);
            Assert.AreEqual(tbar.Id, r.ClaimedLiftId);
            Assert.AreEqual(mechanic.Position, r.Position, "at the top station");
            Assert.AreEqual(mechanic.Home, r.Home, "home rebuilt from the garage spot");
            Assert.AreEqual(mechanic.SnowmobileVehicleId, r.SnowmobileVehicleId);
            Assert.IsNotNull(restored.ServiceBuildings.Find(garage.Id).FindVehicle(r.SnowmobileVehicleId), "the snowmobile is saved with the garage");
            var c = restored.Maintenance.ConditionOf(tbar.Id);
            Assert.AreEqual(m.ConditionOf(tbar.Id).Percent, c.Percent);
            Assert.AreEqual(mechanic.Id, c.ClaimedBy);
            Assert.AreEqual(m.State.NextMechanicId, restored.Maintenance.State.NextMechanicId);

            restored.Maintenance.AdvanceMechanics(25 * 60.0 + 1e-3);
            Assert.AreEqual(100.0, c.Percent, "the service completes after the remaining 25 minutes");
        }

        [Test]
        public void RidingMechanic_ContinuesTheSameRide()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0;
            var garage = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            var lift = MaintenanceTestWorld.Chair(session, new float2(1800f, 500f), 900f);
            var mechanic = new HireMechanicCommand(garage.Id).Execute(session);
            session.Maintenance.BreakDown(lift.Id);
            session.Maintenance.AdvanceMechanics(30.0);

            var restored = SaveAndLoad(session);
            var r = restored.Maintenance.State.FindMechanic(mechanic.Id);
            Assert.AreEqual(MechanicActivity.Riding, r.Activity);
            Assert.AreEqual(MechanicJob.Repair, r.Job);
            for (var i = 0; i < 20; i++)
            {
                session.Maintenance.AdvanceMechanics(6.0);
                restored.Maintenance.AdvanceMechanics(6.0);
                Assert.AreEqual(0f, math.distance(mechanic.Position, r.Position), 1e-3f);
                Assert.AreEqual(mechanic.Activity, r.Activity);
            }
        }

        [Test]
        public void BreakdownSequence_ContinuesIdentically_AfterALoad()
        {
            var session = MaintenanceTestWorld.Session();
            for (var i = 0; i < 6; i++)
            {
                var lift = MaintenanceTestWorld.Chair(session, new float2(300f + i * 200f, 400f));
                session.Maintenance.SetCondition(lift.Id, 45.0);
            }

            for (var i = 0; i < 200; i++)
            {
                session.Maintenance.Tick();
            }

            var restored = SaveAndLoad(session);
            Assert.AreEqual(session.Maintenance.State.BreakdownStreamState, restored.Maintenance.State.BreakdownStreamState);
            var a = Record(session, 600);
            var b = Record(restored, 600);
            Assert.IsNotEmpty(a);
            CollectionAssert.AreEqual(a, b);
            CollectionAssert.AreEqual(session.Maintenance.Conditions.Select(c => (c.Percent, c.Status)).ToArray(),
                restored.Maintenance.Conditions.Select(c => (c.Percent, c.Status)).ToArray());
        }

        private static List<(int, int)> Record(GameSession session, int minutes)
        {
            var log = new List<(int, int)>();
            var minute = 0;
            session.Maintenance.LiftBrokeDown += id => log.Add((minute, id));
            for (minute = 0; minute < minutes; minute++)
            {
                session.Maintenance.Tick();
            }

            return log;
        }

        [Test]
        public void MechanicsAtTwoGarages_LoadIntoThePool_KeepingTheirGarageAsHome()
        {
            var session = MaintenanceTestWorld.Session();
            var a = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            var b = MaintenanceTestWorld.Garage(session, MechanicPoolTests.SecondGarageSpot);
            new HireMechanicCommand(a.Id).Execute(session);
            new HireMechanicCommand(a.Id).Execute(session);
            new HireMechanicCommand(a.Id).Execute(session);
            new HireMechanicCommand(b.Id).Execute(session);
            var homes = session.Mechanics.All.ToDictionary(m => m.Id, m => (m.GarageId, m.Home));

            var restored = SaveAndLoad(session);

            Assert.AreEqual(4, restored.Mechanics.Count);
            Assert.AreEqual(8, restored.Mechanics.Cap);
            foreach (var m in restored.Mechanics.All)
            {
                Assert.AreEqual(homes[m.Id].GarageId, m.GarageId, "mechanic " + m.Id + " keeps their garage");
                Assert.AreEqual(homes[m.Id].Home, m.Home);
            }

            Assert.AreEqual(b.Id, new HireMechanicCommand().Execute(restored).GarageId, "the next hire goes to the emptier garage");
        }

        [Test]
        public void AVersion5Save_LoadsWithEveryLiftAt100Percent_AndNoMechanics()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v5.mgl")));
            Assert.AreEqual(5, header.FormatVersion);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(3, session.Maintenance.Conditions.Count);
            foreach (var c in session.Maintenance.Conditions)
            {
                Assert.AreEqual(100.0, c.Percent);
                Assert.AreEqual(LiftStatus.Running, c.Status);
                Assert.AreEqual(0, c.ClaimedBy);
            }

            Assert.AreEqual(0, session.Maintenance.State.MechanicCount);
            Assert.IsFalse(session.Lifts.ChairLifts[0].State.Running, "a lift saved as stopped keeps its stopped cable");
            Assert.IsTrue(session.Lifts.TowLifts[0].State.Running, "running as saved");
            Assert.AreEqual(MaintenanceState.BreakdownSeed, session.Maintenance.State.BreakdownStreamState);
        }
    }
}
