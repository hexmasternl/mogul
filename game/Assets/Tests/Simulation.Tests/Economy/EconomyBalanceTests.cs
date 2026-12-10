using Mogul.Simulation.Economy;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;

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

        /// <summary>The reference first resort's figures under <paramref name="balance"/>.</summary>
        internal readonly struct ReferenceResort
        {
            public ReferenceResort(BalanceParameters balance)
            {
                var costs = new CostCalculator(balance.Prices);
                var button = costs.QuoteLine(TowLiftCatalogue.ButtonId, 400f, 20).TotalTaler;
                var tbar = costs.QuoteLine(TowLiftCatalogue.TBarId, 640f, 20).TotalTaler;
                var slope = costs.QuoteSlope(600f, 100, 5, 3_000, 2_000).TotalTaler;
                BuildTaler = 2 * button + tbar + 4 * slope;
                var perHour = 2 * balance.Prices.Lift(TowLiftCatalogue.ButtonId).RunningPerHourTaler
                              + balance.Prices.Lift(TowLiftCatalogue.TBarId).RunningPerHourTaler;
                DailyRunningTaler = 24 * perHour + balance.Staff.MechanicWagePerDayTaler;
                DailyPassIncomeTaler = 100L * balance.PlayerPrices.LiftPassDefault(PassPrices.OneDayId);
                DoubleTaler = costs.QuoteLine(ChairLiftCatalogue.DoubleId, 1_000f, 0).TotalTaler;
                DetachableQuadTaler = costs.QuoteLine(DetachableLiftCatalogue.QuadId, 1_500f, 0).TotalTaler;
                StartingTaler = balance.Start.BalanceTaler;
            }

            /// <summary>Two 400 m Button lifts and a 640 m T-bar (20 trees each) and four 600 m slopes, as paid.</summary>
            public long BuildTaler { get; }

            /// <summary>The three lifts running 24 game hours plus one mechanic's day wage.</summary>
            public long DailyRunningTaler { get; }

            /// <summary>100 day visitors buying a 1-day pass at its default price.</summary>
            public long DailyPassIncomeTaler { get; }

            public long DoubleTaler { get; }

            public long DetachableQuadTaler { get; }

            public long StartingTaler { get; }

            public bool Affordable => BuildTaler * 100 <= StartingTaler * 60;

            public bool PaysItsWay => DailyRunningTaler <= DailyPassIncomeTaler;

            public bool DoubleIsAGoal => DoubleTaler * 100 >= StartingTaler * 25;

            public bool DetachableQuadIsAGoal => DetachableQuadTaler > StartingTaler;

            public override string ToString() =>
                $"build {BuildTaler} of {StartingTaler}, daily {DailyRunningTaler} vs {DailyPassIncomeTaler}, Double {DoubleTaler}, Detachable Quad {DetachableQuadTaler}";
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
            var resort = Shipped;
            Assert.IsTrue(resort.PaysItsWay, resort.ToString());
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
            // Design §6 "Worked check" with the shipped first-pass values.
            var resort = Shipped;
            Assert.AreEqual(833_000L, resort.BuildTaler, resort.ToString());
            Assert.AreEqual(2_390L, resort.DailyRunningTaler, resort.ToString());
            Assert.AreEqual(4_500L, resort.DailyPassIncomeTaler, resort.ToString());
            Assert.AreEqual(1_300_000L, resort.DoubleTaler, resort.ToString());
            Assert.AreEqual(7_350_000L, resort.DetachableQuadTaler, resort.ToString());
        }

        [Test]
        public void TheOldValues_MissTheTargets()
        {
            var resort = new ReferenceResort(StartingBalanceTests.ShippedWith(OldValues));
            Assert.IsFalse(resort.Affordable, "the old prices took about 81 % of the start: " + resort);
            Assert.IsFalse(resort.PaysItsWay, "the old running costs were above 100 day passes: " + resort);
        }
    }
}
