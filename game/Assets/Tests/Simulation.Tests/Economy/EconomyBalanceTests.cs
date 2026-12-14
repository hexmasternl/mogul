using System;
using System.Linq;
using Mogul.Editor.Balance;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// The first balance targets (balance-parameters "First balance targets", design §6; game-economy-balance-parameters
    /// task 5.2), worked out from the parsed balance file and the price rules only. They guard the targets, not the exact
    /// values, so playtesting can tune within them.
    /// </summary>
    public sealed class EconomyBalanceTests
    {
        /// <summary>The values before the first rebalance, for the check that the targets catch them.</summary>
        internal const string OldValues = @"{
  ""lifts"": {
    ""lift.tow.button"": { ""stationTaler"": 50000, ""perMetreTaler"": 250, ""runningPerHourTaler"": 60 },
    ""lift.tow.tbar"": { ""stationTaler"": 150000, ""perMetreTaler"": 600, ""runningPerHourTaler"": 90 },
    ""lift.chair.double"": { ""stationTaler"": 400000, ""perMetreTaler"": 1200, ""runningPerHourTaler"": 200 },
    ""lift.detachable.quad"": { ""stationTaler"": 2500000, ""perMetreTaler"": 4000, ""runningPerHourTaler"": 500 }
  },
  ""terrain"": { ""perTreeTaler"": 400, ""perRockTaler"": 1500, ""perCubicMetreTaler"": 25, ""perSquareMetreTaler"": 4, ""perSlopeMetreTaler"": 30 }
}";

        /// <summary>The reference resort's figures under <paramref name="balance"/>.</summary>
        internal readonly struct ReferenceResort
        {
            public ReferenceResort(BalanceParameters balance)
            {
                var costs = new CostCalculator(balance.Prices);
                var button = costs.QuoteLine(TowLiftCatalogue.ButtonId, 400f, 20).TotalTaler;
                var tbar = costs.QuoteLine(TowLiftCatalogue.TBarId, 640f, 20).TotalTaler;
                var slope = costs.QuoteSlope(600f, 100, 5, 3_000, 2_000).TotalTaler;
                BuildTaler = 2 * button + tbar + 4 * slope;
                var hours = LiftHours.CreateDefault();
                LiftHoursPerDay = hours.CloseHour - hours.OpenHour;
                LiftsPerHourTaler = 2 * balance.Prices.Lift(TowLiftCatalogue.ButtonId).RunningPerHourTaler
                                    + balance.Prices.Lift(TowLiftCatalogue.TBarId).RunningPerHourTaler;
                LiftsDailyTaler = LiftHoursPerDay * LiftsPerHourTaler;
                var starter = StarterResort.Reference;
                var road = starter.OfKind(StarterPartKind.Road).Sum(r => Enumerable.Range(1, r.Points.Count - 1).Sum(i => math.distance(r.Points[i - 1], r.Points[i])));
                var buildingsPerHour = balance.Prices.Building(ApartmentCatalogue.IdOf(ApartmentSize.Small, ApartmentVariant.Regular)).RunningPerHourTaler
                                       + balance.Prices.Building(AmenityCatalogue.PassOfficeId).RunningPerHourTaler
                                       + ParkingLotTypes.Small.DefaultSpaces * balance.Prices.Parking.Type(ParkingLotTypes.Small.Id).RunningPerSpacePerHourTaler
                                       + road * balance.Prices.Infrastructure.RoadRunningPerMetrePerHourTaler;
                BuildingsDailyTaler = 24.0 * buildingsPerHour;
                DailyRunningTaler = (long)Math.Round(LiftsDailyTaler + BuildingsDailyTaler) + balance.Staff.MechanicWagePerDayTaler;
                DailyPassIncomeTaler = 100L * balance.PlayerPrices.LiftPassDefault(PassPrices.OneDayId);
                DoubleTaler = costs.QuoteLine(ChairLiftCatalogue.DoubleId, 1_000f, 0).TotalTaler;
                DetachableQuadTaler = costs.QuoteLine(DetachableLiftCatalogue.QuadId, 1_500f, 0).TotalTaler;
                StartingTaler = balance.Start.BalanceTaler;
            }

            /// <summary>Two 400 m Button lifts and a 640 m T-bar (20 trees each) and four 600 m slopes, as paid.</summary>
            public long BuildTaler { get; }

            /// <summary>The game hours a lift runs a day: the lift opening hours (lift-opening-hours), 08:30 to 17:30.</summary>
            public float LiftHoursPerDay { get; }

            /// <summary>The starter resort's three lifts' running cost per hour.</summary>
            public long LiftsPerHourTaler { get; }

            /// <summary>The three lifts for the lift opening hours.</summary>
            public double LiftsDailyTaler { get; }

            /// <summary>The apartment, the Lift pass office, the default parking lot and its road for 24 game hours.</summary>
            public double BuildingsDailyTaler { get; }

            /// <summary>The starter resort's running costs for a day plus one mechanic's day wage (balance-parameters "Pays its way").</summary>
            public long DailyRunningTaler { get; }

            /// <summary>100 day visitors buying a 1-day pass at its default price.</summary>
            public long DailyPassIncomeTaler { get; }

            public long DoubleTaler { get; }

            public long DetachableQuadTaler { get; }

            public long StartingTaler { get; }

            public bool Affordable => BuildTaler * 100 <= StartingTaler * 60;

            /// <summary>The day's running costs at most 60 % of the passes' income.</summary>
            public bool PaysItsWay => DailyRunningTaler * 100 <= DailyPassIncomeTaler * 60;

            public bool DoubleIsAGoal => DoubleTaler * 100 >= StartingTaler * 25;

            public bool DetachableQuadIsAGoal => DetachableQuadTaler > StartingTaler;

            public override string ToString() =>
                $"build {BuildTaler} of {StartingTaler}, daily {DailyRunningTaler} (lifts {LiftsDailyTaler:0.#} over {LiftHoursPerDay} h, buildings, lot and road {BuildingsDailyTaler:0.#}) "
                + $"vs {DailyPassIncomeTaler}, Double {DoubleTaler}, Detachable Quad {DetachableQuadTaler}";
        }

        private static ReferenceResort Shipped => new ReferenceResort(BalanceCatalogue.Shipped);

        [Test]
        public void ReferenceFirstResort_IsAffordable()
        {
            var resort = Shipped;
            Assert.IsTrue(resort.Affordable, resort.ToString());
        }

        [Test]
        public void ReferenceResort_CoversItsRunningCosts()
        {
            // balance-parameters "Reference resort covers its running costs" (game-economy-early-game-balance D7): the
            // starter resort's lifts for the opening hours, its buildings, lot and road for 24 h and one mechanic cost at
            // most 60 % of 100 default 1-day passes.
            var resort = Shipped;
            Assert.IsTrue(resort.PaysItsWay, resort.ToString());
        }

        [Test]
        public void Lifts_CountOnlyTheirOpeningHours()
        {
            var resort = Shipped;
            Assert.AreEqual(9f, resort.LiftHoursPerDay, "08:30 to 17:30");
            Assert.AreEqual(9.0 * resort.LiftsPerHourTaler, resort.LiftsDailyTaler, 1e-9, "9 hours of each lift's hourly running cost, not 24");
        }

        [Test]
        public void BiggerLifts_StayAGoal()
        {
            var resort = Shipped;
            Assert.IsTrue(resort.DetachableQuadIsAGoal, resort.ToString());
        }

        [Test]
        public void TheDouble_CostsAtLeastAQuarterOfTheStart()
        {
            var resort = Shipped;
            Assert.IsTrue(resort.DoubleIsAGoal, resort.ToString());
        }

        [Test]
        public void TheDesignsWorkedCheck_Holds()
        {
            // Design §6 "Worked check" with the shipped values; the daily running cost is the starter resort's
            // (game-economy-early-game-balance D7): lifts 9 h × Tl 90 = 810, apartment and pass office 24 h × Tl 23 = 552,
            // 60 parking spaces 24 h × Tl 8.1 = 194.4, the 45 m road 24 h × Tl 0.9 = 21.6, a mechanic Tl 230.
            var resort = Shipped;
            Assert.AreEqual(833_000L, resort.BuildTaler, resort.ToString());
            Assert.AreEqual(1_808L, resort.DailyRunningTaler, resort.ToString());
            Assert.AreEqual(4_500L, resort.DailyPassIncomeTaler, resort.ToString());
            Assert.AreEqual(1_300_000L, resort.DoubleTaler, resort.ToString());
            Assert.AreEqual(7_350_000L, resort.DetachableQuadTaler, resort.ToString());
        }

        [Test]
        public void TheOldValues_MissTheTargets()
        {
            var resort = new ReferenceResort(StartingBalanceTests.ShippedWith(OldValues));
            Assert.IsFalse(resort.Affordable, "the old prices took about 81 % of the start: " + resort);
            Assert.IsFalse(resort.PaysItsWay, "the old running costs were above 60 % of 100 day passes: " + resort);
        }
    }
}
