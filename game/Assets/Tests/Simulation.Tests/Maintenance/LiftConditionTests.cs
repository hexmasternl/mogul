using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>lift-condition spec "Condition of a new lift" and "Condition bands".</summary>
    public sealed class LiftConditionTests
    {
        [Test]
        public void NewLiftOfEveryKind_IsAt100Percent_AndGood()
        {
            var session = MaintenanceTestWorld.Session();
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(300f, 300f), 300f);
            var tbar = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(500f, 300f), 600f);
            var chair = MaintenanceTestWorld.Chair(session, new float2(800f, 300f));
            var detachable = MaintenanceTestWorld.Detachable(session, new float2(1100f, 300f));

            var expected = new[]
            {
                (button.Id, LiftKind.ButtonLift), (tbar.Id, LiftKind.TBar), (chair.Id, LiftKind.FixedGripChair), (detachable.Id, LiftKind.Detachable),
            };
            foreach (var (id, kind) in expected)
            {
                var c = session.Maintenance.ConditionOf(id);
                Assert.IsNotNull(c, kind + " has a condition");
                Assert.AreEqual(kind, c.Kind);
                Assert.AreEqual(100.0, c.Percent);
                Assert.AreEqual(ConditionBand.Good, c.Band);
                Assert.AreEqual(LiftStatus.Running, c.Status);
                Assert.AreEqual(0, c.ClaimedBy);
            }

            CollectionAssert.AreEqual(new[] { button.Id, tbar.Id, chair.Id, detachable.Id },
                System.Linq.Enumerable.Select(session.Maintenance.Conditions, c => c.LiftId), "ascending lift id");
            Assert.AreEqual("T-bar " + tbar.Id, session.Maintenance.ConditionOf(tbar.Id).Lift.Label);
        }

        [TestCase(100.0, ConditionBand.Good)]
        [TestCase(80.0, ConditionBand.Good)]
        [TestCase(79.9, ConditionBand.Worn)]
        [TestCase(50.0, ConditionBand.Worn)]
        [TestCase(49.9, ConditionBand.Poor)]
        [TestCase(25.0, ConditionBand.Poor)]
        [TestCase(24.9, ConditionBand.Critical)]
        [TestCase(0.0, ConditionBand.Critical)]
        public void BandEdges(double percent, ConditionBand band) => Assert.AreEqual(band, LiftWearTable.BandOf(percent));

        [Test]
        public void WearTable_MatchesTheDesign()
        {
            Assert.AreEqual(0.4, LiftWearTable.WearPerHour(LiftKind.ButtonLift));
            Assert.AreEqual(0.5, LiftWearTable.WearPerHour(LiftKind.TBar));
            Assert.AreEqual(0.8, LiftWearTable.WearPerHour(LiftKind.FixedGripChair));
            Assert.AreEqual(1.2, LiftWearTable.WearPerHour(LiftKind.Detachable));
            CollectionAssert.AreEqual(new[] { 30, 45, 90, 150 }, new[]
            {
                LiftWearTable.ServiceMinutes(LiftKind.ButtonLift), LiftWearTable.ServiceMinutes(LiftKind.TBar),
                LiftWearTable.ServiceMinutes(LiftKind.FixedGripChair), LiftWearTable.ServiceMinutes(LiftKind.Detachable),
            });
            Assert.AreEqual(75, LiftWearTable.RepairMinutes(LiftKind.TBar));
            Assert.AreEqual(0.005, LiftWearTable.BreakdownChancePerHour(ConditionBand.Good));
            Assert.AreEqual(0.03, LiftWearTable.BreakdownChancePerHour(ConditionBand.Worn));
            Assert.AreEqual(0.10, LiftWearTable.BreakdownChancePerHour(ConditionBand.Poor));
            Assert.AreEqual(0.0, LiftWearTable.BreakdownChancePerHour(ConditionBand.Critical));
        }
    }
}
