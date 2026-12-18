using System;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Time;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Structures
{
    /// <summary>structure-details spec "Common facts", "Build date is recorded" and "Lift facts" (tasks 1.2, 1.3).</summary>
    public sealed class StructureFactsTests
    {
        public static long At(int year, int month, int day, int hour = 10) =>
            (long)(new DateTime(year, month, day, hour, 0, 0) - GameClockSettings.Epoch).TotalSeconds;

        [Test]
        public void TBarBuiltOnThirdOfDecember_ReportsThatDate()
        {
            var session = MaintenanceTestWorld.Session();
            session.Calendar.Set(At(2026, 12, 3));
            var tbar = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(500f, 400f), 600f);
            session.Calendar.Set(At(2027, 1, 15));

            var facts = session.Facts.For(new StructureRef(StructureKind.Lift, tbar.Id));

            Assert.IsNotNull(facts);
            Assert.IsTrue(facts.BuiltOnGameSeconds.HasValue);
            var date = GameCalendar.LocalDateTimeAt(facts.BuiltOnGameSeconds.Value);
            Assert.AreEqual(new DateTime(2026, 12, 3), date.Date);
            Assert.AreEqual("T-bar " + tbar.Id, facts.Name);
        }

        [Test]
        public void NewRestaurant_ReportsTodayAndRevenueZero()
        {
            var session = MaintenanceTestWorld.Session();
            var venue = session.AddVenue("venue.restaurant.regular");

            var facts = session.Facts.For(new StructureRef(StructureKind.Venue, venue.Id));

            Assert.AreEqual(session.Calendar.GameSeconds, facts.BuiltOnGameSeconds);
            Assert.AreEqual(0, facts.RevenueTodayTaler);
            Assert.AreEqual(0, facts.RevenueSeasonTaler);
            Assert.AreEqual("Gasthof zur Post", facts.Name);
            Assert.AreEqual(3.0, facts.RunningCostPerHourTaler, "the price list's running cost (game-play-food-drink-catalogue-expansion)");
        }

        [Test]
        public void RunningLift_ReportsItsPriceListRunningCost()
        {
            var session = MaintenanceTestWorld.Session();
            var tbar = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(500f, 400f), 600f);
            Assert.IsTrue(session.Prices.TryGetLift(tbar.Type.Id, out var price));

            var facts = session.Facts.For(new StructureRef(StructureKind.Lift, tbar.Id));

            Assert.AreEqual(tbar.State.Running ? price.RunningPerHourTaler : 0.0, facts.RunningCostPerHourTaler);
        }

        [Test]
        public void UnknownStructure_HasNoFacts() =>
            Assert.IsNull(MaintenanceTestWorld.Session().Facts.For(new StructureRef(StructureKind.Hotel, 42)));

        [Test]
        public void NeverServicedLift_ShowsNever()
        {
            var session = MaintenanceTestWorld.Session();
            var tbar = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(500f, 400f), 600f);

            var c = session.Maintenance.ConditionOf(tbar.Id);

            Assert.IsNull(c.LastServicedAt);
            Assert.AreEqual("Never", TimeAgo.Format(c.LastServicedAt, session.Calendar.GameSeconds));
        }

        [Test]
        public void LiftServicedThreeGameDaysAgo_ShowsThreeDaysAgo()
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
            m.AdvanceMechanics(45 * 60.0 + 1e-3);
            var c = m.ConditionOf(tbar.Id);
            Assert.AreEqual(session.Calendar.GameSeconds, c.LastServicedAt, "the finished service is recorded");

            session.Calendar.Set(c.LastServicedAt.Value + 3 * TimeAgo.SecondsPerDay + 5 * TimeAgo.SecondsPerHour);

            Assert.AreEqual("3 days ago", TimeAgo.Format(c.LastServicedAt, session.Calendar.GameSeconds));
        }

        [TestCase(null, 0L, "Never")]
        [TestCase(0L, 59L * 60, "Just now")]
        [TestCase(0L, 3_600L, "1 hour ago")]
        [TestCase(0L, 5 * 3_600L + 59, "5 hours ago")]
        [TestCase(0L, 86_400L, "1 day ago")]
        [TestCase(0L, 3 * 86_400L + 7_200, "3 days ago")]
        public void TimeAgo_FormatsWholeDaysHoursOrJustNow(long? then, long now, string expected) =>
            Assert.AreEqual(expected, TimeAgo.Format(then, now));
    }
}
