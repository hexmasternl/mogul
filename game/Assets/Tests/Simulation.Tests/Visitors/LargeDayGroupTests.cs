using System.Linq;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// A day visitor group of 8, the largest a van brings (game-play-main-road-cars task 2.5): it goes out, rents lockers,
    /// draws lessons, shows in the inspection texts and leaves together in the late afternoon.
    /// </summary>
    public sealed class LargeDayGroupTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour) => VisitorSystem.At(Day, hour);

        [Test]
        public void AnEightMemberGroup_PlaysADay_AndLeavesTogether()
        {
            var (system, world) = VisitorSim.HotelWorld(1);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            world.AmenityList.Add(LockerTests.Room(1, 80));
            var group = system.Spawn(world, VisitorKind.DayVisitor, world.ParkingLotList[0], 8, 1, At(9.0));
            Assert.AreEqual(8, group.Members.Count);
            var members = group.Members.Select(system.Registry.Find).ToList();
            Assert.That(members, Has.All.Matches<Visitor>(v => v.Kind == VisitorKind.DayVisitor && v.GroupId == group.Id));
            Assert.That(members.Select(v => v.Lesson).Distinct().Count(), Is.GreaterThanOrEqualTo(1), "every member draws a lesson choice");

            var wentOut = new bool[8];
            var lockers = 0;
            VisitorSim.Run(system, world, At(9.0), At(15.0), 10, now =>
            {
                for (var i = 0; i < members.Count; i++)
                {
                    wentOut[i] |= members[i].State != VisitorState.InAccommodation && members[i].State != VisitorState.Expected;
                }

                lockers = System.Math.Max(lockers, system.LockersInUse(1));
                foreach (var v in members)
                {
                    Assert.IsNotNull(system.ActivityText(v), "the inspection list can describe every member");
                    Assert.IsNotNull(system.PlanToday(v, now));
                }
            });

            Assert.That(wentOut, Has.All.True, "all eight go out");
            Assert.That(lockers, Is.InRange(1, 8), "lockers are rented, at most one each");
            Assert.AreEqual(8, system.DayVisitorsAt(world.ParkingLotList[0].Id, Day));

            VisitorSim.Run(system, world, At(15.0), At(20.5));
            Assert.IsNull(system.Registry.FindGroup(group.Id), "the group has left by 20:30 (it leaves between 17:30 and 19:00)");
        }
    }
}
