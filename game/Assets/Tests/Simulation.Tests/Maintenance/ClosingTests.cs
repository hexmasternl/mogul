using Mogul.Simulation.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>lift-condition spec "Closing at Critical" and "No mechanics warning".</summary>
    public sealed class ClosingTests
    {
        [Test]
        public void DroppingFrom25To24Point9_ClosesTheLiftForSafety()
        {
            var session = MaintenanceTestWorld.Session();
            var lift = MaintenanceTestWorld.Chair(session, new float2(400f, 400f));
            var m = session.Maintenance;
            m.WearScale = 0.1 * 60.0 / LiftWearTable.WearPerHour(LiftKind.FixedGripChair); // 0.1 % per minute
            var closed = 0;
            m.LiftClosedForSafety += id => closed++;
            m.SetCondition(lift.Id, 25.0);
            Assert.AreEqual(ConditionBand.Poor, m.ConditionOf(lift.Id).Band);

            m.Tick();
            var c = m.ConditionOf(lift.Id);
            Assert.AreEqual(24.9, c.Percent, 1e-9);
            Assert.AreEqual(ConditionBand.Critical, c.Band);
            Assert.AreEqual(LiftStatus.ClosedForSafety, c.Status);
            Assert.IsFalse(lift.State.Running, "the lift's own smooth stop was called");
            Assert.AreEqual(1, closed);

            m.Tick();
            Assert.AreEqual(1, closed, "raised once");
        }

        [Test]
        public void FirstWornLiftWithoutMechanics_WarnsOnce()
        {
            var session = MaintenanceTestWorld.Session();
            var a = MaintenanceTestWorld.Chair(session, new float2(400f, 400f));
            var b = MaintenanceTestWorld.Chair(session, new float2(700f, 400f));
            var m = session.Maintenance;
            m.BreakdownScale = 0.0;
            var warnings = 0;
            m.LiftsNeedMechanics += () => warnings++;
            m.SetCondition(a.Id, 80.0);
            m.SetCondition(b.Id, 90.0);
            m.Tick();
            Assert.AreEqual(1, warnings, "lift a turned Worn");
            Assert.IsTrue(m.State.NoMechanicsWarned);

            m.SetCondition(b.Id, 80.0);
            m.Tick();
            Assert.AreEqual(1, warnings, "lift b turning Worn does not warn again");
        }
    }
}
