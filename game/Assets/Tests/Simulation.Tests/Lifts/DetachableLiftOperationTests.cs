using System.Linq;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The running detachable lift (detachable tasks 2.2 and 3.2).</summary>
    public sealed class DetachableLiftOperationTests
    {
        private const float Dt = 0.1f;

        private static DetachableLift Lift(string typeId = DetachableLiftCatalogue.QuadId, float length = 1000f) =>
            new DetachableLift(1, DetachableTestLines.Path(typeId, length));

        private static void Run(DetachableLift lift, float seconds)
        {
            for (var i = 0; i < (int)math.round(seconds / Dt); i++)
            {
                DetachableLiftSystem.Step(lift, Dt);
            }
        }

        // ---- 2.2 figures ----

        [TestCase(DetachableLiftCatalogue.QuadId, 6.0f, 2400f)]
        [TestCase(DetachableLiftCatalogue.SixId, 7.2f, 3000f)]
        [TestCase(DetachableLiftCatalogue.EightId, 8.0f, 3600f)]
        public void NominalIntervals_AndCapacities(string id, float interval, float capacity)
        {
            var type = DetachableLiftCatalogue.Get(id);
            Assert.AreEqual(interval, DetachableLiftFigures.IntervalSeconds(type.NominalSpacing, type.MaxSpeed), 1e-4f);
            Assert.AreEqual(capacity, DetachableLiftFigures.NominalCapacity(type), 0.5f);
        }

        [Test]
        public void SixAt3_Carries1800_AndKeeps36mOnTheCable()
        {
            var six = DetachableLiftCatalogue.Six;
            Assert.AreEqual(1800f, DetachableLiftFigures.Capacity(six, 3.0f, six.NominalSpacing), 0.5f);
            var lift = Lift(DetachableLiftCatalogue.SixId, 1500f);
            lift.SetTargetSpeed(3.0f);
            Run(lift, 20f);
            Assert.AreEqual(3.0f, lift.State.Speed, 1e-4f);
            var onCable = Enumerable.Range(0, lift.ChairCount).Where(i => !lift.Track.OnRail(lift.ChairX(i))).OrderBy(i => lift.ChairX(i)).ToArray();
            var gap = lift.ChairX(onCable[1]) - lift.ChairX(onCable[0]);
            Assert.AreEqual(lift.ChairSpacing, gap, 1e-3, "chairs on the cable stay one spacing apart");
            Assert.AreEqual(36.0, lift.ChairSpacing, 0.5);
            Assert.AreEqual(1800f, lift.Capacity, 25f, "built lift with its actual spacing");
        }

        [Test]
        public void RideTime_OfA1500mSix_Is305Point6s_At5_And611Point2s_At2Point5()
        {
            var lift = Lift(DetachableLiftCatalogue.SixId, 1500f);
            var side = lift.Loop.UpEnd;
            Assert.AreEqual(1500.0, side, 2.0, "plus the sag");
            Assert.AreEqual((side + 28.0) / 5.0, DetachableLineFigures.RideTime(lift.Track, 5.0f), 1e-3, "(L + 28) / v");
            Assert.AreEqual(305.6f, DetachableLineFigures.RideTime(lift.Track, 5.0f), 0.3f);
            Assert.AreEqual(611.2f, DetachableLineFigures.RideTime(lift.Track, 2.5f), 0.6f);

            // And measured: seat riders at the load line and time them to the unloading point.
            var steady = Lift(DetachableLiftCatalogue.SixId, 1500f);
            steady.State.Speed = 5.0f;
            var c = Enumerable.Range(0, steady.ChairCount).OrderBy(i => steady.Track.WrapU(steady.Track.LoadLineU - steady.ChairU(i))).First();
            var t = (float)(steady.Track.WrapU(steady.Track.LoadLineU - steady.ChairU(c)) / 5.0);
            Run(steady, (float)math.ceil(t * 10f) / 10f);
            Assert.IsTrue(steady.SetRiders(c, 3), "seated just past the load line");
            var seconds = 0f;
            while (steady.RidersOn(c) > 0 && seconds < 400f)
            {
                DetachableLiftSystem.Step(steady, Dt);
                seconds += Dt;
            }

            Assert.AreEqual(305.6f, seconds, 0.6f, "measured ride time");
        }

        [Test]
        public void Figures_AreRepeatable()
        {
            var lift = Lift(DetachableLiftCatalogue.EightId, 2000f);
            var a = lift.Figures;
            var b = lift.Figures;
            Assert.AreEqual(a, b);
            Assert.AreEqual(lift.ChairCount, a.Chairs);
            Assert.AreEqual(lift.Line.Towers.Count, a.Towers);
            Assert.IsFalse(a.HasCovers);
        }

        // ---- 3.2 running lift ----

        [Test]
        public void Quad1000_Has72Chairs_30mApartOnTheCable_6mInTheSlowZone()
        {
            var lift = Lift();
            Assert.AreEqual(72, lift.ChairCount);
            Assert.AreEqual(30.33, lift.ChairSpacing, 0.05);
            lift.State.Speed = 5f;
            for (var step = 0; step < 200; step++)
            {
                DetachableLiftSystem.Step(lift, Dt);
                // The top slow stretch: the last 4 m of the up side, the turnaround and the first 4 m down.
                var from = lift.Loop.UpEnd - DetachableTrack.SlowZone;
                var to = lift.Loop.TopWheelEnd + DetachableTrack.SlowZone;
                var inSlow = Enumerable.Range(0, lift.ChairCount).Where(i => lift.ChairX(i) >= from && lift.ChairX(i) < to).OrderBy(i => lift.ChairX(i)).ToArray();
                if (inSlow.Length >= 2)
                {
                    Assert.AreEqual(0.2 * lift.ChairSpacing, lift.ChairX(inSlow[1]) - lift.ChairX(inSlow[0]), 1e-3, "about 6 m apart in the slow zone");
                    return;
                }
            }

            Assert.Fail("no two chairs met in the slow zone");
        }

        [Test]
        public void ChairsPassTheLoadLine_AtEqualIntervals()
        {
            var lift = Lift(DetachableLiftCatalogue.EightId, 1200f);
            lift.State.Speed = 5f;
            var crossings = new System.Collections.Generic.List<double>();
            var time = 0.0;
            var previous = Enumerable.Range(0, lift.ChairCount).Select(i => lift.ChairX(i)).ToArray();
            while (crossings.Count < 8)
            {
                DetachableLiftSystem.Step(lift, Dt);
                time += Dt;
                for (var i = 0; i < lift.ChairCount; i++)
                {
                    var x = lift.ChairX(i);
                    if (previous[i] < lift.Track.LoadLineX && x >= lift.Track.LoadLineX)
                    {
                        // Linear in time within the step (the chair moves at a constant 1.0 m/s in the slow zone).
                        crossings.Add(time - Dt * (x - lift.Track.LoadLineX) / (x - previous[i]));
                    }

                    previous[i] = x;
                }
            }

            var expected = lift.ChairSpacing / 5.0;
            for (var k = 1; k < crossings.Count; k++)
            {
                Assert.AreEqual(expected, crossings[k] - crossings[k - 1], 1e-3, $"interval {k}");
            }
        }

        [Test]
        public void NoChairOvertakes_InTenMinutes_OfRandomSpeedChanges()
        {
            var lift = Lift(DetachableLiftCatalogue.SixId, 1300f);
            var random = new Random(7);
            for (var step = 0; step < 6000; step++)
            {
                if (step % 150 == 0)
                {
                    if (random.NextFloat() < 0.15f)
                    {
                        lift.Stop();
                    }
                    else
                    {
                        lift.Start();
                        lift.SetTargetSpeed(random.NextFloat(1f, 5f));
                    }
                }

                DetachableLiftSystem.Step(lift, Dt);
                if (step % 10 != 0)
                {
                    continue;
                }

                // Chairs keep their cyclic order: the forward gaps from each chair to the next go round the loop once.
                var total = 0.0;
                for (var i = 0; i < lift.ChairCount; i++)
                {
                    var gap = lift.Track.WrapX(lift.ChairX((i + 1) % lift.ChairCount) - lift.ChairX(i));
                    Assert.Greater(gap, 0.2 * lift.ChairSpacing - 1e-3, $"chairs {i} and {i + 1} at step {step}");
                    total += gap;
                }

                Assert.AreEqual(lift.Loop.Length, total, 1e-3, "one round of gaps");
            }
        }

        [Test]
        public void QuadWheels_Turn17Rpm_AtFullSpeed()
        {
            var lift = Lift();
            Run(lift, 15f);
            Assert.AreEqual(5f, lift.State.Speed, 1e-4f);
            Assert.AreEqual(17.05f, lift.WheelRpm, 0.02f);
            var before = lift.WheelAngleRadians;
            DetachableLiftSystem.Step(lift, Dt);
            var turned = lift.WheelAngleRadians - before;
            if (turned < 0)
            {
                turned += 2 * math.PI_DBL;
            }

            Assert.AreEqual(0.5 / 2.8, turned, 1e-6, "the cable travelled over the radius");
        }

        [Test]
        public void NewLift_RunsAtItsMaximum_AndTheSettingIsClamped()
        {
            var lift = Lift(DetachableLiftCatalogue.EightId);
            Assert.IsTrue(lift.State.Running);
            Assert.AreEqual(5f, lift.State.TargetSpeed);
            lift.SetTargetSpeed(7f);
            Assert.AreEqual(5f, lift.State.TargetSpeed);
            var quad = Lift();
            quad.SetTargetSpeed(0.5f);
            Assert.AreEqual(1f, quad.State.TargetSpeed);
        }

        [Test]
        public void StopFrom5_TakesAtLeast10s_StationChairsStopTogether_AndRestartFromWhereTheyStood()
        {
            var lift = Lift();
            Run(lift, 15f);
            Assert.AreEqual(5f, lift.State.Speed, 1e-4f);
            lift.Stop();
            var seconds = 0f;
            while (lift.State.Speed > 0f)
            {
                var stationMoving = Enumerable.Range(0, lift.ChairCount).Where(i => lift.Track.OnRail(lift.ChairX(i))).All(i => lift.ChairSpeed(i) > 0f);
                Assert.IsTrue(stationMoving, "station chairs move while the cable moves");
                DetachableLiftSystem.Step(lift, Dt);
                seconds += Dt;
            }

            Assert.GreaterOrEqual(seconds, 10f - 1e-3f);
            Assert.IsTrue(Enumerable.Range(0, lift.ChairCount).All(i => lift.ChairSpeed(i) == 0f), "every chair stops at the same moment");
            var stood = Enumerable.Range(0, lift.ChairCount).Select(i => lift.ChairX(i)).ToArray();
            Run(lift, 5f);
            CollectionAssert.AreEqual(stood, Enumerable.Range(0, lift.ChairCount).Select(i => lift.ChairX(i)).ToArray(), "they stay where they stopped");
            lift.Start();
            DetachableLiftSystem.Step(lift, Dt);
            Assert.AreEqual(0.05f, lift.State.Speed, 1e-5f, "speeds up smoothly");
            for (var i = 0; i < lift.ChairCount; i++)
            {
                Assert.Less(lift.Track.WrapX(lift.ChairX(i) - stood[i]), 0.01, "from where they stood");
            }
        }

        [Test]
        public void Riders_AreRefusedOnTheDownSide_AndClearedAtUnloading()
        {
            var lift = Lift();
            var down = Enumerable.Range(0, lift.ChairCount).First(i => lift.ChairSide(i) == CableSide.Down);
            Assert.IsFalse(lift.SetRiders(down, 2));
            Assert.AreEqual(0, lift.RidersOn(down));
            Assert.IsFalse(lift.SetRiders(0, 5), "more riders than seats");
            var up = Enumerable.Range(0, lift.ChairCount).First(i => lift.IsLoadedStretch(lift.ChairX(i)) && lift.ChairX(i) > 100);
            Assert.IsTrue(lift.SetRiders(up, 3));
            Run(lift, 400f);
            Assert.AreEqual(0, lift.RidersOn(up), "cleared at the unloading point");
        }

        [Test]
        public void SixtySeconds_At30And144Hz_GiveTheSameChairPositions()
        {
            var a = Lift();
            var b = Lift();
            RunFrames(a, 30);
            RunFrames(b, 144);
            for (var c = 0; c < a.ChairCount; c++)
            {
                Assert.Less(math.distance(a.Loop.Evaluate(a.ChairX(c)).Position, b.Loop.Evaluate(b.ChairX(c)).Position), 0.01f);
            }

            static void RunFrames(DetachableLift lift, int fps)
            {
                var clock = new FixedStepClock();
                for (var f = 0; f < 60 * fps; f++)
                {
                    var steps = clock.Advance(1.0 / fps);
                    for (var i = 0; i < steps; i++)
                    {
                        DetachableLiftSystem.Step(lift, clock.StepSeconds);
                    }

                    if (f == 20 * fps)
                    {
                        lift.SetTargetSpeed(3.3f);
                    }
                }
            }
        }

        [Test]
        public void Session_StepsDetachableLifts()
        {
            var field = ChairLiftTestLines.Flat();
            var session = GameSession.FromMap(field, new Mogul.Simulation.Terrain.Generation.MapCover());
            LiftHoursOperationTests.InsideLiftHours(session); // a new game starts at 08:00, before the lifts open
            var lift = session.Lifts.AddDetachableLift(DetachableCablePath.Build(DetachableTestLines.Line(DetachableLiftCatalogue.QuadId, 900f), field));
            session.Advance(5.0);
            Assert.Greater(lift.State.CableOffset, 0.0);
            Assert.AreSame(lift, session.Lifts.FindDetachableLift(lift.Id));
        }
    }
}
