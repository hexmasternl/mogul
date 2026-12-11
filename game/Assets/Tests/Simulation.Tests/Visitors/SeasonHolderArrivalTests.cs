using System.Linq;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>Season-pass holders come as day visitors (season-passes spec; game-play-lift-pass-types-periods task 3.2).</summary>
    public sealed class SeasonHolderArrivalTests
    {
        private static readonly long SaleDay = VisitorSim.DayOf(2026, 11, 1);
        private static readonly long Saturday = VisitorSim.DayOf(2026, 11, 7);

        /// <summary>Sells 30 season passes on 1 November and steps to 05:00 on Saturday 7 November.</summary>
        private static (VisitorSystem, FixedVisitorWorld) UntilSaturday(System.Action<VisitorSystem, FixedVisitorWorld> setUp = null)
        {
            var (system, world) = SeasonPassSalesTests.World();
            setUp?.Invoke(system, world);
            VisitorSim.Run(system, world, VisitorSystem.At(SaleDay, 5.0), VisitorSystem.At(Saturday, 5.0), 600);
            Assert.AreEqual(30, system.SeasonPassState.Sold);
            return (system, world);
        }

        private static int Holders(VisitorSystem system, long day) =>
            system.Registry.Groups.Where(g => g.StayStartDay == day && g.Kind == VisitorKind.DayVisitor)
                .SelectMany(g => g.Members).Count(id => system.Registry.Find(id).IsSeasonHolder);

        private static int Paying(VisitorSystem system, long day) =>
            system.Registry.Groups.Where(g => g.StayStartDay == day && g.Kind == VisitorKind.DayVisitor)
                .SelectMany(g => g.Members).Count(id => !system.Registry.Find(id).IsSeasonHolder);

        [Test]
        public void ThirtyHoldersOnASaturday_Bring11()
        {
            Assert.AreEqual(System.DayOfWeek.Saturday, new System.DateTime(2026, 11, 7).DayOfWeek);
            var (system, world) = UntilSaturday();
            VisitorSim.Run(system, world, VisitorSystem.At(Saturday, 5.0), VisitorSystem.At(Saturday, 7.0), 60);
            Assert.AreEqual(11, Holders(system, Saturday));
            Assert.AreEqual(0, Paying(system, Saturday));
            var until = Saturday + (new System.DateTime(2027, 4, 30) - new System.DateTime(2026, 11, 7)).Days;
            foreach (var g in system.Registry.Groups.Where(g => g.StayStartDay == Saturday && g.Kind == VisitorKind.DayVisitor))
            {
                var arrive = g.ArriveAt;
                Assert.GreaterOrEqual(arrive, VisitorSystem.At(Saturday, 8.0));
                Assert.LessOrEqual(arrive, VisitorSystem.At(Saturday, 10.0));
                foreach (var id in g.Members)
                {
                    Assert.AreEqual(until, system.Registry.Find(id).PassUntilDay, "a pass until 30 April");
                }
            }
        }

        [Test]
        public void HoldersAndPayingVisitors_ShareAFullLot_InArrivalOrder()
        {
            var (system, world) = UntilSaturday();
            var lot = world.ParkingLotList[0];
            world.ParkingLotList[0] = new VisitorHome(lot.Kind, lot.Id, lot.Position, 20, 0.0, lot.Name);
            system.Tuning.Catchment = 1000f;
            VisitorSim.Run(system, world, VisitorSystem.At(Saturday, 5.0), VisitorSystem.At(Saturday, 7.0), 60);
            VisitorSim.Run(system, world, VisitorSystem.At(Saturday, 7.0), VisitorSystem.At(Saturday, 11.0), 60);
            Assert.That(Holders(system, Saturday) + Paying(system, Saturday), Is.InRange(16, 20), "the lot for 20 takes up to 20 visitors in all (a group that does not fit is turned away whole)");
            Assert.That(Holders(system, Saturday), Is.InRange(0, 11), "holders park in arrival order, without priority: here the paying cars from 08:04 fill the lot before the first holder at 08:25 (game-play-main-road-cars)");
            Assert.Greater(system.TurnedAwayToday, 0, "the others are turned away");
            foreach (var g in system.Registry.Groups.Where(g => g.StayStartDay == Saturday && g.HasArrived))
            {
                Assert.IsTrue(g.Members.All(id => system.Registry.Find(id).HomeId == g.HomeId && g.HomeId >= 0), "every member knows the lot its group took on arrival");
            }
        }

        [Test]
        public void HoldersNeverJoinAPassLine_AndBookNothing()
        {
            var (system, world) = UntilSaturday((_, w) => w.SellsPassesAtSalesPoints = true);
            var received = world.Received;
            var sold = 0;
            system.PassSold += (_, __, ___) => sold++;
            var queued = false;
            VisitorSim.Run(system, world, VisitorSystem.At(Saturday, 5.0), VisitorSystem.At(Saturday, 15.0), 20, _ =>
                queued |= system.Registry.All.Any(v => v.IsSeasonHolder && v.SalesPhase != 0));
            Assert.AreEqual(11, Holders(system, Saturday));
            Assert.IsFalse(queued, "holders never walk to a sales point");
            Assert.AreEqual(0, sold);
            Assert.AreEqual(received, world.Received);
            Assert.IsTrue(system.Registry.All.Where(v => v.IsSeasonHolder).All(v => v.PassesPaidTaler == 0));
        }

        [Test]
        public void NoHoldersOnAClosedDay()
        {
            var (system, world) = UntilSaturday();
            system.SetOpenToPublic(false);
            VisitorSim.Run(system, world, VisitorSystem.At(Saturday, 5.0), VisitorSystem.At(Saturday, 12.0), 60);
            Assert.AreEqual(0, Holders(system, Saturday));
        }

        [Test]
        public void NoHoldersOnTheSaleDay_AndWeekdaysBringTheWeekdayShare()
        {
            var (system, world) = SeasonPassSalesTests.World();
            VisitorSim.Run(system, world, VisitorSystem.At(SaleDay, 5.0), VisitorSystem.At(SaleDay + 1, 7.0), 600);
            Assert.AreEqual(0, Holders(system, SaleDay));
            Assert.AreEqual(3, Holders(system, SaleDay + 1), "Monday: 30 × 0.1");
        }
    }
}
