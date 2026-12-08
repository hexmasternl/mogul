using System.Collections.Generic;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Lifts
{
    /// <summary>
    /// Carriers crossing the loading and unloading points per step, for every lift type (game-play-real-time-motion 2.2,
    /// design §2): the basis of carrier boarding.
    /// </summary>
    public sealed class CarrierCrossingTests
    {
        private const float Dt = 0.1f;

        private static TowLift TBar()
        {
            var plan = Solve(SyntheticTowTerrain.Slope(15f), TopFor(900f, 15f), TowLiftCatalogue.TBar);
            Assert.IsTrue(plan.IsValid, string.Join(", ", plan.Issues));
            return new LiftRegistry().Add(plan);
        }

        /// <summary>A new lift starts from standstill: 20 s brings it to its line speed.</summary>
        private static void WarmUp(System.Action step)
        {
            for (var i = 0; i < 200; i++)
            {
                step();
            }
        }

        [Test]
        public void ATBarAt3ms_With20mSpacing_PassesAbout9CarriersIn60s()
        {
            var lift = TBar();
            WarmUp(() => TowLiftSystem.Step(lift, Dt));
            Assert.AreEqual(3f, lift.State.Speed, 1e-4f, "up to its maximum");
            Assert.AreEqual(20.0, lift.CarrierSpacing, 1.0);
            var crossed = new List<int>();
            for (var i = 0; i < 600; i++)
            {
                TowLiftSystem.Step(lift, Dt);
                lift.CarriersCrossingLoad(crossed);
            }

            Assert.That(crossed.Count, Is.InRange(8, 10), "3 m/s × 60 s / 20 m");
            Assert.AreEqual(crossed.Count, new HashSet<int>(crossed).Count, "each carrier once");
            foreach (var c in crossed)
            {
                Assert.AreEqual(TowCableSide.Up, lift.CarrierSide(c));
            }
        }

        [Test]
        public void AStoppedTowLift_ReportsNoCarrier()
        {
            var lift = TBar();
            lift.Stop();
            for (var i = 0; i < 100; i++)
            {
                TowLiftSystem.Step(lift, Dt);
            }

            Assert.AreEqual(0f, lift.State.Speed);
            var crossed = new List<int>();
            for (var i = 0; i < 300; i++)
            {
                TowLiftSystem.Step(lift, Dt);
                lift.CarriersCrossingLoad(crossed);
                for (var c = 0; c < lift.CarrierCount; c++)
                {
                    Assert.IsFalse(lift.PassedUnloading(c));
                }
            }

            Assert.AreEqual(0, crossed.Count);
        }

        [Test]
        public void ATowCarrier_PassesUnloadingOncePerLoop()
        {
            var lift = TBar();
            WarmUp(() => TowLiftSystem.Step(lift, Dt));
            var passes = 0;
            var steps = (int)(lift.Path.Length / 3.0 / Dt);
            for (var i = 0; i < steps; i++)
            {
                TowLiftSystem.Step(lift, Dt);
                passes += lift.PassedUnloading(0) ? 1 : 0;
            }

            Assert.AreEqual(1, passes);
            Assert.AreEqual(2, lift.FreePlaces(0));
        }

        [Test]
        public void AQuad_PassesChairsAtItsInterval_AndAStoppedOneNone()
        {
            var lift = ChairLiftTestLines.Lift(ChairLiftCatalogue.QuadId, 1000f);
            WarmUp(() => ChairLiftSystem.Step(lift, Dt));
            var crossed = new List<int>();
            var seconds = 120;
            for (var i = 0; i < seconds * 10; i++)
            {
                ChairLiftSystem.Step(lift, Dt);
                lift.ChairsCrossingLoad(crossed);
            }

            var expected = lift.State.Speed * seconds / lift.ChairSpacing;
            Assert.AreEqual(expected, crossed.Count, 1.0, "speed × time / spacing");
            Assert.AreEqual(crossed.Count, new HashSet<int>(crossed).Count);
            Assert.AreEqual(4, lift.FreePlaces(crossed[0]));
            Assert.IsTrue(lift.SetRiders(crossed[crossed.Count - 1], 2), "a chair that just crossed is on the loaded stretch");

            lift.Stop();
            for (var i = 0; i < 200; i++)
            {
                ChairLiftSystem.Step(lift, Dt);
            }

            crossed.Clear();
            for (var i = 0; i < 300; i++)
            {
                ChairLiftSystem.Step(lift, Dt);
                lift.ChairsCrossingLoad(crossed);
            }

            Assert.AreEqual(0, crossed.Count, "a stopped lift reports none");
        }

        [Test]
        public void ADetachableChair_IsReportedOnceAsItPassesTheLoadLine()
        {
            var lift = new DetachableLift(1, DetachableTestLines.Path(DetachableLiftCatalogue.QuadId, 1000f));
            WarmUp(() => DetachableLiftSystem.Step(lift, Dt));
            var crossed = new List<int>();
            var loopSeconds = lift.Track.VirtualLength / lift.State.Speed;
            for (var i = 0; i < (int)(loopSeconds / Dt); i++)
            {
                DetachableLiftSystem.Step(lift, Dt);
                var before = crossed.Count;
                lift.ChairsCrossingLoad(crossed);
                for (var k = before; k < crossed.Count; k++)
                {
                    Assert.IsTrue(lift.IsLoadedStretch(lift.ChairX(crossed[k])), "just past the load line in the terminal");
                }
            }

            Assert.That(crossed.Count, Is.InRange(lift.ChairCount - 1, lift.ChairCount), "one loop passes every chair once");
            Assert.AreEqual(crossed.Count, new HashSet<int>(crossed).Count, "each chair once");
        }
    }
}
