using System;
using Mogul.Simulation.Lifts.CableCar;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Lifts.CableCarTestTerrain;

namespace Mogul.Tests.Lifts
{
    /// <summary>Two cabins shuttling on a cable car (cable car task 3.1, specs/cable-car-operation).</summary>
    public sealed class CableCarOperationTests
    {
        private const double Step = 1.0 / 30.0;

        /// <summary>A Cable car 100 on a 2,300 m valley line with one 40 m tower: a cabin path of about 2,450 m.</summary>
        public static CableCar Car(int id = 1, string type = CableCarCatalogue.CableCar100Id)
        {
            var f = ValleyProfile(2300f, 800f);
            var line = new CableCarLine(type, Base, TopAt(2300f), new[] { new CableCarTower(1150f, 40) });
            return new CableCar(id, CableCarPath.Build(line, (x, z) => f(z - Base.y)));
        }

        private static void Run(CableCar car, double seconds, double step = Step, Action each = null)
        {
            var n = (int)Math.Round(seconds / step);
            for (var i = 0; i < n; i++)
            {
                CableCarSystem.Step(car, step);
                each?.Invoke();
            }
        }

        [Test]
        public void NewCar_CabinsAtOppositeEnds_DoorsOpen()
        {
            var car = Car();
            Assert.AreEqual(0.0, car.CabinDistance(0));
            Assert.AreEqual(car.Length, car.CabinDistance(1));
            Assert.IsTrue(car.DoorsOpen);
            Assert.IsTrue(car.AtBaseWithDoorsOpen(0));
        }

        [Test]
        public void OneCycle_DwellTravelStopExactlyAtThePlatforms_ThenTheOtherWay()
        {
            var car = Car();
            var travel = new CableCarProfile(car.Length, 12.0).TravelTime;
            Run(car, 120.0 - Step);
            Assert.IsTrue(car.DoorsOpen, "dwelling with the doors open");
            Run(car, 2 * Step);
            Assert.IsFalse(car.DoorsOpen, "doors closed when moving");
            Assert.AreEqual(CableCarPhase.Travel, car.State.Phase);

            var passed = false;
            Run(car, travel - 4 * Step, Step, () =>
            {
                Assert.IsFalse(car.DoorsOpen);
                if (!passed && car.CabinDistance(0) >= car.Length * 0.5)
                {
                    passed = true;
                    Assert.AreEqual(car.Length * 0.5, car.CabinDistance(1), 1.0, "they pass halfway");
                    var a = car.CabinPosition(0);
                    var b = car.CabinPosition(1);
                    Assert.AreEqual(12f, math.distance(new float2(a.x, a.z), new float2(b.x, b.z)), 0.5f, "on their own tracks");
                }
            });
            Assert.IsTrue(passed);
            Run(car, 4 * Step);
            Assert.AreEqual(CableCarPhase.Dwell, car.State.Phase);
            Assert.AreEqual(car.Length, car.CabinDistance(0), 1e-9, "cabin A exactly at the top platform");
            Assert.AreEqual(0.0, car.CabinDistance(1), 1e-9, "cabin B exactly at the base platform");
            Assert.IsTrue(car.DoorsOpen);

            Run(car, 120.0 + 10.0);
            Assert.Less(car.CabinDistance(0), car.Length, "the next trip goes the other way");
            Assert.Greater(car.CabinDistance(1), 0.0);
        }

        [Test]
        public void TripTime_MatchesTheProfile_For2500m()
        {
            Assert.AreEqual(232.3, new CableCarProfile(2500.0, 12.0).TravelTime, 0.05);
            var car = Car();
            var travel = new CableCarProfile(car.Length, 12.0).TravelTime;
            var t = 0.0;
            Run(car, 120.0);
            while (car.State.Phase == CableCarPhase.Travel || t < 1.0)
            {
                CableCarSystem.Step(car, Step);
                t += Step;
                if (t > 1000.0) Assert.Fail("never arrived");
            }

            Assert.AreEqual(travel, t, 2 * Step);
        }

        [Test]
        public void Bullwheel_FollowsTheCabins_AndStandsInTheDwell()
        {
            var car = Car();
            Assert.AreEqual(0.0, car.BullwheelRate);
            Run(car, 120.0 + 60.0);
            Assert.AreEqual(12.0, car.Speed, 1e-6, "cruising");
            Assert.AreEqual(12.0 / 2.0, car.BullwheelRate, 1e-6, "the wheel matches 12 m/s on its 2 m radius");
            var before = car.BullwheelAngle;
            Run(car, 1.0);
            Assert.AreEqual(6.0, car.BullwheelAngle - before, 1e-3);
            Run(car, 400.0);
            if (car.State.Phase == CableCarPhase.Travel) Run(car, 30.0);
            Assert.AreEqual(CableCarPhase.Travel, car.State.Phase);
            Assert.Less(car.BullwheelRate, 0.0, "the other way on the next trip");
        }

        [Test]
        public void StoppedWhileCruising_HaltsWithin12s_AndFinishesTheTripOnRestart()
        {
            var car = Car();
            Run(car, 120.0 + 100.0);
            Assert.AreEqual(12.0, car.Speed, 1e-6);
            var at = car.CabinDistance(0);
            car.SetRunning(false);
            Run(car, 12.0);
            Assert.AreEqual(0.0, car.Speed, 1e-9, "standing within 12 s");
            Assert.AreEqual(at + 72.0, car.CabinDistance(0), 1.0, "slowed at 1.0 m/s²");
            var stood = car.CabinDistance(0);
            Run(car, 30.0);
            Assert.AreEqual(stood, car.CabinDistance(0), 1e-9, "stands where it stopped");
            Assert.AreEqual(CableCarPhase.Travel, car.State.Phase);
            Assert.IsFalse(car.DoorsOpen);

            car.SetRunning(true);
            var rest = new CableCarProfile(car.Length - stood, 12.0).TravelTime;
            Run(car, rest + 2 * Step);
            Assert.AreEqual(CableCarPhase.Dwell, car.State.Phase, "the trip finished");
            Assert.AreEqual(car.Length, car.CabinDistance(0), 1e-9);
        }

        [Test]
        public void StoppedInTheDwell_FinishesTheRemainingDwell()
        {
            var car = Car();
            Run(car, 50.0);
            car.SetRunning(false);
            Run(car, 300.0);
            Assert.AreEqual(CableCarPhase.Dwell, car.State.Phase);
            Assert.AreEqual(50.0, car.State.TimeInPhase, 1e-6);
            car.SetRunning(true);
            Run(car, 69.0);
            Assert.AreEqual(CableCarPhase.Dwell, car.State.Phase);
            Run(car, 2.0);
            Assert.AreEqual(CableCarPhase.Travel, car.State.Phase);
        }

        [Test]
        public void SpeedChange_TakesEffectFromTheNextTrip()
        {
            var car = Car();
            Run(car, 120.0 + 60.0);
            car.SetTargetSpeed(6f);
            Assert.AreEqual(6f, car.TargetSpeed);
            Run(car, 30.0);
            Assert.AreEqual(12.0, car.Speed, 1e-6, "the current trip finishes at 12 m/s");
            Run(car, 300.0);
            if (car.State.Phase == CableCarPhase.Dwell) Run(car, 130.0);
            Assert.AreEqual(6.0, car.Speed, 1e-6, "the next trip cruises at 6 m/s");
            Assert.AreEqual(CableCarProfile.Capacity(100, car.Length, 6.0), car.Capacity, 0.5);
            Assert.AreEqual(656.0, CableCarProfile.Capacity(100, 2500.0, 6.0), 1.0);
            car.SetTargetSpeed(1f);
            Assert.AreEqual(2f, car.TargetSpeed, "lowest 2.0 m/s");
        }

        [Test]
        public void Swing_AtMost5Degrees_SettlesWithin10sAfterArriving()
        {
            var car = Car();
            var travel = new CableCarProfile(car.Length, 12.0).TravelTime;
            var most = 0f;
            Run(car, 120.0 + travel + 0.5, Step, () => most = math.max(most, math.max(math.abs(car.Swing[0]), math.abs(car.Swing[1]))));
            Assert.LessOrEqual(math.degrees(most), 5f + 1e-3f);
            Assert.Greater(math.degrees(most), 1f, "it does swing");
            Assert.AreEqual(CableCarPhase.Dwell, car.State.Phase);
            Run(car, 10.0);
            Assert.Less(math.degrees(math.abs(car.Swing[0])), 0.1f, "still within 10 s");
            Assert.Less(math.degrees(math.abs(car.Swing[1])), 0.1f);
        }

        [Test]
        public void ThirtyAnd144Hz_GiveTheSamePositions()
        {
            var slow = Car();
            var fast = Car();
            Run(slow, 600.0, 1.0 / 30.0);
            Run(fast, 600.0, 1.0 / 144.0);
            for (var c = 0; c < 2; c++)
            {
                Assert.AreEqual(slow.CabinDistance(c), fast.CabinDistance(c), 0.01);
                Assert.Less(math.distance(slow.CabinPosition(c), fast.CabinPosition(c)), 0.01f);
            }
        }
    }
}
