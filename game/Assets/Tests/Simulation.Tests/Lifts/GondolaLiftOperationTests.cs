using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Gondola;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The running gondola (gondola tasks 2.2 and 2.3, specs/gondola-operation).</summary>
    public sealed class GondolaLiftOperationTests
    {
        private const float Dt = FixedStepClock.DefaultStepSeconds;

        private static void Run(GondolaLift lift, float seconds)
        {
            var steps = (int)math.round(seconds / Dt);
            for (var i = 0; i < steps; i++)
            {
                GondolaLiftSystem.Step(lift, Dt);
            }
        }

        private static void RunUpToSpeed(GondolaLift lift) => Run(lift, 14f);

        // ---- 2.2 running state ----

        [Test]
        public void LineWithAMidStation_PassesEveryTowerAndTheMidStation_OnBothSides()
        {
            var line = GondolaTestLines.Line(GondolaLiftCatalogue.Gondola8Id, 3800f, 14, 1700f);
            var field = GondolaTestLines.Slope(12f);
            var path = GondolaCablePath.Build(line, field);
            Assert.AreEqual(14, line.Towers.Count);
            Assert.AreEqual(3, line.StationCount);
            var frame = line.Frame;
            foreach (var up in new[] { true, false })
            {
                for (var i = 0; i < line.Towers.Count; i++)
                {
                    var tower = line.Towers[i];
                    var x = GondolaCablePath.ArcAt(path.Loop, frame, tower.DistanceAlong, up);
                    var p = path.Loop.Evaluate(x).Position;
                    Assert.AreEqual(path.TowerGround[i] + tower.Height, p.y, 0.05f, $"tower {i} {(up ? "up" : "down")}");
                    var local = frame.ToLocal(new float2(p.x, p.z));
                    Assert.AreEqual(up ? path.Radius : -path.Radius, local.x, 0.01f, "up cable on the right");
                }

                // Level through the mid-station hall at the station cable height.
                for (var d = -GondolaTrackLayout.MidHalfLength; d <= GondolaTrackLayout.MidHalfLength; d += 4f)
                {
                    var x = GondolaCablePath.ArcAt(path.Loop, frame, 1700f + d, up);
                    Assert.AreEqual(path.MidGroundAltitude + GondolaLiftCatalogue.StationCableHeight, path.Loop.Evaluate(x).Position.y, 0.02f, $"mid hall {d}");
                }
            }

            // Cabins on the line follow the cable: cabin positions are loop points.
            var lift = new GondolaLift(1, path);
            RunUpToSpeed(lift);
            Assert.AreEqual(4, lift.Track.Stations.Count, "base, mid up, top, mid down");
            Assert.Greater(lift.CabinCount, 100);
        }

        [Test]
        public void Gondola10_At6_WheelsTurn16Point4PerMinute()
        {
            var lift = GondolaTestLines.Lift(GondolaLiftCatalogue.Gondola10Id);
            RunUpToSpeed(lift);
            Assert.AreEqual(6f, lift.State.Speed, 1e-4f);
            Assert.AreEqual(16.4f, lift.WheelRpm, 0.05f);
        }

        [Test]
        public void StationSpeed_IsATwentieth_InEveryStation()
        {
            var lift = GondolaTestLines.Lift(GondolaLiftCatalogue.Gondola10Id, 3000f, 10, 1400f);
            var track = lift.Track;
            foreach (var (start, end) in track.Stations)
            {
                var mid = start < end ? (start + end) * 0.5 : track.WrapX(start + 2.0);
                Assert.AreEqual(0.3f, 6f * track.FactorAt(mid), 1e-4f);
                Assert.AreEqual(0.2f, 4f * track.FactorAt(mid), 1e-4f);
            }
        }

        [Test]
        public void CabinsPassTheBoardingPoint_Every12Seconds_AndNeverTouch()
        {
            var lift = GondolaTestLines.Lift(GondolaLiftCatalogue.Gondola10Id);
            RunUpToSpeed(lift);
            var board = lift.BoardU(0, true);
            var crossings = new List<double>();
            var t = 0.0;
            for (var i = 0; i < 600; i++)
            {
                var before = lift.State.CableOffset;
                GondolaLiftSystem.Step(lift, Dt);
                t += Dt;
                for (var c = 0; c < lift.CabinCount; c++)
                {
                    var ahead = CableDrive.Wrap(board - lift.Ring.PositionOf(c, before), lift.Track.VirtualLength);
                    if (ahead < 6.0 * Dt)
                    {
                        crossings.Add(t - Dt + ahead / 6.0);
                    }
                }
            }

            var interval = lift.CabinSpacing / 6.0;
            Assert.AreEqual(12.0, interval, 0.2, "72 m at 6 m/s");
            for (var i = 1; i < crossings.Count; i++)
            {
                Assert.AreEqual(interval, crossings[i] - crossings[i - 1], 1e-3);
            }

            // Never touch: neighbouring cabins are at least 3 m apart everywhere, also in the slow zones.
            for (var c = 0; c < lift.CabinCount; c++)
            {
                var a = lift.Loop.Evaluate(lift.CabinX(c)).Position;
                var b = lift.Loop.Evaluate(lift.CabinX((c + 1) % lift.CabinCount)).Position;
                Assert.Greater(math.distance(a, b), 3f, $"cabins {c} and {c + 1}");
            }
        }

        [Test]
        public void Doors_ClosedWhileSlowing_OpenInTheStation_ClosedBeforeSpeedingUp()
        {
            var lift = GondolaTestLines.Lift();
            var track = lift.Track;
            var (start, end) = track.Stations[0];
            Assert.AreEqual(GondolaDoorPose.Closed, lift.DoorsAt(start - 5.0), "slowing on the down side");
            Assert.AreEqual(GondolaDoorPose.Open, lift.DoorsAt(start + 2.0), "unloading zone");
            Assert.AreEqual(GondolaDoorPose.Open, lift.DoorsAt(1.0), "boarding zone");
            Assert.AreEqual(GondolaDoorPose.Closed, lift.DoorsAt(end + 1.0), "speeding up");
            Assert.AreEqual(GondolaDoorPose.Closed, lift.DoorsAt(500.0), "on the cable");
            // Open only where the cabin moves at station speed.
            for (var x = 0.0; x < lift.Loop.Length; x += 0.25)
            {
                if (lift.DoorsAt(x) == GondolaDoorPose.Open)
                {
                    Assert.AreEqual(lift.Type.StationSpeedFactor, track.FactorAt(x), 1e-5f, $"doors open at {x}");
                }
            }
        }

        [Test]
        public void Stopping_From6_TakesAtLeast12s_CabinsStay_AndSwingSettles()
        {
            var lift = GondolaTestLines.Lift(GondolaLiftCatalogue.Gondola8Id, 2000f, 7, float.NaN, GondolaTestLines.Slope(15f));
            RunUpToSpeed(lift);
            lift.Stop();
            var seconds = 0f;
            var maxSwing = 0f;
            while (lift.State.Speed > 0f)
            {
                GondolaLiftSystem.Step(lift, Dt);
                seconds += Dt;
                maxSwing = math.max(maxSwing, lift.SwingTheta);
            }

            Assert.GreaterOrEqual(seconds, 12f - 1e-3f);
            Assert.Greater(maxSwing, 0f, "cabins swing forward while slowing");
            Assert.LessOrEqual(maxSwing, math.radians(8f) + 1e-6f);
            var x = new double[lift.CabinCount];
            for (var c = 0; c < x.Length; c++)
            {
                x[c] = lift.CabinX(c);
            }

            Run(lift, 10f);
            Assert.Less(math.abs(lift.SwingTheta), math.radians(0.2f), "hangs still within 10 s");
            for (var c = 0; c < x.Length; c++)
            {
                Assert.AreEqual(x[c], lift.CabinX(c), 1e-9, "stopped cabins stay");
                if (lift.Track.OnRail(x[c]) && lift.Track.SwingWeight(x[c]) == 0f)
                {
                    Assert.AreEqual(0f, lift.SwingAt(x[c]), "no swing on the station rail");
                }
            }
        }

        [Test]
        public void NewGondola_RunsAtFullSpeed_WithTheFirstColour_RecolourAppliesAtOnce()
        {
            var lift = GondolaTestLines.Lift();
            Assert.IsTrue(lift.State.Running);
            Assert.AreEqual(6f, lift.State.TargetSpeed);
            Assert.AreEqual(0, lift.CabinColour);
            RunUpToSpeed(lift);
            Assert.IsTrue(lift.SetCabinColour(2));
            Assert.AreEqual(2, lift.CabinColour);
            Assert.IsTrue(lift.State.Running, "keeps running");
            Assert.IsFalse(lift.SetCabinColour(6));
            Assert.AreEqual(2, lift.CabinColour);
        }

        [Test]
        public void SixtySeconds_At30And144Fps_GiveTheSameCabinPositions()
        {
            var a = GondolaTestLines.Lift(mid: 1000f, towers: 6);
            var b = GondolaTestLines.Lift(mid: 1000f, towers: 6);
            RunFrames(a, 30);
            RunFrames(b, 144);
            for (var c = 0; c < a.CabinCount; c++)
            {
                Assert.Less(math.distance(a.Loop.Evaluate(a.CabinX(c)).Position, b.Loop.Evaluate(b.CabinX(c)).Position), 0.01f);
            }

            static void RunFrames(GondolaLift lift, int fps)
            {
                var clock = new FixedStepClock();
                for (var f = 0; f < 60 * fps; f++)
                {
                    var steps = clock.Advance(1.0 / fps);
                    for (var i = 0; i < steps; i++)
                    {
                        GondolaLiftSystem.Step(lift, clock.StepSeconds);
                    }

                    if (f == 20 * fps)
                    {
                        lift.SetTargetSpeed(4f);
                    }
                }
            }
        }

        [Test]
        public void RideTime_ThroughTheMidStation_IsShorterThanTheTwoSections_AndFiguresRepeat()
        {
            var lift = GondolaTestLines.Lift(GondolaLiftCatalogue.Gondola8Id, 3000f, 10, 1400f, GondolaTestLines.Slope(12f));
            var f = lift.Figures;
            Assert.Less(f.RideTime(0, 2), f.RideTime(0, 1) + f.RideTime(1, 2), "up");
            Assert.Less(f.RideTime(2, 0), f.RideTime(2, 1) + f.RideTime(1, 0), "down");
            Assert.Greater(f.RideTime(0, 2), 3000f / 6f, "slower than the cable alone");
            Assert.IsTrue(float.IsPositiveInfinity(f.RideTime(1, 1)));

            // Station time scales with the line speed.
            Assert.AreEqual(lift.RideTime(0, 2, 6f) * 2f, lift.RideTime(0, 2, 3f), 1e-2f);

            Assert.AreEqual(f, lift.Figures, "repeatable");
            Assert.AreEqual(2, f.Sections.Length);
            Assert.IsTrue(f.HasMidStation);
            Assert.AreEqual(10, f.Towers);
            Assert.AreEqual(lift.CabinCount, f.Cabins);
            Assert.AreEqual(2400f, f.Capacity, 60f);
            Assert.Greater(f.Rise, 0f);
        }

        // ---- 2.3 riders ----

        private static int CabinIn(GondolaLift lift, int station)
        {
            for (var c = 0; c < lift.CabinCount; c++)
            {
                if (lift.BoardingStationAt(lift.CabinX(c)) == station)
                {
                    return c;
                }
            }

            return -1;
        }

        /// <summary>Runs until some cabin is in <paramref name="station"/>'s boarding zone riding <paramref name="up"/>; returns it.</summary>
        private static int WaitForBoarding(GondolaLift lift, int station, bool up)
        {
            for (var i = 0; i < 2000; i++)
            {
                for (var c = 0; c < lift.CabinCount; c++)
                {
                    var x = lift.CabinX(c);
                    if (lift.BoardingStationAt(x) == station && lift.MovesUp(x) == up)
                    {
                        return c;
                    }
                }

                GondolaLiftSystem.Step(lift, Dt);
            }

            return -1;
        }

        [Test]
        public void RidingDown_FromTheTop_StaysThroughTheMidStation_AndGetsOffAtTheBase()
        {
            var lift = GondolaTestLines.Lift(GondolaLiftCatalogue.Gondola8Id, 2400f, 8, 1200f);
            var cabin = WaitForBoarding(lift, 2, false);
            Assert.GreaterOrEqual(cabin, 0);
            for (var v = 0; v < 4; v++)
            {
                Assert.IsTrue(lift.Board(cabin, 100 + v, 0), $"rider {v}");
            }

            var alighted = new List<GondolaAlighting>();
            var passedMid = false;
            for (var i = 0; i < 20000 && alighted.Count < 4; i++)
            {
                GondolaLiftSystem.Step(lift, Dt);
                lift.TakeAlighted(alighted);
                if (lift.BoardingStationAt(lift.CabinX(cabin)) == 1)
                {
                    passedMid = true;
                    Assert.AreEqual(4, lift.RidersOn(cabin), "nobody gets off at the mid-station");
                }
            }

            Assert.IsTrue(passedMid);
            Assert.AreEqual(4, alighted.Count);
            foreach (var a in alighted)
            {
                Assert.AreEqual(0, a.Station);
                Assert.IsFalse(a.Up);
            }

            Assert.AreEqual(0, lift.RidersOn(cabin));
        }

        [Test]
        public void TwoOfSix_GetOffAtTheMidStation_FourRideOnToTheTop()
        {
            var lift = GondolaTestLines.Lift(GondolaLiftCatalogue.Gondola8Id, 2400f, 8, 1200f);
            var cabin = WaitForBoarding(lift, 0, true);
            for (var v = 0; v < 6; v++)
            {
                Assert.IsTrue(lift.Board(cabin, v, v < 2 ? 1 : 2));
            }

            Assert.IsFalse(lift.Board(cabin, 9, 0), "the base is not ahead riding up");
            var alighted = new List<GondolaAlighting>();
            for (var i = 0; i < 20000 && alighted.Count < 6; i++)
            {
                GondolaLiftSystem.Step(lift, Dt);
                lift.TakeAlighted(alighted);
            }

            Assert.AreEqual(6, alighted.Count);
            Assert.AreEqual(1, alighted[0].Station);
            Assert.AreEqual(1, alighted[1].Station);
            for (var i = 2; i < 6; i++)
            {
                Assert.AreEqual(2, alighted[i].Station);
            }
        }

        [Test]
        public void NoMoreRidersThanSeats_AndNoBoardingOnTheCable()
        {
            var lift = GondolaTestLines.Lift(GondolaLiftCatalogue.Gondola10Id);
            var cabin = WaitForBoarding(lift, 0, true);
            for (var v = 0; v < 10; v++)
            {
                Assert.IsTrue(lift.Board(cabin, v, 1));
            }

            Assert.IsFalse(lift.Board(cabin, 10, 1), "full");
            Assert.AreEqual(10, lift.RidersOn(cabin));
            Assert.AreEqual(0, lift.FreePlaces(cabin));

            // A cabin out on the line takes nobody.
            for (var c = 0; c < lift.CabinCount; c++)
            {
                if (!lift.Track.OnRail(lift.CabinX(c)))
                {
                    Assert.IsFalse(lift.Board(c, 50, 1));
                    break;
                }
            }

            Assert.AreEqual(-1, CabinIn(lift, 7));
        }
    }
}
