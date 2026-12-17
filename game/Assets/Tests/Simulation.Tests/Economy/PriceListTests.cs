using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Accommodation.Hotels;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>The price list covers every catalogue type and orders them (build-costs spec; game-play-economy task 1.2).</summary>
    public sealed class PriceListTests
    {
        private static PriceList Prices => DefaultPrices.List;

        private static IEnumerable<string> LiftIds() =>
            TowLiftCatalogue.All.Select(t => t.Id)
                .Concat(ChairLiftCatalogue.All.Select(t => t.Id))
                .Concat(DetachableLiftCatalogue.All.Select(t => t.Id))
                .Concat(Mogul.Simulation.Lifts.Gondola.GondolaLiftCatalogue.All.Select(t => t.Id));

        private static IEnumerable<string> BuildingIds() =>
            HotelCatalogue.All.Select(d => d.Id).Concat(ApartmentCatalogue.All.Select(d => d.Id));

        [Test]
        public void EveryLiftType_HasAPositiveEntry()
        {
            var missing = LiftIds().Where(id => !Prices.TryGetLift(id, out _)).ToList();
            Assert.IsEmpty(missing, "lift types without a price list entry: " + string.Join(", ", missing));
            foreach (var id in LiftIds())
            {
                var p = Prices.Lift(id);
                Assert.Greater(p.StationTaler, 0, id);
                Assert.Greater(p.PerMetreTaler, 0, id);
                Assert.Greater(p.RunningPerHourTaler, 0, id);
            }

            Assert.AreEqual(10, LiftIds().Count(), "Button, T-bar, three fixed-grip, three detachable and two gondola types");
        }

        [Test]
        public void EveryHotelAndApartmentDesign_HasAPositiveEntry()
        {
            var missing = BuildingIds().Where(id => !Prices.TryGetBuilding(id, out _)).ToList();
            Assert.IsEmpty(missing, "designs without a price list entry: " + string.Join(", ", missing));
            foreach (var id in BuildingIds())
            {
                Assert.Greater(Prices.Building(id).BuildTaler, 0, id);
                Assert.Greater(Prices.Building(id).RunningPerHourTaler, 0, id);
            }

            Assert.AreEqual(6, HotelCatalogue.All.Count);
            Assert.AreEqual(8, ApartmentCatalogue.All.Count);
        }

        [Test]
        public void ClearingAndTerrainPrices_AreSet()
        {
            Assert.Greater(Prices.PerTreeTaler, 0);
            Assert.Greater(Prices.PerRockTaler, 0);
            Assert.Greater(Prices.PerCubicMetreTaler, 0);
            Assert.Greater(Prices.PerSquareMetreTaler, 0);
        }

        [Test]
        public void LiftTiers_CostMoreForEveryFigure()
        {
            var order = new[]
            {
                TowLiftCatalogue.ButtonId, TowLiftCatalogue.TBarId, ChairLiftCatalogue.DoubleId, ChairLiftCatalogue.TripleId,
                ChairLiftCatalogue.QuadId, DetachableLiftCatalogue.QuadId, DetachableLiftCatalogue.SixId, DetachableLiftCatalogue.EightId,
                Mogul.Simulation.Lifts.Gondola.GondolaLiftCatalogue.Gondola8Id, Mogul.Simulation.Lifts.Gondola.GondolaLiftCatalogue.Gondola10Id,
            };
            for (var i = 1; i < order.Length; i++)
            {
                var lower = Prices.Lift(order[i - 1]);
                var higher = Prices.Lift(order[i]);
                Assert.Greater(higher.StationTaler, lower.StationTaler, $"{order[i]} station vs {order[i - 1]}");
                Assert.Greater(higher.PerMetreTaler, lower.PerMetreTaler, $"{order[i]} per metre vs {order[i - 1]}");
                Assert.Greater(higher.RunningPerHourTaler, lower.RunningPerHourTaler, $"{order[i]} running vs {order[i - 1]}");
            }
        }

        [Test]
        public void SmallLuxuriousHotel_CostsMoreThanSmallRegular()
        {
            var regular = Prices.Building(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Regular));
            var luxurious = Prices.Building(HotelCatalogue.IdOf(HotelSize.Small, HotelVariant.Luxurious));
            Assert.Greater(luxurious.BuildTaler, regular.BuildTaler);
            Assert.Greater(luxurious.RunningPerHourTaler, regular.RunningPerHourTaler);
        }

        [Test]
        public void Buildings_BiggerAndLuxuriousCostMore()
        {
            var hotelSizes = new[] { HotelSize.Small, HotelSize.Medium, HotelSize.Large };
            foreach (var variant in new[] { HotelVariant.Regular, HotelVariant.Luxurious })
            {
                AssertRising(hotelSizes.Select(s => HotelCatalogue.IdOf(s, variant)).ToArray());
            }

            foreach (var size in hotelSizes)
            {
                AssertRising(HotelCatalogue.IdOf(size, HotelVariant.Regular), HotelCatalogue.IdOf(size, HotelVariant.Luxurious));
            }

            var apartmentSizes = new[] { ApartmentSize.Small, ApartmentSize.Medium, ApartmentSize.Double, ApartmentSize.Large };
            foreach (var variant in new[] { ApartmentVariant.Regular, ApartmentVariant.Luxurious })
            {
                AssertRising(apartmentSizes.Select(s => ApartmentCatalogue.IdOf(s, variant)).ToArray());
            }

            foreach (var size in apartmentSizes)
            {
                AssertRising(ApartmentCatalogue.IdOf(size, ApartmentVariant.Regular), ApartmentCatalogue.IdOf(size, ApartmentVariant.Luxurious));
            }
        }

        [Test]
        public void FirstSeasonTBar_IsCloseToTheFinancialExample()
        {
            // docs/financial.md §11 (first rebalance, lift build prices halved): a 640 m T-bar for Tl 180,000; 13 h a day for 140 days about Tl 73,000.
            var tbar = Prices.Lift(TowLiftCatalogue.TBarId);
            Assert.AreEqual(180_000, 2 * tbar.StationTaler + 640 * tbar.PerMetreTaler);
            Assert.That(tbar.RunningPerHourTaler * 13 * 140, Is.InRange(50_000, 100_000));
        }

        private static void AssertRising(params string[] ids)
        {
            for (var i = 1; i < ids.Length; i++)
            {
                var lower = Prices.Building(ids[i - 1]);
                var higher = Prices.Building(ids[i]);
                Assert.Greater(higher.BuildTaler, lower.BuildTaler, $"{ids[i]} build vs {ids[i - 1]}");
                Assert.Greater(higher.RunningPerHourTaler, lower.RunningPerHourTaler, $"{ids[i]} running vs {ids[i - 1]}");
            }
        }
    }
}
