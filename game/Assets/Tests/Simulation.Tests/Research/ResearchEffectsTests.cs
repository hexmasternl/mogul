using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Research;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Tests.Maintenance;
using Mogul.Tests.Saving;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Research
{
    /// <summary>Upgrade effects (game-research-tree task 2.3; lift-condition and maintenance-mechanics spec deltas).</summary>
    public sealed class ResearchEffectsTests
    {
        private const string LiftMaintenance = "research.operations.lift-maintenance";
        private const string StaffTraining = "research.operations.staff-training";

        [Test]
        public void Multipliers_AreOneUntilInvented_ThenFollowTheTree()
        {
            var r = new ResearchSystem();
            Assert.AreEqual(1.0, r.Effects.LiftWearRate);
            Assert.AreEqual(1.0, r.Effects.MechanicWorkTime);
            r.Invent(LiftMaintenance);
            Assert.AreEqual(0.9, r.Effects.LiftWearRate, 1e-12);
            r.Invent(StaffTraining);
            Assert.AreEqual(0.8, r.Effects.MechanicWorkTime, 1e-12);
        }

        [Test]
        public void TwoEffectsOnOneKey_Multiply()
        {
            var a = new ResearchNode("t.a", "A", ResearchBranch.Operations, "operations", 1, 10, null, null, null, null,
                new[] { new ResearchEffect(ResearchEffectKeys.LiftWearRate, 0.9) }, false);
            var b = new ResearchNode("t.b", "B", ResearchBranch.Operations, "operations", 1, 10, null, null, null, null,
                new[] { new ResearchEffect(ResearchEffectKeys.LiftWearRate, 0.5) }, false);
            var r = new ResearchSystem(new ResearchProject[] { a, b });
            r.Invent("t.a");
            r.Invent("t.b");
            Assert.AreEqual(0.45, r.Effects.LiftWearRate, 1e-12);
        }

        [Test]
        public void Detachable_TenHoursWithLiftMaintenance_EndsAt89Point2Percent()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0.0;
            session.DebugInvent(LiftMaintenance);
            var detachable = MaintenanceTestWorld.Detachable(session, new float2(800f, 400f));
            for (var i = 0; i < 600; i++)
            {
                session.Maintenance.Tick();
            }

            Assert.AreEqual(89.2, session.Maintenance.ConditionOf(detachable.Id).Percent, 1e-9);
        }

        private static (GameSession, MaintenanceSystem, Mechanic, TowLift) BrokenTBarWithMechanic()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0;
            session.Maintenance.WearScale = 0;
            var garage = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot).Id;
            var tbar = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(1200f, 400f), 600f);
            var m = session.Maintenance;
            var mechanic = new HireMechanicCommand(garage).Execute(session);
            m.SetCondition(tbar.Id, 60.0);
            m.BreakDown(tbar.Id);
            Assert.IsTrue(mechanic.IsRiding);
            m.AdvanceMechanics(mechanic.RemainingSeconds + 1e-6);
            return (session, m, mechanic, tbar);
        }

        [Test]
        public void TBarRepair_AfterStaffTraining_Takes60Minutes()
        {
            var (session, m, mechanic, tbar) = BrokenTBarWithMechanic();
            session.DebugInvent(LiftMaintenance);
            session.DebugInvent(StaffTraining);
            m.AdvanceMechanics(10.0 + 1e-6);
            Assert.AreEqual(MechanicActivity.Working, mechanic.Activity);
            Assert.AreEqual(60 * 60.0, mechanic.RemainingSeconds, 1e-3);
            m.AdvanceMechanics(60 * 60.0 + 1e-3);
            Assert.AreEqual(MechanicActivity.SteppingOn, mechanic.Activity);
            Assert.AreEqual(LiftStatus.Running, m.ConditionOf(tbar.Id).Status);
        }

        [Test]
        public void WorkAlreadyUnderWay_KeepsItsTime()
        {
            var (session, m, mechanic, _) = BrokenTBarWithMechanic();
            m.AdvanceMechanics(10.0 + 1e-6);
            Assert.AreEqual(75 * 60.0, mechanic.RemainingSeconds, 1e-3);
            session.DebugInvent(LiftMaintenance);
            session.DebugInvent(StaffTraining);
            Assert.AreEqual(75 * 60.0, mechanic.RemainingSeconds, 1e-3);
        }

        [Test]
        public void Effects_SurviveASaveRoundTrip()
        {
            var baseField = SaveTestWorld.BaseField();
            var cover = SaveTestWorld.Cover();
            var session = GameSession.FromMap(baseField.Clone(), cover);
            session.DebugInvent(LiftMaintenance);
            session.DebugInvent(StaffTraining);
            var loaded = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);
            Assert.AreEqual(0.9, loaded.Research.Effects.LiftWearRate, 1e-12);
            Assert.AreEqual(0.8, loaded.Research.Effects.MechanicWorkTime, 1e-12);
        }
    }
}
