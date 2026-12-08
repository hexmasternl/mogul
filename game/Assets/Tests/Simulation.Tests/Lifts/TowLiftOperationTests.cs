using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Lifts
{
    /// <summary>A running tow lift: carriers, speed, stopping, riders, wheels and frame-rate independence (task 3.2).</summary>
    public sealed class TowLiftOperationTests
    {
        private const float Step = FixedStepClock.DefaultStepSeconds;

        private static TowLift Build(float length = 300f, TowLiftType? type = null)
        {
            var plan = Solve(SyntheticTowTerrain.Slope(15f), TopFor(length, 15f), type);
            Assert.IsTrue(plan.IsValid, string.Join(", ", plan.Issues));
            return new LiftRegistry().Add(plan);
        }

        private static void Run(TowLift lift, float seconds)
        {
            var steps = (int)math.round(seconds / Step);
            for (var i = 0; i < steps; i++)
            {
                TowLiftSystem.Step(lift, Step);
            }
        }

        [Test]
        public void Button300m_Has43CarriersAbout14_1mApart()
        {
            var lift = Build();
            Assert.AreEqual(43, lift.CarrierCount);
            Assert.AreEqual(14.1, lift.CarrierSpacing, 0.1);
            Assert.AreEqual(lift.Path.Length, lift.CarrierCount * lift.CarrierSpacing, 1e-6);
        }

        [Test]
        public void Spacing_NeverBelowNominal_AndLessThan15PercentAbove()
        {
            foreach (var type in TowLiftCatalogue.All)
            {
                for (var length = type.MinLength; length <= type.MaxLength; length += 50f)
                {
                    var plan = Solve(SyntheticTowTerrain.Slope(15f), TopFor(length, 15f), type);
                    Assert.IsTrue(plan.IsValid, $"{type.Id} {length} m: {string.Join(", ", plan.Issues)}");
                    var lift = new TowLift(1, plan);
                    Assert.GreaterOrEqual(lift.CarrierSpacing, type.NominalSpacing, $"{type.Id} {length} m");
                    Assert.Less(lift.CarrierSpacing, type.NominalSpacing * 1.15, $"{type.Id} {length} m");
                }
            }
        }

        [Test]
        public void NewLift_RunsAtItsMaximum_AndSpeedIsClamped()
        {
            var lift = Build();
            Assert.IsTrue(lift.State.Running);
            Assert.AreEqual(2.5f, lift.State.TargetSpeed);
            lift.SetTargetSpeed(3.0f);
            Assert.AreEqual(2.5f, lift.State.TargetSpeed, "above the maximum");
            lift.SetTargetSpeed(0.1f);
            Assert.AreEqual(0.5f, lift.State.TargetSpeed, "below the minimum");
            lift.SetTargetSpeed(1.5f);
            Assert.AreEqual(3600f * 1.5f / (float)lift.CarrierSpacing, lift.Capacity, 0.5f, "capacity follows the speed (one rider per button)");
        }

        [Test]
        public void StopFrom3ms_TakesAtLeast6s_AndCarriersStayWhereTheyStopped()
        {
            var lift = Build(900f, TowLiftCatalogue.TBar);
            Run(lift, 10f);
            Assert.AreEqual(3.0f, lift.State.Speed, 1e-4f, "up to speed after 6 s");
            lift.Stop();
            var seconds = 0f;
            while (lift.State.Speed > 0f)
            {
                TowLiftSystem.Step(lift, Step);
                seconds += Step;
            }

            Assert.GreaterOrEqual(seconds, 6f - 1e-3f);
            var stoppedAt = lift.State.CableOffset;
            Run(lift, 5f);
            Assert.AreEqual(stoppedAt, lift.State.CableOffset, "a stopped lift does not move");
        }

        [Test]
        public void Restart_ContinuesFromTheStoppedOffset_Smoothly()
        {
            var lift = Build();
            Run(lift, 8f);
            lift.Stop();
            Run(lift, 8f);
            var stoppedAt = lift.State.CableOffset;
            lift.Start();
            TowLiftSystem.Step(lift, Step);
            Assert.AreEqual(MaxStepMove(), lift.Path.Wrap(lift.State.CableOffset - stoppedAt), 1e-6, "first step moves at 0.05 m/s");
            Run(lift, 6f);
            Assert.AreEqual(2.5f, lift.State.Speed, 1e-4f);

            static double MaxStepMove() => TowLiftSystem.MaxAcceleration * Step * Step;
        }

        [Test]
        public void RiddenFlag_HoldsOnTheUpSide_AndClearsAtTheTopWheel()
        {
            var lift = Build();
            var carrier = -1;
            for (var i = 0; i < lift.CarrierCount; i++)
            {
                var s = lift.CarrierArcLength(i);
                if (s < 20.0)
                {
                    carrier = i;
                    break;
                }
            }

            Assert.GreaterOrEqual(carrier, 0, "a carrier near the base");
            Assert.IsTrue(lift.SetRidden(carrier, true));
            Assert.IsFalse(lift.SetRidden(FirstOnSide(lift, TowCableSide.Down), true), "only up-side carriers can be ridden");

            while (lift.CarrierSide(carrier) == TowCableSide.Up)
            {
                Assert.IsTrue(lift.IsRidden(carrier), $"still ridden at {lift.CarrierArcLength(carrier):0} m");
                TowLiftSystem.Step(lift, Step);
            }

            Assert.IsFalse(lift.IsRidden(carrier), "empty once it reached the top wheel");
            for (var i = 0; i < lift.CarrierCount; i++)
            {
                Assert.IsFalse(lift.IsRidden(i));
            }
        }

        [Test]
        public void ACarrierWithARider_IsRiddenUpTheUpSide_AndEmptyAfterTheUnloadingPoint()
        {
            var lift = Build(600f, TowLiftCatalogue.TBar);
            var carrier = FirstOnSide(lift, TowCableSide.Up);
            Assert.IsTrue(lift.SetRiders(carrier, 2));
            Assert.IsFalse(lift.SetRiders(carrier, 3), "a T-bar holds two");
            Assert.IsFalse(lift.SetRiders(FirstOnSide(lift, TowCableSide.Down), 1), "riders only on the up side");
            Assert.IsTrue(lift.SetRiders(FirstOnSide(lift, TowCableSide.Down), 0), "0 is always accepted");
            var unloaded = false;
            while (lift.CarrierSide(carrier) == TowCableSide.Up)
            {
                Assert.IsTrue(lift.IsRidden(carrier), $"ridden at {lift.CarrierArcLength(carrier):0} m");
                Assert.AreEqual(2, lift.RidersOn(carrier));
                TowLiftSystem.Step(lift, Step);
                unloaded |= lift.PassedUnloading(carrier);
            }

            Assert.IsTrue(unloaded, "it passed the unloading point");
            Assert.AreEqual(0, lift.RidersOn(carrier), "the riders got off");
            Assert.IsFalse(lift.IsRidden(carrier), "empty pose after the unloading point");
        }

        [Test]
        public void NewLift_AllCarriersEmpty()
        {
            var lift = Build();
            Run(lift, 30f);
            for (var i = 0; i < lift.CarrierCount; i++)
            {
                Assert.IsFalse(lift.IsRidden(i));
            }
        }

        [Test]
        public void Wheels_Turn19_1RpmAt2_5ms()
        {
            var lift = Build();
            Run(lift, 10f);
            Assert.AreEqual(2.5f, lift.State.Speed, 1e-4f);
            Assert.AreEqual(19.1f, lift.WheelRpm, 0.05f);

            var before = lift.WheelAngleRadians;
            Run(lift, 6f);
            var turned = (lift.WheelAngleRadians - before + 4 * math.PI_DBL) % (2 * math.PI_DBL);
            var expected = 2.5 * 6.0 / 1.25 % (2 * math.PI_DBL);
            Assert.AreEqual(expected, turned, 1e-3);
        }

        [Test]
        public void SixtySeconds_At30And144Hz_GiveTheSameCarrierPositions()
        {
            var a = Build();
            var b = Build();
            RunFrames(a, 30);
            RunFrames(b, 144);
            for (var i = 0; i < a.CarrierCount; i++)
            {
                var pa = a.Path.Evaluate(a.CarrierArcLength(i)).Position;
                var pb = b.Path.Evaluate(b.CarrierArcLength(i)).Position;
                Assert.Less(math.distance(pa, pb), 0.01f, $"carrier {i}");
            }

            static void RunFrames(TowLift lift, int hz)
            {
                var clock = new FixedStepClock();
                var frames = 60 * hz;
                for (var f = 0; f < frames; f++)
                {
                    var steps = clock.Advance(1.0 / hz);
                    for (var s = 0; s < steps; s++)
                    {
                        TowLiftSystem.Step(lift, clock.StepSeconds);
                    }
                }

                Assert.AreEqual(600, clock.Steps, $"{hz} Hz");
            }
        }

        private static int FirstOnSide(TowLift lift, TowCableSide side)
        {
            for (var i = 0; i < lift.CarrierCount; i++)
            {
                if (lift.CarrierSide(i) == side)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
