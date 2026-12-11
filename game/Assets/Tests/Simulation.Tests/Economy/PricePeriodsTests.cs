using System;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>The price period of a date (lift-pass-periods spec; game-play-lift-pass-types-periods task 1.2).</summary>
    public sealed class PricePeriodsTests
    {
        [TestCase(2026, 12, 28, PricePeriod.Peak)]
        [TestCase(2027, 1, 12, PricePeriod.Low)]
        [TestCase(2027, 3, 15, PricePeriod.Standard)]
        [TestCase(2028, 4, 20, PricePeriod.Peak)] // Easter Sunday 2028 is 16 April: the Easter weeks win over closing
        [TestCase(2027, 4, 25, PricePeriod.Low)]
        [TestCase(2026, 11, 1, PricePeriod.Low)]
        [TestCase(2026, 12, 19, PricePeriod.Low)]
        [TestCase(2026, 12, 20, PricePeriod.Peak)]
        [TestCase(2027, 1, 6, PricePeriod.Peak)]
        [TestCase(2027, 2, 1, PricePeriod.Peak)]
        [TestCase(2027, 3, 10, PricePeriod.Peak)]
        public void Dates_FallInTheirPeriod(int year, int month, int day, PricePeriod expected)
        {
            Assert.AreEqual(expected, PricePeriods.Of(new DateTime(year, month, day)));
        }

        [Test]
        public void EasterSunday2028_Is16April()
        {
            Assert.AreEqual(new DateTime(2028, 4, 16), SeasonDemand.EasterSunday(2028));
        }

        [Test]
        public void Until_GivesTheLastDayOfThePeriod()
        {
            Assert.AreEqual(new DateTime(2027, 1, 31), PricePeriods.Until(new DateTime(2027, 1, 12)));
            Assert.AreEqual(new DateTime(2027, 1, 6), PricePeriods.Until(new DateTime(2026, 12, 28)));
            Assert.AreEqual(new DateTime(2026, 12, 19), PricePeriods.Until(new DateTime(2026, 11, 5)));
        }

        [Test]
        public void DemandPreview_IsTheBaseDemandRangeOfThePhases()
        {
            Assert.AreEqual((0.8f, 1f), PricePeriods.DemandOf(PricePeriod.Peak));
            Assert.AreEqual((0.6f, 0.6f), PricePeriods.DemandOf(PricePeriod.Standard));
            Assert.AreEqual((0.25f, 0.5f), PricePeriods.DemandOf(PricePeriod.Low));
            Assert.AreEqual("80–100 % of peak demand", PricePeriods.DemandText(PricePeriod.Peak));
            Assert.AreEqual("60 % of peak demand", PricePeriods.DemandText(PricePeriod.Standard));
        }

        [Test]
        public void SeasonDemand_UsesTheSamePhases()
        {
            Assert.AreEqual(1f, SeasonDemand.On(new DateTime(2026, 12, 28)));
            Assert.AreEqual(0.5f, SeasonDemand.On(new DateTime(2027, 1, 12)));
            Assert.AreEqual(0.6f, SeasonDemand.On(new DateTime(2027, 3, 15)));
            Assert.AreEqual(0.8f, SeasonDemand.On(new DateTime(2028, 4, 20)));
            Assert.AreEqual(0.25f, SeasonDemand.On(new DateTime(2027, 4, 25)));
            Assert.AreEqual(0f, SeasonDemand.On(new DateTime(2027, 6, 1)));
        }
    }
}
