using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>maintenance-mechanics "Hiring a mechanic" and "Dismissing a mechanic" with the pool (game-play-mechanic-pool task 1.1).</summary>
    public sealed class MechanicPoolTests
    {
        public static readonly float2 SecondGarageSpot = new float2(1300f, 150f);

        [Test]
        public void NoGarageYet_NothingIsAdded_AndNothingCharged()
        {
            var session = MaintenanceTestWorld.Session();
            var balance = session.BalanceTaler;

            Assert.IsFalse(session.Mechanics.CanHire);
            Assert.AreEqual(MechanicPool.NoGarageText, session.Mechanics.HireBlockedText);
            Assert.IsNull(new HireMechanicCommand().Execute(session));
            Assert.AreEqual(0, session.Mechanics.Count);
            Assert.AreEqual(balance, session.BalanceTaler);
        }

        [Test]
        public void Hire_AddsOneIdleMechanicAtTheGarage_WithASnowmobile()
        {
            var session = MaintenanceTestWorld.Session();
            var garage = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            var vehicles = garage.Vehicles.Count;

            var m = new HireMechanicCommand().Execute(session);

            Assert.IsNotNull(m);
            Assert.AreEqual(1, session.Mechanics.Count);
            Assert.AreEqual(4, session.Mechanics.Cap);
            Assert.AreEqual(garage.Id, m.GarageId);
            Assert.AreEqual(MechanicActivity.Idle, m.Activity);
            Assert.AreEqual(vehicles + 1, garage.Vehicles.Count);
            Assert.IsTrue(garage.Footprint.Contains(m.Position.xz), "parked on the forecourt");
            Assert.AreEqual("Mechanic " + m.Id, MechanicPool.NameOf(m));
        }

        [Test]
        public void SpreadOverGarages_GoesToTheGarageWithFewest()
        {
            var session = MaintenanceTestWorld.Session();
            var a = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            var b = MaintenanceTestWorld.Garage(session, SecondGarageSpot);
            new HireMechanicCommand(a.Id).Execute(session);
            new HireMechanicCommand(a.Id).Execute(session);
            new HireMechanicCommand(b.Id).Execute(session);

            var m = new HireMechanicCommand().Execute(session);

            Assert.AreEqual(b.Id, m.GarageId);
        }

        [Test]
        public void Tie_GoesToTheLowestGarageId()
        {
            var session = MaintenanceTestWorld.Session();
            var a = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            var b = MaintenanceTestWorld.Garage(session, SecondGarageSpot);

            Assert.AreEqual(System.Math.Min(a.Id, b.Id), new HireMechanicCommand().Execute(session).GarageId);
            Assert.AreEqual(System.Math.Max(a.Id, b.Id), new HireMechanicCommand().Execute(session).GarageId);
        }

        [Test]
        public void FullPool_IsRefused_AndHireIsDisabled()
        {
            var session = MaintenanceTestWorld.Session();
            var a = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            var b = MaintenanceTestWorld.Garage(session, SecondGarageSpot);
            for (var i = 0; i < 8; i++)
            {
                Assert.IsNotNull(new HireMechanicCommand().Execute(session), "hire " + i);
            }

            var balance = session.BalanceTaler;
            Assert.AreEqual(4, session.Maintenance.MechanicsAt(a.Id));
            Assert.AreEqual(4, session.Maintenance.MechanicsAt(b.Id));
            Assert.IsFalse(session.Mechanics.CanHire);
            Assert.AreEqual(MechanicPool.FullText, session.Mechanics.HireBlockedText);
            Assert.IsNull(new HireMechanicCommand().Execute(session));
            Assert.AreEqual(8, session.Mechanics.Count);
            Assert.AreEqual(balance, session.BalanceTaler);
        }

        [Test]
        public void Wages_ArePerMechanicPerDay()
        {
            var session = MaintenanceTestWorld.Session();
            MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            new HireMechanicCommand().Execute(session);
            new HireMechanicCommand().Execute(session);
            new HireMechanicCommand().Execute(session);

            Assert.AreEqual(230, session.Mechanics.WagePerDayTaler);
            Assert.AreEqual(690, session.Mechanics.TotalWagePerDayTaler);
        }

        [Test]
        public void DismissedOnTheWay_DisappearsWithTheSnowmobile_AndTheRepairIsFree()
        {
            var session = MaintenanceTestWorld.Session();
            var garage = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            var lift = MaintenanceTestWorld.Tow(session, Mogul.Simulation.Lifts.Tow.TowLiftCatalogue.TBarId, new float2(600f, 300f), 400f);
            var m = new HireMechanicCommand().Execute(session);
            var vehicles = garage.Vehicles.Count;
            session.Maintenance.BreakDown(lift.Id);
            Assert.AreEqual(MechanicActivity.Riding, m.Activity, "on the way to the repair");

            Assert.IsTrue(new DismissMechanicCommand(m.Id).Execute(session));

            Assert.AreEqual(0, session.Mechanics.Count);
            Assert.AreEqual(vehicles - 1, garage.Vehicles.Count);
            Assert.AreEqual(0, session.Maintenance.ConditionOf(lift.Id).ClaimedBy, "free for another mechanic");
            Assert.AreEqual(LiftStatus.BrokenDown, session.Maintenance.ConditionOf(lift.Id).Status);
            Assert.IsFalse(new DismissMechanicCommand(m.Id).Execute(session), "unknown id");
        }
    }
}
