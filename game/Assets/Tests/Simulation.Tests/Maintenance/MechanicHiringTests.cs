using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>maintenance-mechanics spec "Hiring a mechanic", "Mechanic wage", "Dismissing a mechanic" (design §4).</summary>
    public sealed class MechanicHiringTests
    {
        public static readonly float2 GarageSpot = new float2(1200f, 150f);

        internal sealed class FakeDay : IDayClock
        {
            public long DayIndex { get; set; }
        }

        internal sealed class WageLog : IWageSink
        {
            public readonly List<long> Paid = new List<long>();

            public void PayWages(long taler) => Paid.Add(taler);
        }

        [Test]
        public void Hire_AddsAnIdleMechanic_AndASnowmobileOnTheForecourt_AndTakesTheFirstWage()
        {
            var session = MaintenanceTestWorld.Session();
            var garage = MaintenanceTestWorld.Garage(session, GarageSpot);
            var balance = session.BalanceTaler;
            var hired = new List<int>();
            session.Maintenance.MechanicHired += hired.Add;

            var m = new HireMechanicCommand(garage.Id).Execute(session);

            Assert.IsNotNull(m);
            Assert.AreEqual(1, session.Maintenance.MechanicsAt(garage.Id));
            Assert.AreEqual(MechanicActivity.Idle, m.Activity);
            Assert.AreEqual(garage.Id, m.GarageId);
            var snowmobile = garage.FindVehicle(m.SnowmobileVehicleId);
            Assert.IsNotNull(snowmobile);
            Assert.AreEqual(ServiceVehicleKind.Snowmobile, snowmobile.Kind);
            Assert.AreEqual(garage.Design.Vehicles.Count, snowmobile.ParkingSpot, "the first mechanic spot");
            Assert.IsTrue(garage.Footprint.Contains(m.Position.xz), "parked on the forecourt");
            Assert.AreEqual(m.Home, m.Position);
            Assert.AreEqual(balance - 230, session.BalanceTaler, "Tl 230 at hiring");
            CollectionAssert.AreEqual(new[] { m.Id }, hired);
        }

        [Test]
        public void FifthMechanic_IsRefused()
        {
            var session = MaintenanceTestWorld.Session();
            var garage = MaintenanceTestWorld.Garage(session, GarageSpot);
            for (var i = 0; i < 4; i++)
            {
                Assert.IsNotNull(new HireMechanicCommand(garage.Id).Execute(session));
            }

            var vehicles = garage.Vehicles.Count;
            var balance = session.BalanceTaler;
            Assert.IsFalse(session.Maintenance.CanHire(garage.Id));
            Assert.IsNull(new HireMechanicCommand(garage.Id).Execute(session));
            Assert.AreEqual(4, session.Maintenance.MechanicsAt(garage.Id));
            Assert.AreEqual(vehicles, garage.Vehicles.Count);
            Assert.AreEqual(balance, session.BalanceTaler);
            Assert.AreEqual(4, garage.Vehicles.Select(v => v.ParkingSpot).Distinct().Count() - 2, "each snowmobile in its own spot");
        }

        [Test]
        public void HiringAtARescueStation_IsRefused()
        {
            var session = MaintenanceTestWorld.Session();
            var rescue = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.RescueStationId, GarageSpot, 0f).Execute(session);
            Assert.IsTrue(rescue.Built);
            Assert.IsNull(new HireMechanicCommand(rescue.Building.Id).Execute(session));
            Assert.IsNull(new HireMechanicCommand(999).Execute(session));
        }

        [Test]
        public void NewDay_WithTwoMechanics_Takes460()
        {
            var session = MaintenanceTestWorld.Session();
            var garage = MaintenanceTestWorld.Garage(session, GarageSpot);
            var day = new FakeDay { DayIndex = 3 };
            var log = new WageLog();
            session.Maintenance.DayClock = day;
            session.Maintenance.Wages = log;
            new HireMechanicCommand(garage.Id).Execute(session);
            new HireMechanicCommand(garage.Id).Execute(session);
            session.Step();
            session.Step();
            CollectionAssert.AreEqual(new long[] { 230, 230 }, log.Paid, "only the hiring wages so far");

            day.DayIndex = 4;
            session.Step();
            session.Step();
            CollectionAssert.AreEqual(new long[] { 230, 230, 460 }, log.Paid);
        }

        [Test]
        public void WageFromTheFile_IsWhatADayBooks()
        {
            // balance-parameters "Wage from the file" (game-economy-balance-parameters task 3.2).
            Assert.AreEqual(230L, Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Staff.MechanicWagePerDayTaler);
            var balance = Mogul.Tests.Economy.StartingBalanceTests.ShippedWith(@"{ ""staff"": { ""mechanicWagePerDayTaler"": 300 } }");
            var session = MaintenanceTestWorld.Session(balance: balance);
            var garage = MaintenanceTestWorld.Garage(session, GarageSpot);
            var day = new FakeDay { DayIndex = 3 };
            var log = new WageLog();
            session.Maintenance.DayClock = day;
            session.Maintenance.Wages = log;
            new HireMechanicCommand(garage.Id).Execute(session);
            session.Step();
            day.DayIndex = 4;
            session.Step();
            CollectionAssert.AreEqual(new long[] { 300, 300 }, log.Paid, "the hiring wage and one day's wage");
        }

        [Test]
        public void CalendarMidnight_PaysTheWages_ThroughTheLedger()
        {
            var session = MaintenanceTestWorld.Session();
            var garage = MaintenanceTestWorld.Garage(session, GarageSpot);
            new HireMechanicCommand(garage.Id).Execute(session);
            new HireMechanicCommand(garage.Id).Execute(session);
            var log = new WageLog();
            session.Maintenance.Wages = log;
            var day = session.Calendar.Day;
            while (session.Calendar.Day == day)
            {
                session.Step();
            }

            CollectionAssert.AreEqual(new long[] { 460 }, log.Paid);
            Assert.IsInstanceOf<CalendarDayClock>(session.Maintenance.DayClock);
            Assert.IsInstanceOf<LedgerWageSink>(new MaintenanceSystem(session).Wages);
        }

        [Test]
        public void Dismiss_RemovesMechanicAndSnowmobile_AndFreesTheClaim()
        {
            var session = MaintenanceTestWorld.Session();
            var garage = MaintenanceTestWorld.Garage(session, GarageSpot);
            var lift = MaintenanceTestWorld.Chair(session, new float2(1200f, 600f));
            var m = new HireMechanicCommand(garage.Id).Execute(session);
            var vehicles = garage.Vehicles.Count;
            Assert.IsTrue(session.Maintenance.BreakDown(lift.Id));
            Assert.AreEqual(m.Id, session.Maintenance.ConditionOf(lift.Id).ClaimedBy, "riding to the repair");
            Assert.AreEqual(MechanicActivity.Riding, m.Activity);

            Assert.IsTrue(new DismissMechanicCommand(m.Id).Execute(session));

            Assert.AreEqual(0, session.Maintenance.State.MechanicCount);
            Assert.AreEqual(vehicles - 1, garage.Vehicles.Count);
            Assert.IsNull(garage.FindVehicle(m.SnowmobileVehicleId));
            var c = session.Maintenance.ConditionOf(lift.Id);
            Assert.AreEqual(0, c.ClaimedBy, "the repair can be claimed again");
            Assert.AreEqual(LiftStatus.BrokenDown, c.Status, "the lift is unchanged");
            Assert.IsFalse(new DismissMechanicCommand(m.Id).Execute(session));

            var other = new HireMechanicCommand(garage.Id).Execute(session);
            session.Maintenance.FindWorkForIdleMechanics();
            Assert.AreEqual(other.Id, c.ClaimedBy);
        }

        [Test]
        public void NoMechanicsWarning_ComesAgain_OnlyAfterAllAreDismissed()
        {
            var session = MaintenanceTestWorld.Session();
            var garage = MaintenanceTestWorld.Garage(session, GarageSpot);
            var lift = MaintenanceTestWorld.Chair(session, new float2(1200f, 600f));
            var m = session.Maintenance;
            m.BreakdownScale = 0;
            var warnings = 0;
            m.LiftsNeedMechanics += () => warnings++;
            m.SetCondition(lift.Id, 80.0);
            m.Tick();
            Assert.AreEqual(1, warnings);

            var mechanic = new HireMechanicCommand(garage.Id).Execute(session);
            new DismissMechanicCommand(mechanic.Id).Execute(session);
            m.SetCondition(lift.Id, 80.0);
            m.Tick();
            Assert.AreEqual(2, warnings, "mechanics were employed and then all dismissed");
        }
    }
}
