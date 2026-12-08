using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>The daily generator and its determinism (game-play-visitor-spawning 5.1, 5.2).</summary>
    public sealed class VisitorGeneratorTests
    {
        private static void Generate(VisitorSystem system, IVisitorWorld world, long day) =>
            system.Step(world, VisitorSystem.At(day, 5.5), VisitorSystem.At(day, 6.5));

        [Test]
        public void November_WhileClosed_GeneratesNobody()
        {
            // game-play-open-to-public: only the player opens the resort; readiness opens nothing by itself.
            var (system, world) = VisitorSim.HotelWorld(capacity: 400, network: ResortNetworkBuilder.Build(
                new[] { VisitorTestWorld.Lift(1, 1000f, 300f, 900f) }, new FakeSlopes(),
                new[] { VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y) }, VisitorTestWorld.InValley));
            system.SetOpenToPublic(false);
            for (var d = 2; d <= 30; d++)
            {
                Generate(system, world, VisitorSim.DayOf(2026, 11, d));
            }

            Assert.AreEqual(0, system.Registry.GroupCount);
        }

        [Test]
        public void AFullHotel_GetsNoNewGuests()
        {
            var (system, world) = VisitorSim.HotelWorld(capacity: 4);
            var day = VisitorSim.DayOf(2027, 1, 12);
            system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 14, VisitorSystem.At(day - 1, 12.0));
            for (var d = day; d < day + 7; d++)
            {
                Generate(system, world, d);
            }

            Assert.AreEqual(4, system.GuestsOn(VisitorHomeKind.Hotel, 1, day));
            foreach (var g in system.Registry.Groups)
            {
                Assert.AreEqual(VisitorKind.DayVisitor == g.Kind || g.StayStartDay == day - 1, true, "no new stay group");
            }
        }

        [Test]
        public void NoParkingLot_NoDayVisitors_AndNoLoop_NoDayVisitors()
        {
            var (system, world) = VisitorSim.HotelWorld();
            world.ParkingLotList.Clear();
            var day = VisitorSim.DayOf(2027, 1, 16);
            Generate(system, world, day);
            foreach (var g in system.Registry.Groups)
            {
                Assert.AreEqual(VisitorKind.StayGuest, g.Kind);
            }

            var (noLoop, world2) = VisitorSim.HotelWorld(network: ResortNetworkBuilder.Build(new[] { VisitorTestWorld.Lift(1, 1000f, 300f, 900f) },
                new FakeSlopes(), new[] { VisitorTestWorld.Lot(1, 1100f, 200f) }, VisitorTestWorld.InValley));
            Generate(noLoop, world2, day);
            foreach (var g in noLoop.Registry.Groups)
            {
                Assert.AreEqual(VisitorKind.StayGuest, g.Kind, "no loop: no day visitors");
            }
        }

        [Test]
        public void DayVisitors_ComeWithALotAndALoop_CappedByTheLot()
        {
            var (system, world) = VisitorSim.HotelWorld();
            var day = VisitorSim.DayOf(2027, 2, 13); // a Saturday in the high season: 300 × 2 × 0.9 > 150
            Generate(system, world, day);
            var dayVisitors = system.DayVisitorsAt(1, day);
            Assert.Greater(dayVisitors, 0);
            Assert.LessOrEqual(dayVisitors, 150, "a lot takes 150 a day");
        }

        [Test]
        public void Stays_Are3To14Days_LongerAtHighReputation()
        {
            var system = new VisitorSystem();
            var random = new Random(3);
            double low = 0, high = 0;
            const int n = 2000;
            for (var i = 0; i < n; i++)
            {
                var a = system.StayLength(10f, ref random);
                var b = system.StayLength(90f, ref random);
                Assert.That(a, Is.InRange(3, 14));
                Assert.That(b, Is.InRange(3, 14));
                low += a;
                high += b;
            }

            Assert.Greater(high / n, low / n + 2.0, "reputation 90 stays clearly longer than 10");
        }

        [Test]
        public void HighReputation_BringsMoreArrivals()
        {
            int Arrivals(float reputation)
            {
                var (system, world) = VisitorSim.HotelWorld(capacity: 2000);
                world.Reputation = reputation;
                world.ParkingLotList.Clear();
                var day = VisitorSim.DayOf(2027, 1, 11);
                for (var d = day; d < day + 7; d++)
                {
                    Generate(system, world, d);
                }

                return system.Registry.Count;
            }

            Assert.Greater(Arrivals(90f), Arrivals(10f) * 2);
        }

        [Test]
        public void ArrivalAndLeaveTimes_AreInTheirWindows()
        {
            var (system, world) = VisitorSim.HotelWorld(capacity: 400);
            var day = VisitorSim.DayOf(2027, 2, 13);
            Generate(system, world, day);
            var stays = 0;
            var days = 0;
            foreach (var g in system.Registry.Groups)
            {
                var arrive = VisitorSystem.HourOf((long)g.ArriveAt);
                if (g.Kind == VisitorKind.StayGuest)
                {
                    stays++;
                    Assert.That(arrive, Is.InRange(10.0, 20.0));
                    Assert.That(g.StayDays, Is.InRange(3, 14));
                }
                else
                {
                    days++;
                    Assert.That(arrive, Is.InRange(8.0, 10.0));
                    Assert.That(VisitorSystem.HourOf((long)g.LeaveAt), Is.InRange(16.0, 18.0));
                }
            }

            Assert.Greater(stays, 0);
            Assert.Greater(days, 0);
        }

        [Test]
        public void TwoRunsFromTheSameStart_GiveTheSameVisitorsAndPositions()
        {
            string Run()
            {
                var (system, world) = VisitorSim.HotelWorld(capacity: 200);
                var day = VisitorSim.DayOf(2027, 2, 13);
                VisitorSim.Run(system, world, VisitorSystem.At(day - 1, 5.0), VisitorSystem.At(day, 12.0), 20);
                var sb = new System.Text.StringBuilder();
                foreach (var v in system.Registry.All)
                {
                    sb.Append(v.Id).Append(':').Append(v.AppearanceSeed).Append(':').Append(v.Skill).Append(':').Append(v.State)
                        .Append(':').Append(v.Position.x.ToString("R")).Append(',').Append(v.Position.y.ToString("R")).Append(';');
                }

                Assert.Greater(system.Registry.Count, 0);
                return sb.ToString();
            }

            Assert.AreEqual(Run(), Run());
        }
    }
}
