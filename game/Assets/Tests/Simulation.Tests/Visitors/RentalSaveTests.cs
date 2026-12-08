using System.Collections.Generic;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Saving the rental state (game-play-ski-rental-and-shop task 4.4).</summary>
    public sealed class RentalSaveTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = -1) => VisitorSystem.At(day < 0 ? Day : day, hour);

        private static (VisitorSystem, FixedVisitorWorld) World(int rate = 45)
        {
            var (system, world) = VisitorSim.HotelWorld(48);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            world.RetailList.Add(new VisitorRetail(1, RetailKind.Rental, VisitorSim.HotelAt + new float2(30f, 0f), new float2(0f, 1f), rate, 0, "Ski rental"));
            for (var i = 0; i < 10; i++)
            {
                system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], 4, 7, At(19.0, Day - 1));
            }

            foreach (var v in system.Registry.All)
            {
                v.Skill = VisitorSkill.Intermediate;
                v.Rental = true;
            }

            return (system, world);
        }

        private static VisitorSystem SaveAndLoad(VisitorSystem system)
        {
            var s = new SaveSnapshot();
            system.CaptureInto(s);
            var loaded = new VisitorSystem();
            loaded.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(s)));
            return loaded;
        }

        [Test]
        public void SavingMidMorning_GivesTheSameServedOrderAndIncome()
        {
            var (a, world) = World();
            a.RentalPricing.Price = 28;
            var hour = 8.0;
            VisitorSim.Run(a, world, At(19.0, Day - 1), At(hour), 10);
            while (hour < 11.5 && !(a.RentalLines.TryGetValue(1, out var l) && l.Visitors.Count > 0))
            {
                VisitorSim.Run(a, world, At(hour), At(hour + 0.05), 10);
                hour += 0.05;
            }

            Assert.IsTrue(a.RentalLines.TryGetValue(1, out var line) && line.Visitors.Count > 0, "someone is waiting at the save");
            var b = SaveAndLoad(a);
            Assert.AreEqual(28, b.RentalPricing.Price);
            CollectionAssert.AreEqual(line.Visitors, b.RentalLines[1].Visitors, "the line is saved");

            var servedA = new List<int>();
            var servedB = new List<int>();
            a.RentalServed += (_, who, __) => servedA.Add(who);
            b.RentalServed += (_, who, __) => servedB.Add(who);
            VisitorSim.Run(a, world, At(hour), At(12.0), 10);
            VisitorSim.Run(b, world, At(hour), At(12.0), 10);
            CollectionAssert.AreEqual(servedA, servedB);
            Assert.AreEqual(a.Income.RentalToday, b.Income.RentalToday);
            Assert.Greater(a.Income.RentalToday, 0);
        }

        [Test]
        public void NormalAndFastestSpeed_EndWithTheSameRentalIncome()
        {
            var (a, worldA) = World(90);
            var (b, worldB) = World(90);
            VisitorSim.Run(a, worldA, At(19.0, Day - 1), At(13.0), 10);
            VisitorSim.Run(b, worldB, At(19.0, Day - 1), At(13.0), 60);
            Assert.Greater(a.Income.RentalToday, 0);
            Assert.AreEqual(a.Income.RentalToday, b.Income.RentalToday);
        }
    }
}
