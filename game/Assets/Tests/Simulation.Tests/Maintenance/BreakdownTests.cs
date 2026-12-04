using System.Collections.Generic;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>lift-condition spec "Random breakdowns" and "Broken-down lift stops" (design §2).</summary>
    public sealed class BreakdownTests
    {
        private static GameSession PoorLifts(int count, double percent = 40.0)
        {
            var session = MaintenanceTestWorld.Session();
            session.Maintenance.WearScale = 0.0;
            for (var i = 0; i < count; i++)
            {
                var lift = MaintenanceTestWorld.Chair(session, new float2(300f + i * 150f, 400f));
                session.Maintenance.SetCondition(lift.Id, percent);
            }

            return session;
        }

        private static List<(int Minute, int Lift)> Breakdowns(GameSession session, int minutes)
        {
            var log = new List<(int, int)>();
            var minute = 0;
            session.Maintenance.LiftBrokeDown += id => log.Add((minute, id));
            for (minute = 0; minute < minutes; minute++)
            {
                session.Maintenance.Tick();
            }

            return log;
        }

        [Test]
        public void SameSeed_GivesTheSameBreakdownMinutes()
        {
            var a = Breakdowns(PoorLifts(8), 13 * 60);
            var b = Breakdowns(PoorLifts(8), 13 * 60);
            Assert.IsNotEmpty(a, "Poor lifts break down within a day");
            CollectionAssert.AreEqual(a, b);
        }

        [TestCase(ConditionBand.Good, 0.005)]
        [TestCase(ConditionBand.Worn, 0.03)]
        [TestCase(ConditionBand.Poor, 0.10)]
        public void HourlyRate_Over100000Hours_IsWithinTenPercent(ConditionBand band, double expected)
        {
            const int hours = 100_000;
            var stream = new Random(MaintenanceState.BreakdownSeed);
            var hoursWithBreakdown = 0;
            for (var h = 0; h < hours; h++)
            {
                var broke = false;
                for (var m = 0; m < 60; m++)
                {
                    broke |= MaintenanceSystem.RollBreakdown(ref stream, band); // every minute draws, as the tick does
                }

                if (broke)
                {
                    hoursWithBreakdown++;
                }
            }

            Assert.AreEqual(expected, hoursWithBreakdown / (double)hours, expected * 0.1);
        }

        [Test]
        public void Breakdown_StopsTheLift_AndRaisesTheEvent()
        {
            var session = PoorLifts(1, 30.0);
            var lift = session.Lifts.ChairLifts[0];
            var events = Breakdowns(session, 2000);
            Assert.IsNotEmpty(events);
            var c = session.Maintenance.ConditionOf(lift.Id);
            Assert.AreEqual(LiftStatus.BrokenDown, c.Status);
            Assert.IsFalse(lift.State.Running, "the lift's own smooth stop was called");
            Assert.AreEqual(1, events.Count, "a broken-down lift rolls no more");
            Assert.AreEqual(30.0, c.Percent, "no wear in this test");
        }

        [Test]
        public void BrokenDownLift_StandingStill_DoesNotWear()
        {
            var session = PoorLifts(1, 30.0);
            var lift = session.Lifts.ChairLifts[0];
            Breakdowns(session, 2000);
            session.Maintenance.WearScale = 1.0;
            for (var i = 0; i < 600; i++)
            {
                session.Step(); // the cable coasts to a stop
            }

            var stopped = session.Maintenance.ConditionOf(lift.Id).Percent;
            for (var i = 0; i < 5 * 600; i++)
            {
                session.Step();
            }

            Assert.AreEqual(0f, lift.State.Speed);
            Assert.AreEqual(stopped, session.Maintenance.ConditionOf(lift.Id).Percent, "5 hours standing still");
        }
    }
}
