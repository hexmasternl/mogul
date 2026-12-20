using System.Collections.Generic;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Rescue
{
    /// <summary>visitor-injuries "Injury roll per slope run" and "Typical resort rate" (game-play-ski-patrol-rescue task 1.2).</summary>
    public sealed class InjuryRollTests
    {
        internal static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        internal static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        /// <summary>One lift (id 1) from zone 2 up to zone 1, with a green, a blue and a red slope (ids 1–3) back down.</summary>
        internal static ResortNetwork ThreeColourLoop() =>
            ResortNetworkBuilder.Build(new[] { VisitorTestWorld.Lift(1, 1000f, 300f, 900f) },
                VisitorTestWorld.LoopZones().Slope(1, PisteColour.Green, 1, 2).Slope(2, PisteColour.Blue, 1, 2).Slope(3, PisteColour.Red, 1, 2),
                new[] { VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y), VisitorTestWorld.Lot(1, VisitorSim.LotAt.x, VisitorSim.LotAt.y) },
                VisitorTestWorld.InValley);

        internal static (VisitorSystem, FixedVisitorWorld) World(ResortNetwork network = null)
        {
            var (system, world) = VisitorSim.HotelWorld(5000, network ?? ThreeColourLoop());
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            return (system, world);
        }

        /// <summary>A group of <paramref name="size"/> put down at the lift base at <paramref name="now"/>.</summary>
        internal static List<Visitor> Group(VisitorSystem system, FixedVisitorWorld world, int size, long now, VisitorSkill? skill = null, int nights = 3)
        {
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], size, nights, now);
            var list = new List<Visitor>();
            foreach (var id in g.Members)
            {
                var v = system.Registry.Find(id);
                if (skill.HasValue)
                {
                    v.Skill = skill.Value;
                }

                system.DropAt(world, v.Id, world.Network.LiftBase(1), now);
                list.Add(v);
            }

            return list;
        }

        [Test]
        public void ThreeRuns_MakeThreeRolls()
        {
            var (system, world) = World();
            system.InjuryTuning.Scale = 0.0;
            var v = Group(system, world, 1, At(10.0), VisitorSkill.Intermediate)[0];
            var runs = 0;
            system.SlopeRunFinished += _ => runs++;
            var t = At(10.0);
            while (runs < 3 && t < At(15.0))
            {
                system.Step(world, t, t + 6);
                t += 6;
            }

            Assert.AreEqual(3, runs);
            Assert.AreEqual(3, system.InjuryRolls, "one roll at the start of each run");
            Assert.AreEqual(InjurySeverity.None, v.Injury);
        }

        private static List<string> InjuriesOfADay(int stepsPerCall)
        {
            var (system, world) = World();
            system.InjuryTuning.Scale = 40.0; // many injuries in one day
            var seen = new List<string>();
            system.InjuryHappened += (v, severity, slope) => seen.Add(v.Id + ":" + severity + ":" + slope + ":" + v.InjuryAt.ToString("F3") + ":" + v.Along.ToString("F3"));
            for (var i = 0; i < 20; i++)
            {
                Group(system, world, 3, At(9.0));
            }

            // Fastest speed runs more fixed steps per frame; the steps themselves stay the same 6 game seconds.
            var t = At(9.0);
            while (t < At(16.0))
            {
                for (var k = 0; k < stepsPerCall; k++)
                {
                    system.Step(world, t, t + 6);
                    t += 6;
                }
            }

            return seen;
        }

        [Test]
        public void SameCommands_AtNormalAndFastestSpeed_InjureTheSameVisitorsAtTheSamePlaces()
        {
            var normal = InjuriesOfADay(1);
            var fastest = InjuriesOfADay(16);
            Assert.IsNotEmpty(normal, "injuries happened");
            CollectionAssert.AreEqual(normal, fastest);
        }

        /// <summary>
        /// 20,000 skier days on a green, blue and red loop with the generator's mix of skills (task 1.2's calibration):
        /// 40 fresh guests a day for 500 days (few enough that the one lift does not queue them all day). Measured: see the task notes.
        /// </summary>
        [Test]
        [Category("Balance")]
        public void TwentyThousandSkierDays_GiveOneToThreeInjuriesPerThousand()
        {
            var (system, world) = World();
            var injuries = 0;
            system.InjuryHappened += (_, _, _) => injuries++;
            var skierDays = 0;
            for (var d = 0; d < 500; d++)
            {
                var day = Day + d;
                var skiers = new HashSet<int>();
                for (var g = 0; g < 10; g++)
                {
                    Group(system, world, 4, At(9.0, day), null, 1);
                }

                for (var t = At(9.0, day); t < At(16.5, day); t += 10)
                {
                    system.Step(world, t, t + 10);
                    if ((t - At(9.0, day)) % 300 == 0)
                    {
                        foreach (var v in system.Registry.All)
                        {
                            if (v.State == VisitorState.Skiing)
                            {
                                skiers.Add(v.Id);
                            }
                        }
                    }
                }

                VisitorSim.Run(system, world, At(16.5, day), At(9.0, day + 1), 600); // the night and the departures
                skierDays += skiers.Count;
            }

            var expected = system.InjuryChanceTotal / skierDays * 1000.0;
            var actual = injuries * 1000.0 / skierDays;
            TestContext.WriteLine($"skier days {skierDays}, runs {system.InjuryRolls} ({system.InjuryRolls / (double)skierDays:F1} per day), expected {expected:F2} and actual {actual:F2} injuries per 1,000 skier days");
            Assert.Greater(skierDays, 19000);
            Assert.That(expected, Is.InRange(1.0, 3.0), "the expected rate");
            Assert.That(actual, Is.InRange(1.0, 3.0), "the rate that happened");
        }
    }
}
