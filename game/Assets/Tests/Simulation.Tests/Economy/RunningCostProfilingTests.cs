using System;
using System.Diagnostics;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// Running-cost accrual with 50 lifts and 50 buildings (game-play-economy task 8.3): what one simulation step
    /// adds stays under 0.05 ms and allocates nothing. Measured as an edit-mode performance test over many steps'
    /// worth of accrual (the same calls GameSession.Step makes).
    /// </summary>
    public sealed class RunningCostProfilingTests
    {
        private static GameSession FiftyLiftsAndFiftyBuildings()
        {
            var session = GameSession.FromMap(ChairLiftTestLines.Slope(10f), new MapCover());
            for (var i = 0; i < 25; i++)
            {
                var x = 100f + i * 80f;
                var chair = new ChairLiftLine(ChairLiftCatalogue.DoubleId, new float2(x, 200f), new float2(x, 700f),
                    new[] { new ChairTower(170f, 10), new ChairTower(340f, 10) });
                session.Lifts.AddChairLift(ChairCablePath.Build(chair, session.Field));
                var detach = new DetachableLiftLine(DetachableLiftCatalogue.QuadId, new float2(x + 40f, 200f), new float2(x + 40f, 1000f),
                    new[] { new ChairTower(260f, 12), new ChairTower(530f, 12) });
                session.Lifts.AddDetachableLift(DetachableCablePath.Build(detach, session.Field));
            }

            var designs = ApartmentCatalogue.All;
            for (var i = 0; i < 50; i++)
            {
                var placement = new ApartmentPlacementResult(PlacementIssue.None, 1500f, 1500f, Array.Empty<PoleSpec>(), Array.Empty<int>());
                session.Apartments.Add(designs[i % designs.Count].Id, new float2(100f + i * 40f, 1800f), 0f, placement);
            }

            Assert.AreEqual(50, session.Lifts.ChairLifts.Count + session.Lifts.DetachableLifts.Count);
            Assert.AreEqual(50, session.Apartments.Count);
            return session;
        }

        [Test]
        public void AccrualPerStep_IsUnderFiftyMicroseconds_AndAllocatesNothing()
        {
            var session = FiftyLiftsAndFiftyBuildings();
            const long stepGameSeconds = 6; // one 0.1 s step by day
            for (var i = 0; i < 1_000; i++) // warm up (JIT, first bookings)
            {
                session.RunningCosts.Accrue(stepGameSeconds, session.RunningCostPerHourTaler(), session.Ledger);
            }

            const int runs = 20_000; // 200 game hours: includes bookings
            var allocated = GC.GetAllocatedBytesForCurrentThread();
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < runs; i++)
            {
                session.RunningCosts.Accrue(stepGameSeconds, session.RunningCostPerHourTaler(), session.Ledger);
            }

            watch.Stop();
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            var meanMs = watch.Elapsed.TotalMilliseconds / runs;
            TestContext.WriteLine($"Running-cost accrual with 50 lifts and 50 buildings: {meanMs * 1000.0:F2} µs per step, {allocated} bytes allocated");
            Assert.Less(meanMs, 0.05);
            Assert.AreEqual(0, allocated, "the accrual allocates nothing");
            Assert.Greater(session.RunningCostPerHourTaler(), 0.0);
        }
    }
}
