using System.Linq;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>The new-resort boost of the first season (game-play-first-season-demand task 1.2, visitor-arrivals spec).</summary>
    public sealed class NewResortDemandTests
    {
        private static readonly float2 HotelAt = new float2(1000f, 200f);

        private static long Day(int month, int day, int year) => VisitorSim.DayOf(year, month, day);

        [Test]
        public void TheFactor_FadesFrom3To1OverTheFirstSeason_AndIs1After()
        {
            Assert.AreEqual(180, NewResortDemand.FirstSeasonLastDay, "30 April 2027 is game day 180");
            Assert.AreEqual(3f, NewResortDemand.Factor(Day(11, 1, 2026)), 1e-6f, "1 November 2026");
            Assert.AreEqual(2f, NewResortDemand.Factor(Day(1, 31, 2027)), 0.02f, "about 2.0 on 31 January 2027");
            Assert.AreEqual(1f, NewResortDemand.Factor(Day(4, 30, 2027)), 1e-6f, "30 April 2027");
            Assert.AreEqual(1f, NewResortDemand.Factor(Day(11, 1, 2027)), 1e-6f, "second season");
            Assert.AreEqual(3f, VisitorTuning.CreateDefault().NewResortBoostStart, "tuning default");
            var tuning = VisitorTuning.CreateDefault();
            tuning.NewResortBoostStart = 2f;
            Assert.AreEqual(2f, NewResortDemand.Factor(0, tuning), 1e-6f, "a tuning value");
        }

        /// <summary>A ready resort with one big hotel (so beds never run out) priced at <paramref name="price"/> (value Tl 75).</summary>
        private static (VisitorSystem, FixedVisitorWorld) World(int price)
        {
            var world = new FixedVisitorWorld
            {
                Network = VisitorTestWorld.Loop(Mogul.Simulation.Economy.ResortValue.PisteColour.Blue, VisitorTestWorld.Hotel(1, HotelAt.x, HotelAt.y)),
            };
            world.AccommodationList.Add(new VisitorHome(VisitorHomeKind.Hotel, 1, HotelAt, 400, 75.0, "Hotel 1"));
            var system = new VisitorSystem();
            system.Prices.SetPrice(new StructureRef(StructureKind.Hotel, 1), price);
            system.Tuning.GuaranteeDays = 0; // compare the boosted demand alone
            system.SetOpenToPublic(true);
            return (system, world);
        }

        private static VisitorSystem ThirtyDaysFrom1November(int year, int price)
        {
            var (system, world) = World(price);
            var first = Day(11, 1, year);
            for (var d = first; d < first + 30; d++)
            {
                system.Step(world, VisitorSystem.At(d, 5.5), VisitorSystem.At(d, 6.5));
            }

            return system;
        }

        [Test]
        public void TheFirstSeason_DrawsMoreStayGuests_ThanTheSecond()
        {
            var first = ThirtyDaysFrom1November(2026, 50).Registry.Groups.Count(g => g.Kind == VisitorKind.StayGuest);
            var second = ThirtyDaysFrom1November(2027, 50).Registry.Groups.Count(g => g.Kind == VisitorKind.StayGuest);
            Assert.Greater(second, 0, "the second season has November guests too");
            Assert.Greater(first, second, $"2026: {first} groups, 2027: {second}");
        }

        [Test]
        public void AnOverpricedHotel_IsRefusedPerCandidate_AsWithoutTheBoost()
        {
            foreach (var year in new[] { 2026, 2027 })
            {
                var system = ThirtyDaysFrom1November(year, 300); // four times the nightly value
                Assert.AreEqual(0, system.Registry.Groups.Count(g => g.Kind == VisitorKind.StayGuest), $"{year}: every candidate refuses");
                Assert.IsTrue(system.Refusals.Rings.ContainsKey(new StructureRef(StructureKind.Hotel, 1)), $"{year}: the refusals count");
            }
        }
    }
}
