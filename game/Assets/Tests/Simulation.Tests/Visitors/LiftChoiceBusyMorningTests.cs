using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// Twin lifts share the load (game-play-visitor-lift-choice-queues 3.1, visitor-movement "Twin lifts share the
    /// load"): two identical 600 p/h tow lifts whose entrances stand 20 m apart and lead to one top zone with a blue run
    /// back down, one lift pass office beside lift A, and 400 hotel guests who need a pass. Before the fix nearly every
    /// guest came out of the office onto lift A's base and joined its queue.
    /// </summary>
    public sealed class LiftChoiceBusyMorningTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        /// <summary>Game seconds per simulation step: 0.2 motion seconds at the 15× daytime clock.</summary>
        private const long StepGameSeconds = 3;

        private sealed class Morning
        {
            public int PeakA;
            public int PeakB;
            public int RodeA;
            public int RodeB;
            public readonly List<string> Boardings = new List<string>();
        }

        private static (VisitorSystem, FixedVisitorWorld) World()
        {
            var lifts = new[]
            {
                new NetworkLift(1, "Lift A", new float2(1000f, 290f), new float2(1000f, 908f), 600f, 3f),
                new NetworkLift(2, "Lift B", new float2(1020f, 290f), new float2(1020f, 908f), 600f, 3f),
            };
            var slopes = new FakeSlopes().Zone(1, 1010f, 908f, 200f).Zone(2, 1010f, 330f, 140f).Slope(1, PisteColour.Blue, 1, 2);
            var network = ResortNetworkBuilder.Build(lifts, slopes, new[] { VisitorTestWorld.Hotel(1, 1000f, 200f) }, VisitorTestWorld.InValley);
            Assert.IsTrue(network.LiftAllowed(1, VisitorSkill.Intermediate) && network.LiftAllowed(2, VisitorSkill.Intermediate));
            var (system, world) = VisitorSim.HotelWorld(600, network);
            world.SellsPassesAtSalesPoints = true;
            world.AmenityList.Add(PassSalesTests.Office(1, new float2(990f, 285f), 240)); // beside lift A's entrance
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            return (system, world);
        }

        /// <summary>
        /// Runs the night and the morning to 12:00 in fixed steps of <see cref="StepGameSeconds"/>, grouped in frames of
        /// <paramref name="stepsPerFrame"/> steps as a game speed does (the session makes more fixed steps per frame at a
        /// faster speed; the simulation never sees the frame). Boardings are recorded as they happen.
        /// </summary>
        private static Morning Run(int stepsPerFrame)
        {
            var (system, world) = World();
            var start = VisitorSystem.At(Day - 1, 19.0);
            for (var i = 0; i < 100; i++)
            {
                system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 3, start);
            }

            foreach (var v in system.Registry.All)
            {
                v.Skill = VisitorSkill.Intermediate;
            }

            var seen = new Morning();
            var boarding = -1;
            system.LiftBoarded += id => boarding = id;
            system.LiftRide += lift =>
            {
                seen.Boardings.Add(boarding + ">" + lift);
                if (lift == 1)
                {
                    seen.RodeA++;
                }
                else
                {
                    seen.RodeB++;
                }
            };

            // The night in long steps, the same in both runs; nobody is out.
            var t = start;
            var seven = VisitorSystem.At(Day, 7.0);
            for (; t < seven; t += 600)
            {
                system.Step(world, t, t + 600);
            }

            var noon = VisitorSystem.At(Day, 12.0);
            while (t < noon)
            {
                for (var s = 0; s < stepsPerFrame && t < noon; s++)
                {
                    system.Step(world, t, t + StepGameSeconds);
                    t += StepGameSeconds;
                }
            }

            seen.PeakA = system.QueueStats.PeakOf(1);
            seen.PeakB = system.QueueStats.PeakOf(2);
            return seen;
        }

        [Test]
        public void ABusyMorning_WithTwinTowLifts_GivesPeakWaitsWithinThreeMinutes()
        {
            var play = Run(1);
            TestContext.WriteLine($"peak A {play.PeakA} min, peak B {play.PeakB} min; rode A {play.RodeA}, B {play.RodeB}");
            Assert.Greater(play.RodeA, 0, "lift A carried visitors");
            Assert.Greater(play.RodeB, 0, "lift B carried visitors");
            Assert.Greater(System.Math.Max(play.PeakA, play.PeakB), 3, "the morning is busy: queues built up");
            Assert.LessOrEqual(System.Math.Abs(play.PeakA - play.PeakB), 3, "the two lifts' peak waits today are within 3 min");
        }

        [Test]
        public void ABusyMorning_GivesTheSameLiftForEveryBoarding_AtPlayAndFastestSpeed()
        {
            var play = Run(1);
            var fastest = Run(20); // 20× Play: twenty fixed steps a frame
            Assert.Greater(play.Boardings.Count, 0);
            CollectionAssert.AreEqual(play.Boardings, fastest.Boardings, "every visitor boards the same lifts in the same order");
            Assert.AreEqual(play.PeakA, fastest.PeakA);
            Assert.AreEqual(play.PeakB, fastest.PeakB);
        }
    }
}
