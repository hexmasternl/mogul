using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// Movement in motion seconds, schedules in game time (game-play-real-time-motion 1.1, motion-time spec). A step
    /// here is one fixed simulation step at Play by day: 0.1 motion seconds and 6 game seconds.
    /// </summary>
    public sealed class MotionTimeTests
    {
        private const double StepMotion = 0.1;
        private const long StepGame = 6;
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour) => VisitorSystem.At(Day, hour);

        private static (VisitorSystem, FixedVisitorWorld, Visitor) OneVisitor(VisitorSkill skill)
        {
            var (system, world) = VisitorSim.HotelWorld();
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, At(9.0));
            system.Step(world, At(9.0), At(9.0) + 1, 0.0); // arrives
            var v = system.Registry.Find(group.Members[0]);
            v.Skill = skill;
            return (system, world, v);
        }

        /// <summary>Steps <paramref name="steps"/> fixed steps at Play from <paramref name="from"/>; returns the end time.</summary>
        private static long Play(VisitorSystem system, IVisitorWorld world, long from, int steps)
        {
            var t = from;
            for (var i = 0; i < steps; i++)
            {
                system.Step(world, t, t + StepGame, StepMotion);
                t += StepGame;
            }

            return t;
        }

        [Test]
        public void AWalker_Walks12MetresIn10RealSeconds()
        {
            var (system, world, v) = OneVisitor(VisitorSkill.Intermediate);
            var hotel = world.Network.Place(NetworkPlaceKind.Hotel, 1);
            system.DropAt(world, v.Id, hotel, At(10.0));
            Assert.AreEqual(VisitorState.Walking, v.State);
            var start = v.Position;
            Play(system, world, At(10.0), 100);
            Assert.AreEqual(VisitorState.Walking, v.State, "the 90 m walk to the lift takes longer than 10 s");
            Assert.AreEqual(12.0, math.distance(start, v.Position), 0.13, "1.2 m/s for 10 real seconds");
        }

        [Test]
        public void AnIntermediateSkier_Skis40MetresIn5RealSeconds()
        {
            var (system, world, v) = OneVisitor(VisitorSkill.Intermediate);
            system.DropAt(world, v.Id, world.Network.Zone(1), At(10.0));
            Assert.AreEqual(VisitorState.Skiing, v.State);
            var startAlong = v.Along; // runs start at the official start point (game-play-piste-lift-connections)
            Play(system, world, At(10.0), 50);
            Assert.AreEqual(40.0, v.Along - startAlong, 0.81, "8 m/s for 5 real seconds");
        }

        [Test]
        public void OneGameHourOfSkiing_Is60RealSeconds()
        {
            var (system, world, v) = OneVisitor(VisitorSkill.Novice);
            system.DropAt(world, v.Id, world.Network.Zone(1), At(10.0));
            var startAlong = v.Along;
            var end = Play(system, world, At(10.0), 600);
            Assert.AreEqual(At(11.0), end);
            Assert.AreEqual(VisitorState.Skiing, v.State);
            Assert.AreEqual(360.0, v.Along - startAlong, 0.61, "6 m/s for 60 real seconds, not 21.6 km");
        }

        [Test]
        public void AVenueStay_Lasts60GameMinutes()
        {
            var (system, world) = VisitorSim.HotelWorld();
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            system.Tuning.EveningVenueChance = 1f;
            system.Tuning.EveningVenuesMin = 1;
            system.Tuning.EveningVenuesMax = 1;
            system.Tuning.VenueMinMinutes = 60f;
            system.Tuning.VenueMaxMinutes = 60f;
            world.VenueList.Add(new VisitorVenue(1, VisitorSim.HotelAt + new float2(6f, 0f), "Bar 1"));
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 3, At(16.5)); // a late arrival stays in; the evening starts at the lifts' closing time
            var v = system.Registry.Find(group.Members[0]);
            long entered = -1, left = -1;
            var t = At(16.5);
            while (t < At(21.0) && left < 0)
            {
                var was = v.State;
                system.Step(world, t, t + StepGame, StepMotion);
                t += StepGame;
                if (was != VisitorState.InVenue && v.State == VisitorState.InVenue)
                {
                    entered = t;
                }
                else if (was == VisitorState.InVenue && v.State != VisitorState.InVenue)
                {
                    left = t;
                }
            }

            Assert.Greater(entered, 0L, "the guest went to the bar");
            Assert.Greater(left, 0L, "and left it");
            Assert.AreEqual(3600.0, left - entered, StepGame, "60 game minutes, about 60 real seconds at Play");
        }
    }
}
