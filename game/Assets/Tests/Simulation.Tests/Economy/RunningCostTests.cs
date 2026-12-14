using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Time;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// Hourly running costs (running-costs spec; game-play-economy task 3.2). A game hour is booked on calendar time:
    /// by day one fixed step (0.1 s) is 1.5 game seconds, so one game hour is 2 400 steps.
    /// </summary>
    public sealed class RunningCostTests
    {
        private const int StepsPerDayHour = 2_400;
        private static readonly long ButtonRun = DefaultPrices.List.Lift(TowLiftCatalogue.ButtonId).RunningPerHourTaler;
        private static readonly long TBarRun = DefaultPrices.List.Lift(TowLiftCatalogue.TBarId).RunningPerHourTaler;

        private static GameSession Session()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            var session = new GameSession(terrain, terrain.RemovedTrees);
            Assert.AreEqual(0, session.Calendar.GameSeconds % 3600, "a new game starts on the hour");
            return session;
        }

        private static TowLift Build(GameSession session, string typeId, float x = 0f)
        {
            var b = Base + new Unity.Mathematics.float2(x, 0f);
            var result = new BuildTowLiftCommand(typeId, b, b + (TopFor(300f, 15f) - Base)).Execute(session);
            Assert.IsTrue(result.Built, string.Join(", ", result.Plan.Issues) + " " + result.Affordability);
            return result.Lift;
        }

        private static void Steps(GameSession session, int count)
        {
            for (var i = 0; i < count; i++)
            {
                session.Step();
            }
        }

        [Test]
        public void TwoLifts_OneHour_BookedOnceBySum()
        {
            var session = Session();
            LiftHoursOperationTests.InsideLiftHours(session);
            Build(session, TowLiftCatalogue.ButtonId);
            Build(session, TowLiftCatalogue.TBarId, 100f);
            var afterBuild = session.BalanceTaler;
            var changes = 0;
            session.Ledger.BalanceChanged += _ => changes++;
            Steps(session, StepsPerDayHour - 1);
            Assert.AreEqual(afterBuild, session.BalanceTaler, "nothing booked before the hour is full");
            Steps(session, 1);
            Assert.AreEqual(afterBuild - ButtonRun - TBarRun, session.BalanceTaler);
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void LiftBuiltHalfWay_PaysHalfAnHour()
        {
            var session = Session();
            Steps(session, StepsPerDayHour / 2);
            Build(session, TowLiftCatalogue.TBarId);
            var afterBuild = session.BalanceTaler;
            Steps(session, StepsPerDayHour / 2);
            Assert.AreEqual(afterBuild - TBarRun / 2, session.BalanceTaler);
        }

        [Test]
        public void StoppedLift_CostsNothing()
        {
            var session = Session();
            LiftHoursOperationTests.InsideLiftHours(session); // no opening at 08:30 restarts it
            Build(session, TowLiftCatalogue.TBarId).Stop();
            var afterBuild = session.BalanceTaler;
            Steps(session, StepsPerDayHour);
            Assert.AreEqual(afterBuild, session.BalanceTaler);
        }

        [Test]
        public void Apartment_CostsWhileItStands()
        {
            var running = new RunningCosts();
            var ledger = new Ledger(1_000);
            running.Accrue(3_600, DefaultPrices.List.Building("apartment.small.luxurious").RunningPerHourTaler, ledger);
            Assert.AreEqual(1_000 - 25, ledger.BalanceTaler);
        }

        [Test]
        public void SameBalance_AtTwoGameSpeeds()
        {
            var normal = Session();
            var fast = Session();
            foreach (var s in new[] { normal, fast })
            {
                Build(s, TowLiftCatalogue.ButtonId);
                Build(s, TowLiftCatalogue.TBarId, 100f);
            }

            const int tenHours = 10 * StepsPerDayHour;
            while (normal.Clock.Steps < tenHours)
            {
                normal.Advance(1.0 / 60.0); // 60 fps at 1×
            }

            while (fast.Clock.Steps < tenHours)
            {
                fast.Advance(5.0 / 60.0); // 60 fps at 5×
            }

            Assert.AreEqual(normal.Calendar.GameSeconds, fast.Calendar.GameSeconds);
            Assert.AreEqual(normal.BalanceTaler, fast.BalanceTaler);
            Assert.AreEqual(Mogul.Simulation.Economy.BalanceCatalogue.Shipped.Start.BalanceTaler - normal.QuoteTowLine(normal.Lifts.TowLifts[0].Plan).TotalTaler
                - normal.QuoteTowLine(normal.Lifts.TowLifts[1].Plan).TotalTaler - 9 * (ButtonRun + TBarRun), normal.BalanceTaler, "08:00 to 18:00 runs the lifts from 08:30 to 17:30");
        }

        [Test]
        public void Booking_MayOverdraw()
        {
            var running = new RunningCosts();
            var ledger = new Ledger(50);
            running.Accrue(3_600, 140, ledger);
            Assert.AreEqual(-90, ledger.BalanceTaler);
        }

        [Test]
        public void NightStep_SplitsAtEveryHour()
        {
            var running = new RunningCosts();
            var ledger = new Ledger(0);
            var bookings = 0;
            running.Booked += _ => bookings++;
            running.Accrue(3_960, 3_600, ledger); // one night step at 1 Taler per second
            Assert.AreEqual(1, bookings);
            Assert.AreEqual(-3_600, ledger.BalanceTaler);
            Assert.AreEqual(360, running.SecondsIntoHour);
            Assert.AreEqual(360.0, running.AccruedTaler, 1e-9);
        }

        [Test]
        public void ThousandHours_DoNotDrift()
        {
            const double rate = 97.37;
            var running = new RunningCosts();
            var ledger = new Ledger(0);
            for (var i = 0; i < 1_000 * StepsPerDayHour; i++)
            {
                running.Accrue(i % 2 == 0 ? 1 : 2, rate, ledger); // 1.5 game seconds a step on average
            }

            var exact = rate * 1_000;
            Assert.AreEqual(exact, -ledger.BalanceTaler + running.AccruedTaler, 1e-6);
            Assert.AreEqual(exact, -ledger.BalanceTaler, 0.5);
        }

        [Test]
        public void SessionThroughANight_BooksEveryHour()
        {
            var session = Session();
            Build(session, TowLiftCatalogue.TBarId);
            var afterBuild = session.BalanceTaler;
            var start = session.Calendar.GameSeconds;
            while (session.Calendar.GameSeconds - start < GameCalendar.SecondsPerDay)
            {
                session.Step();
            }

            var hours = (session.Calendar.GameSeconds - start) / 3600.0;
            Assert.AreEqual(24.0, hours, 0.01);
            Assert.AreEqual(9.0 * TBarRun, afterBuild - session.BalanceTaler + session.RunningCosts.AccruedTaler, TBarRun * 3.0 / 3600.0,
                "the lift runs only from 08:30 to 17:30 (lift-opening-hours)");
        }
    }
}
