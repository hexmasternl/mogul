using Mogul.Simulation.Economy;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// accommodation-pricing "Guests accept or refuse the price" with the price reputation multiplier
    /// (game-economy-accommodation-income task 3.2).
    /// </summary>
    public sealed class PriceReputationMultiplierTests
    {
        private static float Weight => BalanceCatalogue.Shipped.Visitors.PriceReputationWeight;

        private static float Factor(float reputation) => new FixedVisitorWorld().ReputationFactor(reputation);

        private static float Average => Factor(PriceRules.AverageReputation);

        /// <summary>How many of <paramref name="groups"/> seeded groups accept <paramref name="price"/> at <paramref name="reputation"/>.</summary>
        private static int Accepting(int price, double value, float reputation, int groups, uint seed, float weight)
        {
            var random = new Random(seed);
            var money = BalanceCatalogue.Shipped.Visitors;
            var accepted = 0;
            for (var i = 0; i < groups; i++)
            {
                var tolerance = random.NextFloat(money.ToleranceMin, money.ToleranceMax);
                if (PriceRules.Accepts(price, value, Factor(reputation), Average, tolerance, weight))
                {
                    accepted++;
                }
            }

            return accepted;
        }

        [Test]
        public void ShippedWeight_IsOneTenth() => Assert.AreEqual(0.1f, Weight, 1e-6f);

        [Test]
        public void PriceFarAboveValue_EveryGroupRefuses() =>
            Assert.AreEqual(0, Accepting(300, 75.0, 50f, 20, 7, Weight));

        [Test]
        public void FairPrice_MostGroupsAccept() =>
            Assert.Greater(Accepting(75, 75.0, 50f, 20, 11, Weight), 10);

        [Test]
        public void NewResort_StillFindsGuests()
        {
            Assert.AreEqual(20f, Mogul.Simulation.Economy.ResortValue.ResortValueTuning.CreateDefault().StartReputation, 1e-6f, "the start reputation");
            var accepted = Accepting(40, 40.0, 20f, 100, 2027, 0.1f);
            Assert.GreaterOrEqual(accepted, 40, $"{accepted} of 100 groups accept a Small chalet at Tl 40");
        }

        [Test]
        public void AFamousResort_CanAskMore()
        {
            var atAverage = Accepting(79, 75.0, 50f, 100, 3, Weight);
            var famous = Accepting(79, 75.0, 100f, 100, 3, Weight);
            Assert.Greater(famous, atAverage, $"reputation 100: {famous}, reputation 50: {atAverage}");
        }

        [Test]
        public void WeightOne_IsTheOldRule()
        {
            foreach (var reputation in new[] { 0f, 20f, 50f, 80f, 100f })
            {
                var factor = Factor(reputation);
                Assert.AreEqual(75.0 * (factor / (double)Average) * 1.1, PriceRules.WillingToPay(75.0, factor, Average, 1.1f, 1f), 1e-4);
            }
        }

        [Test]
        public void TheMultiplier_IsMildAtTheStartReputation()
        {
            Assert.AreEqual(0.96, PriceRules.ReputationMultiplier(Factor(20f), Average, 0.1f), 1e-4);
            Assert.AreEqual(1.0, PriceRules.ReputationMultiplier(Average, Average, 0.1f), 1e-9);
            Assert.AreEqual(1.0, PriceRules.ReputationMultiplier(Factor(20f), Average, 0f), 1e-9, "weight 0 ignores reputation");
        }
    }
}
