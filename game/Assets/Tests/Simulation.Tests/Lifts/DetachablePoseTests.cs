using System.Linq;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Detachable;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>Bar and cover poses, covers, comfort and exposure (detachable task 3.3).</summary>
    public sealed class DetachablePoseTests
    {
        private const float Dt = 0.1f;

        private static DetachableLift Steady(string typeId = DetachableLiftCatalogue.QuadId)
        {
            var lift = new DetachableLift(1, DetachableTestLines.Path(typeId, 1000f));
            lift.State.Speed = 5f;
            return lift;
        }

        /// <summary>The chair nearest past the load line, stepped until it is in the loaded stretch.</summary>
        private static int AtLoadLine(DetachableLift lift)
        {
            var c = Enumerable.Range(0, lift.ChairCount).OrderBy(i => lift.Track.WrapU(lift.Track.LoadLineU - lift.ChairU(i))).First();
            while (!lift.IsLoadedStretch(lift.ChairX(c)))
            {
                DetachableLiftSystem.Step(lift, Dt);
            }

            return c;
        }

        /// <summary>Rides chair c to unloading, recording the x where the bar and cover change.</summary>
        private static (double BarDown, double BarUp, double CoverClosed, double CoverOpened) Ride(DetachableLift lift, int c)
        {
            double barDown = -1, barUp = -1, closed = -1, opened = -1;
            var bar = lift.IsBarDown(c);
            var cover = lift.CoverOf(c);
            while (lift.RidersOn(c) > 0)
            {
                DetachableLiftSystem.Step(lift, Dt);
                if (lift.RidersOn(c) == 0)
                {
                    break;
                }

                var x = lift.ChairX(c);
                if (lift.IsBarDown(c) != bar)
                {
                    bar = !bar;
                    if (bar)
                    {
                        barDown = x;
                    }
                    else
                    {
                        barUp = x;
                    }
                }

                var now = lift.CoverOf(c);
                if (now != cover)
                {
                    if (now == ChairCover.Closed)
                    {
                        closed = x;
                    }
                    else
                    {
                        opened = x;
                    }

                    cover = now;
                }
            }

            return (barDown, barUp, closed, opened);
        }

        [Test]
        public void EmptyChairs_HaveTheBarUpEverywhere()
        {
            var lift = Steady();
            for (var step = 0; step < 300; step++)
            {
                DetachableLiftSystem.Step(lift, Dt);
                Assert.IsFalse(Enumerable.Range(0, lift.ChairCount).Any(lift.IsBarDown));
            }
        }

        [Test]
        public void Riders_LowerTheBar10mAfterLoad_AndRaiseIt30mBeforeUnload_WithoutCovers()
        {
            var lift = Steady(DetachableLiftCatalogue.SixId);
            var c = AtLoadLine(lift);
            Assert.IsTrue(lift.SetRiders(c, 3));
            Assert.AreEqual(ChairCover.None, lift.CoverOf(c), "no covers fitted");
            var ride = Ride(lift, c);
            Assert.AreEqual(lift.Track.LoadLineX + 10, ride.BarDown, 0.6);
            Assert.AreEqual(lift.Track.UnloadX - 30, ride.BarUp, 0.6);
            Assert.AreEqual(-1, ride.CoverClosed, "never a cover pose");
            Assert.AreEqual(0, lift.RidersOn(c), "empty after the unloading point");
        }

        [Test]
        public void CoverCloses20mAfterLoad_AndOpens40mBeforeUnload_WhenWanted()
        {
            var lift = Steady();
            lift.SetCovers(true);
            var c = AtLoadLine(lift);
            Assert.AreEqual(ChairCover.Open, lift.CoverOf(c), "open at the load line");
            Assert.IsTrue(lift.SetRiders(c, 2));
            var ride = Ride(lift, c);
            Assert.AreEqual(lift.Track.LoadLineX + 20, ride.CoverClosed, 0.6);
            Assert.AreEqual(lift.Track.UnloadX - 40, ride.CoverOpened, 0.6);
            Assert.Greater(ride.CoverClosed, ride.BarDown, "after the bar is down");
            Assert.Less(ride.CoverOpened, ride.BarUp, "before the bar goes up");
        }

        [Test]
        public void CoverStaysOpen_WhenNotWanted()
        {
            var lift = Steady();
            lift.SetCovers(true);
            var c = AtLoadLine(lift);
            Assert.IsTrue(lift.SetRiders(c, 4, wantsCover: false));
            var ride = Ride(lift, c);
            Assert.AreEqual(-1, ride.CoverClosed, "open the whole way up");
        }

        [Test]
        public void EmptyCoveredChairs_CloseOnTheWayDown_AndOpenInTheBaseTerminal()
        {
            var lift = Steady();
            lift.SetCovers(true);
            for (var step = 0; step < 600; step++)
            {
                DetachableLiftSystem.Step(lift, Dt);
                for (var i = 0; i < lift.ChairCount; i++)
                {
                    var x = lift.ChairX(i);
                    var expected = x >= lift.Track.TopAttachX && x < lift.Track.BaseDetachX ? ChairCover.Closed : ChairCover.Open;
                    Assert.AreEqual(expected, lift.CoverOf(i), $"chair {i} at {x:0.0}");
                    if (lift.ChairSide(i) == CableSide.Up)
                    {
                        Assert.AreEqual(ChairCover.Open, lift.CoverOf(i), "empty chairs keep it open on the way up");
                    }
                }
            }

            Assert.AreEqual(lift.Loop.TopWheelEnd + 16, lift.Track.TopAttachX, 1e-9);
            Assert.AreEqual(lift.Loop.DownEnd - 16, lift.Track.BaseDetachX, 1e-9);
        }

        [Test]
        public void FittingCoversMidRide_KeepsRidersCoversOpenUntilUnload()
        {
            var lift = Steady(DetachableLiftCatalogue.EightId);
            var c = AtLoadLine(lift);
            Assert.IsTrue(lift.SetRiders(c, 5));
            for (var i = 0; i < 100; i++)
            {
                DetachableLiftSystem.Step(lift, Dt);
            }

            Assert.AreEqual(60f, lift.Comfort);
            lift.SetCovers(true);
            Assert.AreEqual(80f, lift.Comfort, "covers raise comfort");
            var ride = Ride(lift, c);
            Assert.AreEqual(-1, ride.CoverClosed, "the riders on board keep theirs open");
            lift.SetCovers(false);
            Assert.AreEqual(60f, lift.Comfort);
            Assert.IsTrue(Enumerable.Range(0, lift.ChairCount).All(i => lift.CoverOf(i) == ChairCover.None), "no chair shows a cover");
        }

        [Test]
        public void Exposure_Is0Point3_OnlyUnderAClosedCover()
        {
            var lift = Steady();
            var c = AtLoadLine(lift);
            Assert.IsTrue(lift.SetRiders(c, 2));
            for (var i = 0; i < 1000 && lift.RidersOn(c) > 0; i++)
            {
                DetachableLiftSystem.Step(lift, Dt);
                Assert.AreEqual(1f, lift.ExposureOf(c), "no covers: exposed everywhere");
            }

            lift.SetCovers(true);
            c = AtLoadLine(lift);
            Assert.IsTrue(lift.SetRiders(c, 2));
            var sawClosed = false;
            for (var i = 0; i < 3000 && lift.RidersOn(c) > 0; i++)
            {
                DetachableLiftSystem.Step(lift, Dt);
                var closed = lift.CoverOf(c) == ChairCover.Closed;
                sawClosed |= closed;
                Assert.AreEqual(closed ? 0.3f : 1f, lift.ExposureOf(c));
            }

            Assert.IsTrue(sawClosed);
        }

        [Test]
        public void Poses_CoverTheSixMeshes()
        {
            var lift = Steady();
            var c = AtLoadLine(lift);
            Assert.AreEqual(DetachableChairPose.BarUp, lift.PoseOf(c, lift.ChairX(c)));
            lift.SetRiders(c, 1);
            Assert.AreEqual(DetachableChairPose.BarDown, lift.PoseOf(c, lift.Track.LoadLineX + 15));
            lift.SetCovers(true);
            lift.SetRiders(c, 1);
            Assert.AreEqual(DetachableChairPose.BarUpCoverOpen, lift.PoseOf(c, lift.Track.LoadLineX + 1));
            Assert.AreEqual(DetachableChairPose.BarDownCoverOpen, lift.PoseOf(c, lift.Track.LoadLineX + 15));
            Assert.AreEqual(DetachableChairPose.BarDownCoverClosed, lift.PoseOf(c, lift.Track.LoadLineX + 25));
            Assert.AreEqual(DetachableChairPose.BarUpCoverClosed, lift.PoseOf(c, lift.Track.TopAttachX + 5));
        }
    }
}
