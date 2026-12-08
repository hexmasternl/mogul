using System.Collections.Generic;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Saving shoppers (game-play-ski-rental-and-shop task 5.2).</summary>
    public sealed class ShopSaveTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        [Test]
        public void SavingWithShoppersInside_GivesTheSameExitsAndIncome()
        {
            var (a, world) = VisitorSim.HotelWorld(48);
            a.Tuning.ArrivalShare = 0f;
            a.Tuning.Catchment = 0f;
            a.Tuning.WalkSpeed *= 50f;
            a.Tuning.ShopChanceStay = 1f;
            world.RetailList.Add(new VisitorRetail(1, RetailKind.Shop, VisitorSim.HotelAt + new float2(40f, 0f), new float2(0f, 1f), 0, 20, "Sports shop"));
            for (var i = 0; i < 8; i++)
            {
                a.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 7, At(19.0, Day - 1));
            }

            var hour = 16.0;
            VisitorSim.Run(a, world, At(19.0, Day - 1), At(hour), 10);
            while (hour < 18.5 && a.ShoppersIn(1) == 0)
            {
                VisitorSim.Run(a, world, At(hour), At(hour + 0.05), 10);
                hour += 0.05;
            }

            Assert.Greater(a.ShoppersIn(1), 0, "shoppers inside at the save");
            var s = new SaveSnapshot();
            a.CaptureInto(s);
            var b = new VisitorSystem(a.Tuning);
            b.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(s)));
            Assert.AreEqual(a.ShoppersIn(1), b.ShoppersIn(1));

            var exitsA = new List<(int, int)>();
            var exitsB = new List<(int, int)>();
            a.ShopLeft += (_, who, sale) => exitsA.Add((who, sale));
            b.ShopLeft += (_, who, sale) => exitsB.Add((who, sale));
            VisitorSim.Run(a, world, At(hour), At(20.0), 10);
            VisitorSim.Run(b, world, At(hour), At(20.0), 10);
            Assert.Greater(exitsA.Count, 0);
            CollectionAssert.AreEqual(exitsA, exitsB);
            Assert.AreEqual(a.Income.ShopToday, b.Income.ShopToday);
            Assert.AreEqual(a.Income.ShopSeason, b.Income.ShopSeason);
        }
    }
}
