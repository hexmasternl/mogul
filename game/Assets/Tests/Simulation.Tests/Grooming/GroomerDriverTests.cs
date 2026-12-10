using System.Linq;
using Mogul.Simulation.Grooming;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Grooming.GroomingTestWorld;

namespace Mogul.Tests.Grooming
{
    /// <summary>maintenance-mechanics "Mechanics drive groomers at night" (game-play-mechanic-pool task 2.1).</summary>
    public sealed class GroomerDriverTests
    {
        public static readonly float2 GarageA = new float2(1200f, 150f);
        public static readonly float2 GarageB = new float2(1300f, 150f);

        /// <summary>A valley with <paramref name="slopes"/> slopes and two garages, clock at 3 December 18:00.</summary>
        public static GameSession TwoGarages(int slopes, out BuiltServiceBuilding a, out BuiltServiceBuilding b)
        {
            var session = NightRunStepTests.Resort(slopes, out _, mechanics: 0);
            a = session.ServiceBuildings.All.Single(g => g.Design.Kind == ServiceBuildingKind.MaintenanceGarage);
            b = MaintenanceTestWorld.Garage(session, GarageB);
            return session;
        }

        private static void Hire(GameSession session, BuiltServiceBuilding garage, int n)
        {
            for (var i = 0; i < n; i++)
            {
                Assert.IsNotNull(new HireMechanicCommand(garage.Id).Execute(session));
            }
        }

        [Test]
        public void MoreGroomersThanMechanics_OneGroomerStaysParked()
        {
            var session = TwoGarages(0, out var a, out var b);
            Hire(session, a, 2);
            Hire(session, b, 1);

            var drivers = session.Grooming.AssignDrivers();

            Assert.AreEqual(4, session.Grooming.Fleet().Count);
            Assert.AreEqual(3, drivers.Count);
            Assert.AreEqual(3, drivers.Select(d => d.MechanicId).Distinct().Count(), "a mechanic drives one groomer");
            Assert.AreEqual(3, drivers.Select(d => (d.GarageId, d.Index)).Distinct().Count(), "a groomer has one driver");
        }

        [Test]
        public void BusyMechanic_DoesNotDrive()
        {
            var session = NightRunStepTests.Resort(0, out _, mechanics: 0);
            var garage = session.ServiceBuildings.All.Single(g => g.Design.Kind == ServiceBuildingKind.MaintenanceGarage);
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(600f, 300f), 400f);
            Hire(session, garage, 1);
            session.Maintenance.BreakDown(lift.Id); // the first mechanic rides out to repair it
            Hire(session, garage, 1);

            var drivers = session.Grooming.AssignDrivers();

            Assert.AreEqual(1, drivers.Count);
            Assert.AreEqual(session.Mechanics.All[1].Id, drivers[0].MechanicId);
        }

        [Test]
        public void OwnGarageFirst()
        {
            var session = TwoGarages(0, out var a, out var b);
            Hire(session, a, 1);
            Hire(session, b, 2);

            var drivers = session.Grooming.AssignDrivers();

            Assert.AreEqual(3, drivers.Count);
            var atB = drivers.Where(d => d.GarageId == b.Id).ToList();
            Assert.AreEqual(2, atB.Count);
            Assert.IsTrue(atB.All(d => d.HomeGarageId == b.Id), "garage 2's groomers are driven by its own mechanics");
            Assert.AreEqual(1, drivers.Count(d => d.GarageId == a.Id));
        }

        [Test]
        public void WinchGroomerFirst_AtTheOwnGarage()
        {
            var session = NightRunStepTests.Resort(0, out _, mechanics: 0);
            var garage = session.ServiceBuildings.All.Single(g => g.Design.Kind == ServiceBuildingKind.MaintenanceGarage);
            var fleet = session.Grooming.GroomersAt(garage.Id);
            var winch = new Groomer(garage.Id, 1, fleet[1].VehicleId, GroomerKind.Winch, fleet[1].Home);
            var mechanic = new FreeMechanic(7, garage.Id, fleet[0].Home, fleet[0].Home, true);

            var drivers = GroomerDriverAssigner.Assign(new[] { fleet[0], winch }, new[] { mechanic });

            Assert.AreEqual(1, drivers.Count);
            Assert.AreEqual(1, drivers[0].Index, "the winch groomer is driven");
        }

        [Test]
        public void DriverFromAnotherGarage_RidesThereFirst_At30KmH_AndMustRideBack()
        {
            var session = TwoGarages(0, out var a, out var b);
            Hire(session, a, 3);

            var drivers = session.Grooming.AssignDrivers();

            Assert.AreEqual(3, drivers.Count);
            var away = drivers.Single(d => d.GarageId == b.Id);
            Assert.AreEqual(a.Id, away.HomeGarageId);
            var metres = math.distance(away.From, away.GroomerHome);
            Assert.AreEqual(metres / (30.0 / 3.6), away.RideInSeconds, 1e-6);
            Assert.Greater(away.RideInSeconds, 0.0);
            Assert.Greater(away.RideBackSeconds, 0.0);
            var groomer = session.Grooming.GroomersAt(b.Id).Single(g => g.Index == away.Index);
            var slot = away.SlotFor(groomer, 1000, 50_000);
            Assert.AreEqual(1000 + away.RideInSeconds, slot.ReadyAtSeconds, 1e-6);
            Assert.AreEqual(50_000 - away.RideBackSeconds, slot.HomeBySeconds, 1e-6);
            Assert.IsTrue(drivers.Where(d => d.GarageId == a.Id).All(d => d.RideInSeconds == 0.0 && d.RideBackSeconds == 0.0));
        }

        [Test]
        public void Drivers_TakeNoLiftJobs_CannotBeDismissed_AndAreBackInTheMorning()
        {
            var session = TwoGarages(2, out var a, out var b);
            Hire(session, a, 3);
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(600f, 300f), 400f);

            Step(session, At(12, 3, 19, 5));

            Assert.AreEqual(3, session.Grooming.Drivers.Count);
            Assert.IsTrue(session.Mechanics.All.All(m => m.Activity == MechanicActivity.DrivingGroomer));
            var driver = session.Mechanics.All[0];
            Assert.AreEqual(MechanicPool.DrivingTonightText, session.Mechanics.DismissBlockedText(driver.Id));
            Assert.IsFalse(new DismissMechanicCommand(driver.Id).Execute(session), "driving a groomer tonight");
            Assert.AreEqual(3, session.Mechanics.Count);
            session.Maintenance.BreakDown(lift.Id);
            Assert.AreEqual(0, session.Maintenance.ConditionOf(lift.Id).ClaimedBy, "drivers take no lift jobs at night");

            Step(session, At(12, 4, 8));

            Assert.AreEqual(0, session.Grooming.Drivers.Count);
            foreach (var m in session.Mechanics.All)
            {
                Assert.AreEqual(MechanicActivity.Idle, m.Activity);
                Assert.AreEqual(m.Home, m.Position, "at their home garage");
            }

            Assert.AreEqual(4, session.Grooming.GroomersLastNight);
            Assert.AreEqual(3, session.Grooming.DriversLastNight);
            session.Maintenance.FindWorkForIdleMechanics();
            Assert.AreNotEqual(0, session.Maintenance.ConditionOf(lift.Id).ClaimedBy, "they can claim lift jobs again");
        }

        [Test]
        public void DriverPlace_RidesIn_ParksBesideTheGarage_RidesBack_AndEndsInItsSpot()
        {
            var from = new float2(0f, 0f);
            var groomer = new float2(100f, 0f);
            var home = new float2(0f, 10f);
            var d = new GroomerDriver(1, 1, 2, 0, from, groomer, home, 12.0, 10.0);

            var riding = d.PlaceAt(1006, 1000, 2000);
            Assert.IsTrue(riding.Riding);
            Assert.IsFalse(riding.AtHome);
            Assert.AreEqual(50f, riding.Position.x, 1e-3f, "half way at half the ride");
            Assert.AreEqual(90f, riding.Heading, 1e-3f, "heading east");

            var parked = d.PlaceAt(1500, 1000, 2000);
            Assert.IsFalse(parked.Riding);
            Assert.IsFalse(parked.AtHome);
            Assert.AreEqual(GroomerDriver.ParkAside, math.distance(parked.Position, groomer), 1e-3f, "beside the groomer's spot");

            var back = d.PlaceAt(2005, 1000, 2000);
            Assert.IsTrue(back.Riding);
            Assert.AreEqual(0.5f, math.distance(back.Position, groomer) / math.distance(home, groomer), 1e-3f);

            var done = d.PlaceAt(2011, 1000, 2000);
            Assert.IsTrue(done.AtHome);
            Assert.AreEqual(home, done.Position);
        }

        [Test]
        public void DriverPlace_AtTheOwnGarage_StaysInItsSpot()
        {
            var spot = new float2(5f, 5f);
            var d = new GroomerDriver(1, 1, 1, 0, spot, new float2(8f, 5f), spot, 0.0, 0.0);

            Assert.IsTrue(d.PlaceAt(1500, 1000, 2000).AtHome);
        }

        /// <summary>Steps the whole session (maintenance and grooming) in <paramref name="step"/> s steps to <paramref name="to"/>.</summary>
        public static void Step(GameSession session, long to, long step = 60)
        {
            var t = session.Calendar.GameSeconds;
            while (t < to)
            {
                var next = System.Math.Min(to, t + step);
                session.Calendar.Set(next);
                session.Maintenance.Step(t, next);
                session.Grooming.Step(t, next);
                t = next;
            }
        }
    }
}
