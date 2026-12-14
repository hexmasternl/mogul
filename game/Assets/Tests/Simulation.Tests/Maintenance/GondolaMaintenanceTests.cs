using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>Gondola wear, breakdowns and repairs (gondola task 5.2, specs/lift-condition).</summary>
    public sealed class GondolaMaintenanceTests
    {
        public static GondolaLift Gondola(GameSession session, float2 basePoint, float length = 1200f, string typeId = GondolaLiftCatalogue.Gondola8Id)
        {
            var count = (int)math.ceil(length / 250f) - 1;
            var towers = new ChairTower[count];
            for (var i = 0; i < count; i++)
            {
                towers[i] = new ChairTower(length * (i + 1) / (count + 1), 16);
            }

            var line = new GondolaLiftLine(typeId, basePoint, basePoint + new float2(0f, length), towers);
            return session.Lifts.AddGondolaLift(GondolaCablePath.Build(line, session.Field));
        }

        private static void RunGameHours(GameSession session, double hours)
        {
            var until = session.Calendar.GameSeconds + (long)(hours * 3600);
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
            }
        }

        [Test]
        public void WearTable_HasTheGondolaRow()
        {
            Assert.AreEqual(1.4, LiftWearTable.WearPerHour(LiftKind.Gondola));
            Assert.Greater(LiftWearTable.ServiceMinutes(LiftKind.Gondola), LiftWearTable.ServiceMinutes(LiftKind.Detachable));
        }

        [Test]
        public void NewGondola_Is100PercentGood_AndFiveHoursAtFullSpeed_Give93()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0.0;
            var lift = Gondola(session, new float2(1200f, 400f));
            var c = session.Maintenance.ConditionOf(lift.Id);
            Assert.AreEqual(100.0, c.Percent);
            Assert.AreEqual(ConditionBand.Good, c.Band);
            Assert.AreEqual(LiftKind.Gondola, c.Lift.Kind);
            Assert.AreEqual("Gondola 8 " + lift.Id, c.Lift.Label);

            Mogul.Tests.Lifts.LiftHoursOperationTests.InsideLiftHours(session); // 10:00 to 15:00, inside the lift hours
            RunGameHours(session, 5);
            Assert.AreEqual(6f, lift.State.TargetSpeed);
            Assert.AreEqual(93.0, session.Maintenance.ConditionOf(lift.Id).Percent, 1e-6);
        }

        [Test]
        public void Breakdown_StopsTheGondola_AndAMechanicRepairsIt()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0;
            session.Maintenance.WearScale = 0;
            var garage = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot).Id;
            var lift = Gondola(session, new float2(1200f, 400f));
            var mechanic = new HireMechanicCommand(garage).Execute(session);

            session.Maintenance.BreakDown(lift.Id);
            var c = session.Maintenance.ConditionOf(lift.Id);
            Assert.AreEqual(LiftStatus.BrokenDown, c.Status);
            Assert.IsFalse(lift.State.Running, "a broken-down gondola stops");
            Assert.AreEqual(lift.Id, mechanic.ClaimedLiftId);
            Assert.AreEqual(MechanicJob.Repair, mechanic.Job);

            for (var i = 0; i < 8 * 3600 && c.Status != LiftStatus.Running; i++)
            {
                session.Step();
            }

            Assert.AreEqual(LiftStatus.Running, c.Status);
            Assert.IsTrue(lift.State.Running, "repaired and running again");
        }
    }
}
