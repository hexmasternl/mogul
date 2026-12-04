using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Time;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Maintenance
{
    /// <summary>maintenance-mechanics spec "Falling behind": one mechanic for ten lifts against four, same seed.</summary>
    public sealed class FallingBehindTests
    {
        private struct Outcome
        {
            public int Breakdowns;
            public int Closures;
            public double Lowest;
            public bool SawWorn;
            public bool SawPoor;
        }

        private static Outcome Run(int mechanics, int days = 10)
        {
            var session = MaintenanceTestWorld.Session();
            var garage = MaintenanceTestWorld.Garage(session, MechanicHiringTests.GarageSpot);
            for (var i = 0; i < 10; i++)
            {
                MaintenanceTestWorld.Detachable(session, new float2(250f + i * 210f, 350f + (i % 3) * 150f), 800f);
            }

            for (var i = 0; i < mechanics; i++)
            {
                Assert.IsNotNull(new HireMechanicCommand(garage.Id).Execute(session));
            }

            var m = session.Maintenance;
            var outcome = new Outcome { Lowest = 100.0 };
            m.LiftBrokeDown += _ => outcome.Breakdowns++;
            m.LiftClosedForSafety += _ => outcome.Closures++;

            // Drive maintenance through the operating day directly (6 game s per step, as by day); the lifts' cables stay
            // switched on unless maintenance stops them, so the motion code need not run.
            for (var d = 0; d < days; d++)
            {
                var morning = GameClockSettings.NewGameSeconds + d * GameCalendar.SecondsPerDay;
                for (long t = 0; t < 13 * 3600; t += 6)
                {
                    m.Step(morning + t, morning + t + 6);
                    if (t % 600 == 0)
                    {
                        foreach (var c in m.Conditions)
                        {
                            outcome.Lowest = System.Math.Min(outcome.Lowest, c.Percent);
                            outcome.SawWorn |= c.Band == ConditionBand.Worn;
                            outcome.SawPoor |= c.Band == ConditionBand.Poor;
                        }
                    }
                }
            }

            return outcome;
        }

        [Test]
        public void OneMechanicForTenLifts_FallsBehind_FourKeepUp()
        {
            var one = Run(1);
            var four = Run(4);
            TestContext.WriteLine($"1 mechanic: {one.Breakdowns} breakdowns, {one.Closures} closures, lowest {one.Lowest:F1}%");
            TestContext.WriteLine($"4 mechanics: {four.Breakdowns} breakdowns, {four.Closures} closures, lowest {four.Lowest:F1}%");
            Assert.IsTrue(one.SawWorn, "lifts drop into Worn while waiting");
            Assert.IsTrue(one.SawPoor, "lifts drop into Poor while waiting");
            Assert.Greater(one.Breakdowns + one.Closures, four.Breakdowns + four.Closures, "more breakdowns than with enough mechanics");
            Assert.Greater(four.Lowest, one.Lowest);
        }
    }
}
