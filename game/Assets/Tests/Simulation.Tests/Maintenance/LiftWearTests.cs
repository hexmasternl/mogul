using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>lift-condition spec "Wear while running" on the calendar's day time (design §2).</summary>
    public sealed class LiftWearTests
    {
        private static void RunGameHours(GameSession session, double hours)
        {
            var until = session.Calendar.GameSeconds + (long)(hours * 3600);
            while (session.Calendar.GameSeconds < until)
            {
                session.Step();
            }
        }

        private static GameSession QuietSession()
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.BreakdownScale = 0.0; // wear only: no random breakdowns in these tests
            return session;
        }

        [Test]
        public void ButtonLift_RunningFiveGameHours_EndsAt98Percent()
        {
            var session = QuietSession();
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 300f);
            Assert.IsFalse(session.Calendar.IsNight, "a new game starts at 08:00");
            Mogul.Tests.Lifts.LiftHoursOperationTests.InsideLiftHours(session); // 10:00 to 15:00, inside the lift hours
            RunGameHours(session, 5);
            Assert.AreEqual(98.0, session.Maintenance.ConditionOf(lift.Id).Percent, 1e-6);
        }

        [Test]
        public void StoppedLift_DoesNotWear()
        {
            var session = QuietSession();
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.TBarId, new float2(400f, 400f), 600f);
            Mogul.Tests.Lifts.LiftHoursOperationTests.InsideLiftHours(session); // no opening at 08:30 restarts it
            lift.Stop();
            RunGameHours(session, 5);
            Assert.AreEqual(100.0, session.Maintenance.ConditionOf(lift.Id).Percent);
        }

        [Test]
        public void EachKind_WearsAtItsRate()
        {
            var session = QuietSession();
            var chair = MaintenanceTestWorld.Chair(session, new float2(400f, 400f));
            var detachable = MaintenanceTestWorld.Detachable(session, new float2(800f, 400f));
            for (var i = 0; i < 60; i++)
            {
                session.Maintenance.Tick();
            }

            Assert.AreEqual(99.2, session.Maintenance.ConditionOf(chair.Id).Percent, 1e-9);
            Assert.AreEqual(98.8, session.Maintenance.ConditionOf(detachable.Id).Percent, 1e-9);
        }

        [Test]
        public void Condition_NeverGoesBelowZero()
        {
            var session = QuietSession();
            var lift = MaintenanceTestWorld.Detachable(session, new float2(800f, 400f));
            var c = session.Maintenance.ConditionOf(lift.Id);
            session.Maintenance.SetCondition(lift.Id, 0.01);
            session.Maintenance.Tick();
            Assert.AreEqual(0.0, c.Percent);
        }

        [Test]
        public void TheNight_AddsNoWear()
        {
            var session = QuietSession();
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 300f);
            RunGameHours(session, 13); // 08:00 → 21:00
            var evening = session.Maintenance.ConditionOf(lift.Id).Percent;
            Assert.AreEqual(100.0 - 9 * 0.4, evening, 3 * 0.4 / 60.0, "it runs only from 08:30 to 17:30 (lift-opening-hours)");
            while (session.Calendar.IsNight || session.Calendar.Hour < 8)
            {
                session.Step();
            }

            Assert.AreEqual(evening, session.Maintenance.ConditionOf(lift.Id).Percent, 0.4 / 60.0 + 1e-9, "at most the first morning minute");
        }

        [Test]
        public void DaytimeSeconds_CountOnlyEightToTwentyOne()
        {
            var eight = GameClockSettings.NewGameSeconds;
            Assert.AreEqual(13 * 3600, GameCalendar.DaytimeSecondsBetween(eight, eight + 86_400));
            Assert.AreEqual(0, GameCalendar.DaytimeSecondsBetween(eight + 13 * 3600, eight + 24 * 3600));
            Assert.AreEqual(GameCalendar.DayIndexAt(eight) + 1, GameCalendar.DayIndexAt(eight + 16 * 3600 + 1), "midnight starts a new day");
        }
    }
}
