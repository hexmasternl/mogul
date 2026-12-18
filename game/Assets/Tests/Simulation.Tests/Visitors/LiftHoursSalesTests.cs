using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// Pass sales and rentals in the lift hours (game-play-lift-opening-hours task 4.2): lift-pass-offices "Early pass" and
    /// "Still in line at closing", ski-rental "Early rental".
    /// </summary>
    public sealed class LiftHoursSalesTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        private static VisitorGroup DayVisitors(VisitorSystem system, FixedVisitorWorld world, int size, long at)
        {
            var g = system.Spawn(world, VisitorKind.DayVisitor, world.ParkingLotList[0], size, 1, at);
            foreach (var id in g.Members)
            {
                system.Registry.Find(id).Skill = VisitorSkill.Intermediate;
            }

            return g;
        }

        [Test]
        public void EarlyPass_ADayVisitorAtAnOfficeAt0805_IsServedBeforeTheLiftsOpen()
        {
            var (system, world) = PassSalesTests.World();
            world.AmenityList.Add(PassSalesTests.Office(1, VisitorSim.LotAt + new float2(10f, 0f)));
            var clock = 0L;
            var soldAt = new List<long>();
            system.PassSold += (_, __, ___) => soldAt.Add(clock);
            DayVisitors(system, world, 1, At(8.0 + 5.0 / 60.0));

            VisitorSim.Run(system, world, At(8.0 + 5.0 / 60.0), At(8.5) - 10, 5, t => clock = t);

            Assert.AreEqual(1, soldAt.Count, "served at the office before 08:30");
            Assert.Less(soldAt[0], At(8.5));
        }

        [Test]
        public void StillInLineAtClosing_GivesUpAndPaysNothing()
        {
            var (system, world) = PassSalesTests.World();
            var sold = 0; // served ones
            var gaveUp = new List<int>();
            system.PassSold += (_, __, ___) => sold++;
            system.PassGivenUp += (_, id) => gaveUp.Add(id);
            for (var i = 0; i < 10; i++)
            {
                DayVisitors(system, world, 4, At(17.0));
            }

            VisitorSim.Run(system, world, At(17.0), At(17.5) - 10, 10);
            var inLine = system.Registry.All.Where(v => v.SalesPhase == 2 && v.State == VisitorState.InVenue).Select(v => v.Id).ToList();
            Assert.Greater(inLine.Count, 0, "a line at the 30-an-hour window at 17:29");

            VisitorSim.Run(system, world, At(17.5) - 10, At(17.5) + 60, 10);

            Assert.IsFalse(system.Registry.All.Any(v => v.SalesPhase == 2 && v.State == VisitorState.InVenue), "nobody is left in the line at 17:30");
            Assert.Greater(gaveUp.Count, 0, "those still in line gave up");
            foreach (var id in inLine)
            {
                var v = system.Registry.Find(id);
                Assert.IsTrue(v == null || v.PassesPaidTaler == 0, "those still in line paid nothing");
            }

        }

        [Test]
        public void EarlyRental_ARentalVisitorAt0805_IsServedBeforeTheLiftsOpen()
        {
            var (system, world) = VisitorSim.HotelWorld(16);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            var group = system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 7, At(19.0, Day - 1));
            foreach (var id in group.Members)
            {
                system.Registry.Find(id).Skill = VisitorSkill.Intermediate;
                system.Registry.Find(id).Rental = true;
            }

            world.RetailList.Add(new VisitorRetail(1, RetailKind.Rental, VisitorSim.HotelAt + new float2(30f, 0f), new float2(0f, 1f), 90, 0, "Rental 1"));
            VisitorSim.Run(system, world, At(19.0, Day - 1), At(7.9), 30);
            group.GoOutAt = At(8.0);
            var clock = 0L;
            var servedAt = new List<long>();
            system.RentalServed += (_, __, ___) => servedAt.Add(clock);

            VisitorSim.Run(system, world, At(7.9), At(8.5) - 10, 5, t => clock = t);

            Assert.Greater(servedAt.Count, 0, "rental visitors who reach the rental at about 08:05 are served before 08:30");
        }
    }
}
