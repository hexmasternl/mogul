using System;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using NUnit.Framework;

namespace Mogul.Tests.Time
{
    /// <summary>The game calendar (game-hud-time-of-day task 1.1, game-clock spec).</summary>
    public sealed class GameCalendarTests
    {
        private const double Step = FixedStepClock.DefaultStepSeconds;

        [Test]
        public void ANewGame_StartsOnSunday1November2026At0800()
        {
            var calendar = new GameCalendar();

            Assert.AreEqual(new DateTime(2026, 11, 1, 8, 0, 0), calendar.LocalDateTime);
            Assert.AreEqual(DayOfWeek.Sunday, calendar.Weekday);
            Assert.AreEqual(305, calendar.DayOfYear);
            Assert.IsFalse(calendar.IsNight);
            Assert.IsFalse(calendar.IsSummerTime);
        }


        [Test]
        public void TwoThousandFourHundredSteps_From0800_Reach0900()
        {
            var calendar = new GameCalendar();
            for (var i = 0; i < 2400; i++)
            {
                calendar.Advance(Step);
            }

            Assert.AreEqual(new DateTime(2026, 11, 1, 9, 0, 0), calendar.LocalDateTime, "one game hour in 4 real minutes");
            Assert.AreEqual(0, calendar.RemainderTenths);
        }

        [Test]
        public void OneDayStep_Is1Point5GameSeconds()
        {
            var calendar = new GameCalendar();

            calendar.Advance(Step);
            Assert.AreEqual(GameClockSettings.NewGameSeconds + 1, calendar.GameSeconds);
            Assert.AreEqual(5, calendar.RemainderTenths);

            calendar.Advance(Step);
            Assert.AreEqual(GameClockSettings.NewGameSeconds + 3, calendar.GameSeconds);
            Assert.AreEqual(0, calendar.RemainderTenths);
        }

        [Test]
        public void TenThousandSteps_From0800_Reach121000_WithoutDrift()
        {
            var calendar = new GameCalendar();
            for (var i = 0; i < 10_000; i++)
            {
                calendar.Advance(Step);
            }

            Assert.AreEqual(GameClockSettings.NewGameSeconds + 15_000, calendar.GameSeconds);
            Assert.AreEqual(0, calendar.RemainderTenths);
            Assert.AreEqual(new DateTime(2026, 11, 1, 12, 10, 0), calendar.LocalDateTime);
        }

        [Test]
        public void TheNight_LandsOn0800NextDay_InAboutTenSeconds()
        {
            var calendar = AtLocal(2026, 11, 1, 21, 0);
            Assert.IsTrue(calendar.IsNight);

            var steps = StepsUntilMorning(calendar);

            Assert.That(steps, Is.InRange(90, 110), "100 ± 10 steps (10 ± 1 real seconds)");
            Assert.AreEqual(new DateTime(2026, 11, 2, 8, 0, 0), calendar.LocalDateTime, "lands on 08:00:00 exactly");
            Assert.AreEqual(0, calendar.RemainderTenths);
            Assert.AreEqual(DayOfWeek.Monday, calendar.Weekday);
            Assert.IsFalse(calendar.IsNight);

            calendar.Advance(Step);
            Assert.AreEqual(new DateTime(2026, 11, 2, 8, 0, 1), calendar.LocalDateTime, "the day rate applies again");
            Assert.AreEqual(5, calendar.RemainderTenths);
        }

        [Test]
        public void AStepCrossing0800_StopsTheNightThere_AndRunsTheRestAtTheDayRate()
        {
            // 100 s before 08:00: a night step (396 s) would overshoot; 100 s at night is 1000/3960 of the step, the
            // other 2960/3960 runs at 1.5 game seconds per step: 1.12 s, so 1.1 s in whole tenths.
            var calendar = AtLocal(2026, 11, 2, 7, 58);
            calendar.Set(calendar.GameSeconds + 20);
            calendar.Advance(Step);

            Assert.AreEqual(new DateTime(2026, 11, 2, 8, 0, 1), calendar.LocalDateTime);
            Assert.AreEqual(1, calendar.RemainderTenths);
        }

        [Test]
        public void AStepCrossing2100_RunsTheRestAtTheNightRate()
        {
            var calendar = AtLocal(2026, 11, 1, 20, 59);
            calendar.Set(calendar.GameSeconds + 59); // 1 s before 21:00: 2/3 of the step runs by day, the last 1/3 at night (396 s / 3 = 132 s)
            calendar.Advance(Step);

            Assert.AreEqual(new DateTime(2026, 11, 1, 21, 0, 0).AddSeconds(132), calendar.LocalDateTime);
            Assert.AreEqual(0, calendar.RemainderTenths);
            Assert.IsTrue(calendar.IsNight);
        }

        [Test]
        public void TheYearEnd_RollsOverToFriday1January2027()
        {
            var calendar = AtLocal(2026, 12, 31, 20, 59);
            Assert.AreEqual(DayOfWeek.Thursday, calendar.Weekday);

            RunPast2100(calendar);
            StepsUntilMorning(calendar);

            Assert.AreEqual(new DateTime(2027, 1, 1, 8, 0, 0), calendar.LocalDateTime);
            Assert.AreEqual(DayOfWeek.Friday, calendar.Weekday);
            Assert.AreEqual(1, calendar.DayOfYear);
        }

        [Test]
        public void TheLeapDay_FollowsThe28thOfFebruary2028()
        {
            var calendar = AtLocal(2028, 2, 28, 20, 59);

            RunPast2100(calendar);
            StepsUntilMorning(calendar);

            Assert.AreEqual(new DateTime(2028, 2, 29, 8, 0, 0), calendar.LocalDateTime);
            Assert.AreEqual(DayOfWeek.Tuesday, calendar.Weekday);
        }

        [Test]
        public void TheSummerTimeNight_27To28March2027_LandsOn0800SummerTime()
        {
            var calendar = AtLocal(2027, 3, 27, 21, 0);
            Assert.AreEqual(DayOfWeek.Saturday, calendar.Weekday);
            Assert.IsFalse(calendar.IsSummerTime);

            var steps = StepsUntilMorning(calendar);

            // The shorter night does not end on a whole step: the clock stops at 08:00 and the rest of the step runs
            // at the day rate, so the first step of the morning ends a few seconds after 08:00.
            Assert.AreEqual(new DateTime(2027, 3, 28, 8, 0, 0), calendar.LocalDateTime.AddSeconds(-calendar.Second));
            Assert.That(calendar.Second, Is.LessThan(6));
            Assert.IsTrue(calendar.IsSummerTime);
            Assert.AreEqual(DayOfWeek.Sunday, calendar.Weekday);
            Assert.That(steps, Is.InRange(90, 110), "the shorter night still takes about 10 s");
        }

        [Test]
        public void SummerTime_StartsAt0200OnTheLastSundayOfMarch()
        {
            var before = AtLocal(2027, 3, 28, 1, 59);
            Assert.IsFalse(before.IsSummerTime);
            before.Set(before.GameSeconds + 60);
            Assert.AreEqual(new DateTime(2027, 3, 28, 3, 0, 0), before.LocalDateTime, "02:00 becomes 03:00");
        }

        [Test]
        public void ADayAtTheDayRate_Takes52RealMinutes()
        {
            var calendar = new GameCalendar();
            var steps = 0;
            while (!calendar.IsNight)
            {
                calendar.Advance(Step);
                steps++;
            }

            Assert.AreEqual(52 * 60 * 10, steps);
            Assert.AreEqual(new DateTime(2026, 11, 1, 21, 0, 0), calendar.LocalDateTime);
        }

        [Test]
        public void ADayStep_AddsExactlyTheRateTimesTheStep_CarryingTheFraction()
        {
            var calendar = new GameCalendar();
            var start = calendar.ExactGameSeconds;

            calendar.Advance(Step);

            var expectedTenths = (long)Math.Round(GameClockSettings.DayRate * Step * GameCalendar.TenthsPerSecond);
            Assert.AreEqual(start + expectedTenths / 10.0, calendar.ExactGameSeconds, 1e-9);
            Assert.AreEqual(GameClockSettings.NewGameSeconds + expectedTenths / 10, calendar.GameSeconds);
            Assert.AreEqual(expectedTenths % 10, calendar.RemainderTenths);
        }

        [Test]
        public void AStepCrossing2100_FromHalfASecondBefore_IsExactInTenths()
        {
            var calendar = AtLocal(2026, 11, 1, 20, 59);
            var nine = calendar.GameSeconds + 60;
            calendar.Set(nine - 1, 5); // 20:59:59.5

            calendar.Advance(Step);

            var day = (long)Math.Round(GameClockSettings.DayRate * Step * 10);
            var night = (long)Math.Round(GameClockSettings.NightRate * Step * 10);
            var restTenths = ((day - 5) * night + day / 2) / day;
            Assert.AreEqual(nine * 10 + restTenths, calendar.GameSeconds * 10 + calendar.RemainderTenths);
            Assert.IsTrue(calendar.IsNight);
        }

        [Test]
        public void AThousandDaySteps_AdvanceExactlyTheRateTimesOneHundredSeconds()
        {
            var calendar = new GameCalendar();
            for (var i = 0; i < 1_000; i++)
            {
                calendar.Advance(Step);
            }

            Assert.AreEqual(GameClockSettings.NewGameSeconds + GameClockSettings.DayRate * 100L, calendar.GameSeconds);
            Assert.AreEqual(0, calendar.RemainderTenths);
        }

        [Test]
        public void Set_ClearsOrKeepsTheCarriedFraction()
        {
            var calendar = new GameCalendar();
            calendar.Set(1000, 5);
            Assert.AreEqual(5, calendar.RemainderTenths);
            calendar.Set(1000);
            Assert.AreEqual(0, calendar.RemainderTenths);
        }

        /// <summary>A calendar at a local wall-clock time away from summer-time changes.</summary>
        internal static GameCalendar AtLocal(int year, int month, int day, int hour, int minute)
        {
            var local = (long)(new DateTime(year, month, day, hour, minute, 0) - GameClockSettings.Epoch).TotalSeconds;
            var calendar = new GameCalendar(local);
            if (calendar.IsSummerTime)
            {
                calendar.Set(local - 3600);
            }

            Assert.AreEqual(new DateTime(year, month, day, hour, minute, 0), calendar.LocalDateTime);
            return calendar;
        }

        private static void RunPast2100(GameCalendar calendar)
        {
            var guard = 0;
            while (!calendar.IsNight && guard++ < 10_000)
            {
                calendar.Advance(Step);
            }
        }

        private static int StepsUntilMorning(GameCalendar calendar)
        {
            var steps = 0;
            while (calendar.IsNight && steps < 10_000)
            {
                calendar.Advance(Step);
                steps++;
            }

            return steps;
        }
    }
}
