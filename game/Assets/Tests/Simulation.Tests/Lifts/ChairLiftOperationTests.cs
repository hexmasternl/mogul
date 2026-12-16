using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The running chairlift (chair task 3.2): chairs, speed, stopping, riders and bar pose, repeatability.</summary>
    public sealed class ChairLiftOperationTests
    {
        private const float Step = FixedStepClock.DefaultStepSeconds;

        private static void Run(ChairLift lift, float seconds)
        {
            var steps = (int)math.round(seconds / Step);
            for (var i = 0; i < steps; i++)
            {
                ChairLiftSystem.Step(lift, Step);
            }
        }

        private static ChairLift Quad1000() => ChairLiftTestLines.Lift(ChairLiftCatalogue.QuadId, 1000f);

        [Test]
        public void Quad1000m_Has78Chairs_About25_8mApart()
        {
            var lift = Quad1000();
            Assert.AreEqual(78, lift.ChairCount);
            Assert.AreEqual(25.8, lift.ChairSpacing, 0.1);
            Assert.AreEqual(lift.Loop.Length / 78, lift.ChairSpacing, 1e-9);
        }

        [Test]
        public void ChairsPassTheLoadLine_AtLineSpeed_WithFixedSpacing()
        {
            var lift = ChairLiftTestLines.Lift(ChairLiftCatalogue.TripleId, 800f);
            Run(lift, 10f); // up to 3.2 m/s
            Assert.AreEqual(3.2f, lift.State.Speed, 1e-4f);
            for (var n = 0; n < 50; n++)
            {
                var before = lift.ChairArcLength(0);
                var gap = lift.Loop.Ahead(lift.ChairArcLength(1), lift.ChairArcLength(2));
                ChairLiftSystem.Step(lift, Step);
                Assert.AreEqual(3.2 * Step, lift.Loop.Ahead(before, lift.ChairArcLength(0)), 1e-6, "every chair moves at line speed, also through the station");
                Assert.AreEqual(gap, lift.Loop.Ahead(lift.ChairArcLength(1), lift.ChairArcLength(2)), 1e-6, "spacing unchanged");
            }
        }

        [Test]
        public void AChair_GoesRoundTheTopWheel_OntoTheDownSide()
        {
            var lift = ChairLiftTestLines.Lift(ChairLiftCatalogue.DoubleId, 400f);
            var chair = 0;
            var seen = new System.Collections.Generic.List<CableSide>();
            for (var i = 0; i < 4000; i++)
            {
                var side = lift.ChairSide(chair);
                if (seen.Count == 0 || seen[seen.Count - 1] != side)
                {
                    seen.Add(side);
                }

                ChairLiftSystem.Step(lift, Step);
            }

            CollectionAssert.IsSubsetOf(new[] { CableSide.Up, CableSide.TopWheel, CableSide.Down }, seen);
            var up = seen.IndexOf(CableSide.Up);
            Assert.AreEqual(CableSide.TopWheel, seen[up + 1]);
            Assert.AreEqual(CableSide.Down, seen[up + 2]);
        }

        [Test]
        public void NewLift_StartsAtItsMaximum_AndTheSettingIsClamped()
        {
            var lift = Quad1000();
            Assert.IsTrue(lift.State.Running);
            Assert.AreEqual(3.2f, lift.State.TargetSpeed);
            lift.SetTargetSpeed(5.0f);
            Assert.AreEqual(3.2f, lift.State.TargetSpeed);
            lift.SetTargetSpeed(2.0f);
            Assert.AreEqual(1125f, lift.Capacity, 25f, "capacity follows the speed at the actual spacing");
        }

        [Test]
        public void Stop_TakesAtLeast6_4s_ChairsStayPut_AndRestartRampsFromThere()
        {
            var lift = ChairLiftTestLines.Lift(ChairLiftCatalogue.DoubleId, 600f);
            Run(lift, 20f);
            Assert.AreEqual(3.2f, lift.State.Speed, 1e-4f);
            lift.Stop();
            var t = 0f;
            while (lift.State.Speed > 0f)
            {
                ChairLiftSystem.Step(lift, Step);
                t += Step;
            }

            Assert.GreaterOrEqual(t, 6.4f - 1e-3f);
            var stoppedAt = lift.State.CableOffset;
            Run(lift, 30f);
            Assert.AreEqual(stoppedAt, lift.State.CableOffset, "chairs stay where they stopped");

            lift.Start();
            ChairLiftSystem.Step(lift, Step);
            Assert.AreEqual(0.05f, lift.State.Speed, 1e-5f, "ramps up smoothly");
            Assert.Less(lift.Loop.Ahead(stoppedAt, lift.State.CableOffset), 0.01, "from where the chairs stood");
        }

        [Test]
        public void EmptyChairs_KeepTheBarUp_Everywhere()
        {
            var lift = Quad1000();
            for (var i = 0; i < 3000; i++)
            {
                for (var c = 0; c < lift.ChairCount; c++)
                {
                    Assert.IsFalse(lift.IsBarDown(c));
                }

                ChairLiftSystem.Step(lift, Step * 10f);
            }
        }

        [Test]
        public void TwoRiders_BarDownFromLoadPlus10_ToUnloadMinus30_ThenEmpty()
        {
            var lift = Quad1000();
            // Wait for a chair just past the load line.
            int chair;
            while (true)
            {
                ChairLiftSystem.Step(lift, Step);
                chair = FirstBetween(lift, lift.Path.LoadLine, lift.Path.LoadLine + 0.5);
                if (chair >= 0)
                {
                    break;
                }
            }

            Assert.IsTrue(lift.SetRiders(chair, 2));
            Assert.IsFalse(lift.SetRiders(chair, 5), "more riders than seats");
            var wentDown = -1.0;
            var wentUp = -1.0;
            var previous = false;
            while (lift.RidersOn(chair) > 0)
            {
                var s = lift.ChairArcLength(chair);
                var down = lift.IsBarDown(chair);
                if (down && !previous)
                {
                    wentDown = s;
                }

                if (!down && previous)
                {
                    wentUp = s;
                }

                previous = down;
                ChairLiftSystem.Step(lift, Step);
            }

            Assert.AreEqual(lift.Path.LoadLine + 10.0, wentDown, 0.33);
            Assert.AreEqual(lift.Path.UnloadPoint - 30.0, wentUp, 0.33);
            Assert.AreEqual(lift.Path.UnloadPoint, lift.ChairArcLength(chair), 0.33, "emptied at the unloading point");
            Assert.AreEqual(0, lift.RidersOn(chair));
        }

        [Test]
        public void SetRiders_IsRefusedOnTheDownSide()
        {
            var lift = Quad1000();
            var down = -1;
            for (var c = 0; c < lift.ChairCount && down < 0; c++)
            {
                if (lift.ChairSide(c) == CableSide.Down)
                {
                    down = c;
                }
            }

            Assert.IsFalse(lift.SetRiders(down, 1));
            Assert.AreEqual(0, lift.RidersOn(down));
            Assert.IsTrue(lift.SetRiders(down, 0));
        }

        [Test]
        public void SixtySeconds_At30And144Hz_GiveTheSameChairPositions()
        {
            var a = Quad1000();
            var b = Quad1000();
            RunFrames(a, 30);
            RunFrames(b, 144);
            for (var c = 0; c < a.ChairCount; c++)
            {
                Assert.Less(math.distance(a.Loop.Evaluate(a.ChairArcLength(c)).Position, b.Loop.Evaluate(b.ChairArcLength(c)).Position), 0.01f);
            }

            static void RunFrames(ChairLift lift, int fps)
            {
                var clock = new FixedStepClock();
                for (var f = 0; f < 60 * fps; f++)
                {
                    var steps = clock.Advance(1.0 / fps);
                    for (var i = 0; i < steps; i++)
                    {
                        ChairLiftSystem.Step(lift, clock.StepSeconds);
                    }

                    if (f == 20 * fps)
                    {
                        lift.SetTargetSpeed(2.1f);
                    }
                }
            }
        }

        [Test]
        public void Session_StepsChairLifts()
        {
            var field = ChairLiftTestLines.Flat();
            var session = GameSession.FromMap(field, new Mogul.Simulation.Terrain.Generation.MapCover());
            LiftHoursOperationTests.InsideLiftHours(session); // a new game starts at 08:00, before the lifts open
            var lift = session.Lifts.AddChairLift(ChairCablePath.Build(ChairLiftTestLines.Line(ChairLiftCatalogue.DoubleId, 500f), field));
            session.Advance(5.0);
            Assert.Greater(lift.State.CableOffset, 0.0);
            Assert.AreSame(lift, session.Lifts.FindChairLift(lift.Id));
        }

        private static int FirstBetween(ChairLift lift, double from, double to)
        {
            for (var c = 0; c < lift.ChairCount; c++)
            {
                var s = lift.ChairArcLength(c);
                if (s >= from && s < to)
                {
                    return c;
                }
            }

            return -1;
        }
    }
}
