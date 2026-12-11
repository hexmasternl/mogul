using System.Linq;
using Mogul.Simulation.Accommodation.Lodging;
using Mogul.Simulation.Accommodation.Options;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using UnityEngine;

namespace Mogul.Tests.Economy
{
    /// <summary>
    /// balance-parameters "Accommodation price targets" and "New resorts can let their beds", read from the shipped file
    /// (game-economy-accommodation-income tasks 5.1–5.3).
    /// </summary>
    public sealed class AccommodationBalanceTargetTests
    {
        private static BalanceParameters Shipped() => BalanceFile.Parse(BalanceValidatorTests.ShippedJson());

        // --- 5.1 Accommodation price targets -------------------------------------------------------------------------

        [Test]
        public void ChaletAnchors_LieInTheirRanges()
        {
            var v = Shipped().NightlyValues;
            Assert.That(v.PerGuest(NightlyValueTables.ChaletSmall, 2), Is.InRange(35.0, 45.0), "bare Small chalet");
            Assert.That(v.PerGuest(NightlyValueTables.ChaletSmall, 5), Is.InRange(70.0, 90.0), "built-out Small chalet");
            Assert.That(v.PerGuest(NightlyValueTables.ChaletLarge, 5), Is.InRange(180.0, 220.0), "5-star Large chalet");
        }

        [Test]
        public void TypeOrder_ByTopValue()
        {
            var v = Shipped().NightlyValues;
            var chalet = new[] { NightlyValueTables.ChaletSmall, NightlyValueTables.ChaletMedium, NightlyValueTables.ChaletLarge }.Max(v.TopValue);
            Assert.Less(v.TopValue(NightlyValueTables.Hostel), v.TopValue(NightlyValueTables.Guesthouse), "hostel < guesthouse");
            Assert.Less(v.TopValue(NightlyValueTables.Guesthouse), v.TopValue(NightlyValueTables.Apartment), "guesthouse < apartment");
            Assert.Less(v.TopValue(NightlyValueTables.Apartment), v.TopValue(NightlyValueTables.Hotel), "apartment < hotel");
            Assert.Less(v.TopValue(NightlyValueTables.Hotel), chalet, "hotel < chalet");
        }

        [Test]
        public void MoreStars_NeverCostLess()
        {
            foreach (var pair in Shipped().NightlyValues.Tables)
            {
                long? previous = null;
                foreach (var star in pair.Value)
                {
                    if (previous.HasValue)
                    {
                        Assert.Greater(star.Value, previous.Value, $"{pair.Key} {star.Key} stars");
                    }

                    previous = star.Value;
                }
            }
        }

        // --- 5.2 New resorts can let their beds ----------------------------------------------------------------------

        /// <summary>
        /// The share of the tolerance range [min, max] that accepts a price equal to the nightly value at
        /// <paramref name="reputation"/>: a group accepts when tolerance ≥ 1 ÷ the price reputation multiplier.
        /// </summary>
        private static double AcceptingShare(BalanceParameters balance, float reputation)
        {
            var tuning = ResortValueTuning.CreateDefault();
            var multiplier = PriceRules.ReputationMultiplier(ReputationFactor.Of(reputation, tuning),
                ReputationFactor.Of(PriceRules.AverageReputation, tuning), balance.Visitors.PriceReputationWeight);
            double min = balance.Visitors.ToleranceMin, max = balance.Visitors.ToleranceMax;
            var threshold = 1.0 / multiplier;
            return Mathf.Clamp01((float)((max - threshold) / (max - min)));
        }

        [Test]
        public void StartReputation_AtLeast45PercentAccept()
        {
            var start = ResortValueTuning.CreateDefault().StartReputation;
            var share = AcceptingShare(Shipped(), start);
            Assert.GreaterOrEqual(share, 0.45, $"reputation {start}: {share:P1}");
        }

        [Test]
        public void AverageReputation_AtLeast55PercentAccept()
        {
            var share = AcceptingShare(Shipped(), 50f);
            Assert.GreaterOrEqual(share, 0.55, $"reputation 50: {share:P1}");
        }

        // --- 5.3 Full-house income vs. running cost (logged, no assertion) -------------------------------------------

        [Test]
        public void LogsFullHouseNightIncome_AgainstDailyRunningCost()
        {
            var balance = Shipped();
            var lines = new System.Text.StringBuilder("Lodging full-house night vs. daily running cost (game-economy-accommodation-income open question):\n");
            foreach (var design in LodgingCatalogue.All)
            {
                var low = StarRating.LowestStar(design.Type);
                var top = StarRating.TopStar(design.Type);
                var atLow = design.Guests * NightlyValue.PerGuest(balance, design.Type, design.Size, low);
                var atTop = design.Guests * NightlyValue.PerGuest(balance, design.Type, design.Size, top);
                var running = balance.Buildings.TryGetValue(design.Id, out var price) ? price.RunningPerHourTaler * 24 : 0;
                lines.AppendLine($"{design.Id}: {design.Guests} guests, full night Tl {atLow:0} ({low}★) – Tl {atTop:0} ({top}★), running Tl {running} a day");
            }

            Debug.Log(lines.ToString());
            Assert.Pass(lines.ToString());
        }
    }
}
