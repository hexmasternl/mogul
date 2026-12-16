using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>The comfort need, toilets and ending the day at comfort 0 (game-play-guest-amenities tasks 5.1–5.3).</summary>
    public sealed class ComfortTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        /// <summary>The top of the loop's lift (its exit).</summary>
        private static readonly float2 Top = new float2(1000f, 908f);

        public static VisitorAmenity Toilets(int id, float2 at, int places = 6) =>
            new VisitorAmenity(id, AmenityKind.Toilets, at, new float2(0f, 1f), places, "Toilets " + id);

        private static (VisitorSystem, FixedVisitorWorld, List<Visitor>) DayVisitors(int count)
        {
            var (system, world) = VisitorSim.HotelWorld(1);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            var ours = new List<Visitor>();
            while (ours.Count < count)
            {
                var g = system.Spawn(world, VisitorKind.DayVisitor, world.ParkingLotList[0], System.Math.Min(4, count - ours.Count), 1, At(9.0));
                ours.AddRange(g.Members.Select(system.Registry.Find));
            }

            foreach (var v in ours)
            {
                v.Skill = VisitorSkill.Intermediate;
            }

            return (system, world, ours);
        }

        // 5.1

        [Test]
        public void ARateOf12_ForTwoHoursOut_Gives76()
        {
            var (system, world, ours) = DayVisitors(1);
            var v = ours[0];
            VisitorSim.Run(system, world, At(9.0), At(10.0));
            Assert.AreNotEqual(VisitorState.InAccommodation, v.State, "out by 10:00");
            v.Comfort = 100f;
            v.ComfortDropPerHour = 12f;
            VisitorSim.Run(system, world, At(10.0), At(12.0));
            Assert.AreEqual(76f, v.Comfort, 0.2f);
        }

        [Test]
        public void TheRate_IsSeeded_Between9And15()
        {
            var (system, _, ours) = DayVisitors(8);
            foreach (var v in system.Registry.All)
            {
                var rate = VisitorSystem.ComfortRateOf(v);
                Assert.That(rate, Is.InRange(9f, 15f));
                Assert.AreEqual(rate, VisitorSystem.ComfortRateOf(v), "drawn once");
            }

            Assert.Greater(ours.Select(VisitorSystem.ComfortRateOf).Distinct().Count(), 1);
        }

        [Test]
        public void NoDrop_AtHome_OrInsideAVenue()
        {
            var (system, world) = VisitorSim.HotelWorld(4);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 5, At(19.0, Day - 1));
            var v = system.Registry.Find(g.Members[0]);
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(7.0));
            v.Comfort = 50f;
            VisitorSim.Run(system, world, At(7.0), At(8.4));
            Assert.AreEqual(VisitorState.InAccommodation, v.State);
            Assert.AreEqual(50f, v.Comfort, 1e-3f);

            var (system2, world2, ours) = DayVisitors(1);
            var d = ours[0];
            VisitorSim.Run(system2, world2, At(9.0), At(10.0));
            d.State = VisitorState.InVenue;
            d.VenueId = 1;
            d.WaitUntil = At(20.0);
            d.Comfort = 50f;
            VisitorSim.Run(system2, world2, At(10.0), At(11.0));
            Assert.AreEqual(50f, d.Comfort, 1e-3f);
        }

        // 5.2

        private static (int Visits, bool UsedVenue, int MaxLine, bool Any) Low(VisitorSystem system, FixedVisitorWorld world, List<Visitor> ours)
        {
            VisitorSim.Run(system, world, At(9.0), At(9.0) + 60);
            foreach (var v in ours)
            {
                v.Comfort = 30f;
                v.ComfortDropPerHour = 1f;
            }

            var usedVenue = false;
            var any = false;
            var maxLine = 0;
            VisitorSim.Run(system, world, At(9.0) + 60, At(18.0), 10, _ =>
            {
                foreach (var v in ours)
                {
                    any |= v.ToiletPhase != 0;
                    usedVenue |= v.ToiletPhase == 3 && v.ToiletAt.Kind == StructureKind.Venue;
                }

                maxLine = System.Math.Max(maxLine, system.ToiletLines.Values.Select(l => l.Count).DefaultIfEmpty(0).Max());
            });
            return (system.ToiletVisitsToday.Values.Sum(), usedVenue, maxLine, any);
        }

        [Test]
        public void AToilet120mFromTheTop_IsUsed_AndComfortReturnsTo100()
        {
            var (system, world, ours) = DayVisitors(1);
            world.AmenityList.Add(Toilets(1, Top + new float2(120f, 0f)));
            var r = Low(system, world, ours);
            Assert.GreaterOrEqual(r.Visits, 1);
            Assert.Greater(ours[0].Comfort, 90f, "refilled to 100, then at most 9 game hours at 1 point an hour");
        }

        [Test]
        public void ARestaurant_CountsAsAToilet()
        {
            var (system, world, ours) = DayVisitors(1);
            world.VenueList.Add(new VisitorVenue(5, Top + new float2(100f, 0f), "Restaurant"));
            var r = Low(system, world, ours);
            Assert.IsTrue(r.UsedVenue);
            Assert.Greater(ours[0].Comfort, 90f, "refilled to 100, then at most 9 game hours at 1 point an hour");
        }

        [Test]
        public void NothingBeyond300m_IsUsed()
        {
            var (system, world, ours) = DayVisitors(1);
            world.AmenityList.Add(Toilets(1, new float2(1400f, 600f)));
            var r = Low(system, world, ours);
            Assert.IsFalse(r.Any);
            Assert.AreEqual(0, r.Visits);
        }

        [Test]
        public void AFullToiletBlock_MakesALine()
        {
            var (system, world, ours) = DayVisitors(8);
            world.AmenityList.Add(Toilets(1, Top + new float2(30f, 0f), 1));
            var r = Low(system, world, ours);
            Assert.GreaterOrEqual(r.MaxLine, 1);
            Assert.GreaterOrEqual(r.Visits, 2);
        }

        // 5.3

        [Test]
        public void WithNoToilets_AVisitorAtRate12_HeadsHomeAfterAbout8Point3Hours()
        {
            var (system, world) = VisitorSim.HotelWorld(4);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            system.Tuning.LiftHours.CloseHour = 23f;
            system.Tuning.GoOutLatestHour = 8.6f;
            system.Tuning.NightHour = 23.5f;
            var g = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 1, 5, At(19.0, Day - 1));
            var v = system.Registry.Find(g.Members[0]);
            v.Skill = VisitorSkill.Intermediate;
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(8.9));
            var clock = 0L;
            var ranOut = -1L;
            system.ComfortRanOut += id => { if (id == v.Id && ranOut < 0) ranOut = clock; };
            VisitorSim.Run(system, world, At(8.9), At(9.0), 10, t => clock = t);
            Assert.AreNotEqual(VisitorState.InAccommodation, v.State, "out by 9:00");
            v.Comfort = 100f;
            v.ComfortDropPerHour = 12f;
            var home = false;
            VisitorSim.Run(system, world, At(9.0), At(22.9), 10, t =>
            {
                clock = t;
                home |= ranOut > 0 && v.State == VisitorState.InAccommodation;
            });
            Assert.Greater(ranOut, 0);
            Assert.AreEqual(9.0 + 100.0 / 12.0, VisitorSystem.HourOf(ranOut), 0.05);
            Assert.AreEqual(Day, v.DayEndedDay);
            Assert.IsTrue(v.Thoughts.Items.Any(x => x.Kind == ThoughtKind.NoToilet), "No toilet anywhere near.");
            Assert.IsTrue(home, "they go home before the homeward hour");
        }

        [Test]
        public void VisitsToday_ResetAtDayChange()
        {
            var (system, world, ours) = DayVisitors(1);
            world.AmenityList.Add(Toilets(1, Top + new float2(120f, 0f)));
            Low(system, world, ours);
            Assert.Greater(system.ToiletVisitsToday.Values.Sum(), 0);
            VisitorSim.Run(system, world, At(18.0), At(9.0, Day + 1), 60);
            Assert.AreEqual(0, system.ToiletVisitsToday.Values.Sum());
        }

        [Test]
        public void TwoRuns_AtDifferentStepSizes_GiveTheSameVisits()
        {
            int Visits(long step)
            {
                var (system, world, ours) = DayVisitors(8);
                world.AmenityList.Add(Toilets(1, Top + new float2(60f, 0f), 2));
                VisitorSim.Run(system, world, At(9.0), At(9.0) + 60, step);
                foreach (var v in ours)
                {
                    v.Comfort = 30f;
                    v.ComfortDropPerHour = 1f;
                }

                VisitorSim.Run(system, world, At(9.0) + 60, At(15.9), step);
                return system.ToiletVisitsToday.Values.Sum();
            }

            var a = Visits(10);
            Assert.Greater(a, 0);
            Assert.AreEqual(a, Visits(5));
        }
    }
}
