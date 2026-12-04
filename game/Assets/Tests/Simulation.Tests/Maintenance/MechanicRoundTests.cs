using System.Collections.Generic;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>maintenance-mechanics spec "Jobs", "Looking for work", "Travel", "Work at the station", "Going on or going back".</summary>
    public sealed class MechanicRoundTests
    {
        private static GameSession World(out int garageId)
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0;
            session.Maintenance.WearScale = 0;
            garageId = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot).Id;
            return session;
        }

        private static void Ride(MaintenanceSystem m, Mechanic mechanic)
        {
            Assert.IsTrue(mechanic.IsRiding);
            m.AdvanceMechanics(mechanic.RemainingSeconds + 1e-6);
        }

        [Test]
        public void RepairFirst_EvenWhenAServiceIsNearer()
        {
            var session = World(out var garage);
            var near = MaintenanceTestWorld.Chair(session, new float2(1200f, 400f), 300f);
            var far = MaintenanceTestWorld.Chair(session, new float2(1800f, 400f), 900f);
            var mechanic = new HireMechanicCommand(garage).Execute(session);
            session.Maintenance.SetCondition(near.Id, 70.0);

            session.Maintenance.BreakDown(far.Id); // looks for work at once

            Assert.AreEqual(far.Id, mechanic.ClaimedLiftId);
            Assert.AreEqual(MechanicJob.Repair, mechanic.Job);
            Assert.AreEqual(0, session.Maintenance.ConditionOf(near.Id).ClaimedBy);
        }

        [Test]
        public void OneMechanicPerLift()
        {
            var session = World(out var garage);
            var lift = MaintenanceTestWorld.Chair(session, new float2(1200f, 400f));
            var a = new HireMechanicCommand(garage).Execute(session);
            var b = new HireMechanicCommand(garage).Execute(session);
            session.Maintenance.SetCondition(lift.Id, 70.0);

            session.Maintenance.FindWorkForIdleMechanics();

            Assert.AreEqual(lift.Id, a.ClaimedLiftId, "the lower id claims first");
            Assert.AreEqual(MechanicJob.Service, a.Job);
            Assert.AreEqual(MechanicActivity.Idle, b.Activity);
            Assert.AreEqual(0, b.ClaimedLiftId);
        }

        [Test]
        public void IdleMechanics_LookForWorkEveryFifteenMinutes()
        {
            var session = World(out var garage);
            var lift = MaintenanceTestWorld.Chair(session, new float2(1200f, 400f));
            var mechanic = new HireMechanicCommand(garage).Execute(session);
            session.Maintenance.SetCondition(lift.Id, 70.0);
            for (var i = 0; i < 14; i++)
            {
                session.Maintenance.Tick();
            }

            Assert.AreEqual(MechanicActivity.Idle, mechanic.Activity);
            session.Maintenance.Tick();
            Assert.AreEqual(MechanicActivity.Riding, mechanic.Activity);
        }

        [Test]
        public void ThousandMetresAlongTheGround_TakeTwoGameMinutes()
        {
            Assert.AreEqual(1000.0 / 120.0, MaintenanceSystem.RideSpeed, 1e-9);
            var field = MaintenanceTestWorld.ValleyAndSlope();
            var flat = 1000f * math.cos(math.radians(12f));
            var route = new TerrainRoute(field, new float2(600f, 500f), new float2(600f, 500f + flat));
            Assert.AreEqual(1000.0, route.Length, 0.05, "1,000 m along the 12° slope");
            Assert.AreEqual(120.0, route.Length / MaintenanceSystem.RideSpeed, 0.01);
        }

        [Test]
        public void RidingMechanic_StaysOnTheGround_AndArrivesOnTime()
        {
            var session = World(out var garage);
            var lift = MaintenanceTestWorld.Chair(session, new float2(1700f, 500f), 900f);
            var mechanic = new HireMechanicCommand(garage).Execute(session);
            session.Maintenance.BreakDown(lift.Id);
            var total = mechanic.RemainingSeconds;
            var expected = new TerrainRoute(session.Field, mechanic.Home.xz, session.Maintenance.ConditionOf(lift.Id).Lift.StandingPoint).Length
                           / MaintenanceSystem.RideSpeed;
            Assert.AreEqual(expected, total, 1e-6, "time in proportion to the distance along the ground");
            var steps = 0;
            while (mechanic.Activity == MechanicActivity.Riding)
            {
                session.Maintenance.AdvanceMechanics(6.0);
                var p = mechanic.Position;
                Assert.AreEqual(session.Field.AltitudeAt(p.x, p.z), p.y, 1e-3, "on the height field");
                steps++;
            }

            Assert.AreEqual(System.Math.Ceiling(total / 6.0), steps, 1.0);
            Assert.AreEqual(MechanicActivity.SteppingOff, mechanic.Activity);
            Assert.AreEqual(0f, math.distance(mechanic.Position.xz, session.Maintenance.ConditionOf(lift.Id).Lift.StandingPoint), 1e-3f);
        }

        [Test]
        public void TBarRepair_SteppingOffWorking75MinutesSteppingOn_RestoresTheLift()
        {
            var session = World(out var garage);
            var tbar = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(1200f, 400f), 600f);
            var m = session.Maintenance;
            var mechanic = new HireMechanicCommand(garage).Execute(session);
            m.SetCondition(tbar.Id, 60.0);
            var back = new List<int>();
            m.LiftBackInService += back.Add;
            m.BreakDown(tbar.Id);
            Assert.IsFalse(tbar.State.Running);

            Ride(m, mechanic);
            Assert.AreEqual(MechanicActivity.SteppingOff, mechanic.Activity);
            m.AdvanceMechanics(10.0 + 1e-6);
            Assert.AreEqual(MechanicActivity.Working, mechanic.Activity);
            Assert.AreEqual(MechanicJob.Repair, mechanic.Job);
            Assert.AreEqual(75 * 60.0, mechanic.RemainingSeconds, 1e-3);

            m.AdvanceMechanics(75 * 60.0 - 1.0);
            Assert.AreEqual(MechanicActivity.Working, mechanic.Activity);
            m.AdvanceMechanics(1.0 + 1e-6);
            Assert.AreEqual(MechanicActivity.SteppingOn, mechanic.Activity);
            var c = m.ConditionOf(tbar.Id);
            Assert.AreEqual(100.0, c.Percent);
            Assert.AreEqual(ConditionBand.Good, c.Band);
            Assert.AreEqual(LiftStatus.Running, c.Status);
            Assert.IsTrue(tbar.State.Running, "the lift's own smooth start");
            Assert.AreEqual(0, c.ClaimedBy);
            CollectionAssert.AreEqual(new[] { tbar.Id }, back);
        }

        [Test]
        public void ServiceWhileRunning_DoesNotStopTheLift()
        {
            var session = World(out var garage);
            var button = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(1200f, 400f), 300f);
            var m = session.Maintenance;
            var mechanic = new HireMechanicCommand(garage).Execute(session);
            m.SetCondition(button.Id, 78.0);
            var back = 0;
            m.LiftBackInService += _ => back++;
            m.FindWorkForIdleMechanics();
            Ride(m, mechanic);
            m.AdvanceMechanics(10.0 + 1e-6);
            Assert.AreEqual(30 * 60.0, mechanic.RemainingSeconds, 1e-3, "a Button lift service takes 30 minutes");
            while (mechanic.Activity == MechanicActivity.Working)
            {
                Assert.IsTrue(button.State.Running);
                m.AdvanceMechanics(60.0);
            }

            Assert.AreEqual(100.0, m.ConditionOf(button.Id).Percent);
            Assert.AreEqual(0, back, "it never stopped");
        }

        [Test]
        public void AfterWork_ChainsToAnUnclaimedLiftBelow90()
        {
            var session = World(out var garage);
            var a = MaintenanceTestWorld.Chair(session, new float2(1200f, 400f));
            var b = MaintenanceTestWorld.Chair(session, new float2(1500f, 400f));
            var m = session.Maintenance;
            var mechanic = new HireMechanicCommand(garage).Execute(session);
            m.SetCondition(a.Id, 70.0);
            m.SetCondition(b.Id, 86.0);
            m.FindWorkForIdleMechanics();
            Assert.AreEqual(a.Id, mechanic.ClaimedLiftId, "b at 86% is no job for an idle mechanic");
            Ride(m, mechanic);
            m.AdvanceMechanics(10.0 + 90 * 60.0 + 10.0 + 1e-3);
            Assert.AreEqual(MechanicActivity.Riding, mechanic.Activity);
            Assert.AreEqual(b.Id, mechanic.ClaimedLiftId);
            Ride(m, mechanic);
            m.AdvanceMechanics(10.0 + 90 * 60.0 + 10.0 + 1e-3);
            Assert.AreEqual(100.0, m.ConditionOf(b.Id).Percent);
        }

        [Test]
        public void WithNothingToDo_RidesBackAndIsIdleAtTheGarage()
        {
            var session = World(out var garage);
            var a = MaintenanceTestWorld.Chair(session, new float2(1200f, 400f));
            var b = MaintenanceTestWorld.Chair(session, new float2(1500f, 400f));
            var m = session.Maintenance;
            var mechanic = new HireMechanicCommand(garage).Execute(session);
            m.SetCondition(a.Id, 70.0);
            m.SetCondition(b.Id, 90.0);
            m.FindWorkForIdleMechanics();
            Ride(m, mechanic);
            m.AdvanceMechanics(10.0 + 90 * 60.0 + 10.0 + 1e-3);
            Assert.AreEqual(MechanicActivity.Returning, mechanic.Activity);
            Assert.AreEqual(0, mechanic.ClaimedLiftId);
            Ride(m, mechanic);
            Assert.AreEqual(MechanicActivity.Idle, mechanic.Activity);
            Assert.AreEqual(mechanic.Home, mechanic.Position);
            Assert.AreEqual(mechanic.HomeHeading, mechanic.Heading);
        }
    }
}
