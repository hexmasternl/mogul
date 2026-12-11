using System;
using Mogul.Simulation.Economy;
using NUnit.Framework;

namespace Mogul.Tests.Economy
{
    /// <summary>The balance file model and parser (game-economy-balance-parameters task 1.1).</summary>
    public sealed class BalanceFileTests
    {
        /// <summary>A small but complete balance file.</summary>
        internal const string Sample = @"{
  ""version"": 1,
  ""start"": { ""balanceTaler"": 1500000 },
  ""rounding"": { ""steps"": [ { ""from"": 100000, ""step"": 1000 }, { ""from"": 1000, ""step"": 100 }, { ""from"": 0, ""step"": 10 } ] },
  ""lifts"": { ""lift.tow.tbar"": { ""stationTaler"": 100000, ""perMetreTaler"": 250, ""runningPerHourTaler"": 40 } },
  ""buildings"": { ""parking-lot"": { ""buildTaler"": 40000, ""runningPerHourTaler"": 8 } },
  ""options"": { ""sauna"": { ""buildTaler"": 60000, ""runningPerDayTaler"": 120 } },
  ""terrain"": { ""perTreeTaler"": 150, ""perRockTaler"": 600, ""perCubicMetreTaler"": 8, ""perSquareMetreTaler"": 2, ""perSlopeMetreTaler"": 20 },
  ""areas"": { ""lower-slopes"": { ""landTaler"": 750000 } },
  ""research"": { ""monthlyTaler"": { ""none"": 0, ""low"": 20000, ""medium"": 50000, ""high"": 120000 }, ""talerPerPoint"": 1000 },
  ""staff"": { ""mechanicWagePerDayTaler"": 230, ""instructorWagePerDayTaler"": 190, ""winchGroomerConversionTaler"": 40000 },
  ""inspections"": { ""t-bar"": 2500 },
  ""visitors"": { ""toleranceMin"": 0.85, ""toleranceMax"": 1.25, ""rentalExpectedTaler"": 30, ""shopSaleChance"": 0.6, ""shopSaleMinTaler"": 10,
    ""shopSaleMaxTaler"": 80, ""shopMargin"": 0.25, ""lockerExpectedTaler"": 8, ""kidsGroupLessonValueTaler"": 50,
    ""adultGroupLessonValueTaler"": 60, ""privateLessonValueTaler"": 180, ""priceReputationWeight"": 0.1 },
  ""accommodation"": { ""nightlyValuePerGuest"": { ""hotel"": { ""1"": 35, ""2"": 50 } } },
  ""parking"": { ""types"": { ""parking-lot"": { ""baseTaler"": 0, ""perSpaceTaler"": 670, ""runningPerSpacePerHourTaler"": 0.135 } },
    ""fee"": { ""default"": 2, ""min"": 0, ""max"": 50 }, ""willingness"": [ { ""lifts"": 1, ""taler"": 3 } ], ""tooExpensiveWarning"": { ""threshold"": 10, ""periodDays"": 1 } },
  ""playerPrices"": {
    ""liftPasses"": { ""pass-1d"": 45, ""pass-3d"": 120, ""min"": 0, ""max"": 999 },
    ""rental"": { ""default"": 25, ""min"": 0, ""max"": 999 },
    ""nightly"": { ""min"": 0, ""max"": 9999 },
    ""lockers"": { ""default"": 5, ""min"": 0, ""max"": 99 },
    ""lessons"": { ""kidsGroup"": 45, ""adultGroup"": 55, ""private"": 160, ""min"": 0, ""max"": 999 },
    ""pricePeriods"": { ""default"": 100, ""min"": 50, ""max"": 200, ""step"": 5 }
  },
  ""seasonPasses"": { ""localBuyersBase"": 40, ""fullAcceptanceRatio"": 8, ""zeroAcceptanceRatio"": 16, ""weekdayVisitRate"": 0.1, ""weekendVisitRate"": 0.35
  },
  ""bank"": { ""starterCreditTaler"": 500000, ""collateralShare"": 0.5, ""profitMultiple"": 6, ""amountStepTaler"": 50000, ""maxVoluntaryLoans"": 3,
    ""termRatesBp"": { ""1"": 500, ""2"": 550, ""3"": 600, ""5"": 700 }, ""earlyRepaymentFeeBp"": 0, ""overdraftRateBp"": 1800, ""rescueExtraBp"": 600,
    ""rescueTermSeasons"": 2, ""rescueTopUpTaler"": 100000, ""administrationRateBp"": 1500, ""administrationTermSeasons"": 5, ""forcedLoanDay"": 30,
    ""secondWarningDay"": 20, ""bankruptcyWarningDays"": 30, ""finalWarningDaysLeft"": 10, ""creditRoundingTaler"": 10000 }
}";

        [Test]
        public void Parse_ReadsEverySection()
        {
            var b = BalanceFile.Parse(Sample);
            Assert.AreEqual(1, b.Version);
            Assert.AreEqual(1_500_000L, b.Start.BalanceTaler);
            Assert.AreEqual(3, b.RoundingSteps.Count);
            Assert.AreEqual(100_000L, b.RoundingSteps[0].FromTaler);
            Assert.AreEqual(1_000L, b.RoundingSteps[0].StepTaler);
            Assert.AreEqual(100_000L, b.Lifts["lift.tow.tbar"].StationTaler);
            Assert.AreEqual(250L, b.Lifts["lift.tow.tbar"].PerMetreTaler);
            Assert.AreEqual(40L, b.Lifts["lift.tow.tbar"].RunningPerHourTaler);
            Assert.AreEqual(40_000L, b.Buildings["parking-lot"].BuildTaler);
            Assert.AreEqual(120L, b.Option("sauna").RunningPerDayTaler);
            Assert.AreEqual(150L, b.Terrain.PerTreeTaler);
            Assert.AreEqual(20L, b.Terrain.PerSlopeMetreTaler);
            Assert.IsTrue(b.TryGetLandTaler("lower-slopes", out var land));
            Assert.AreEqual(750_000L, land);
            Assert.AreEqual(50_000L, b.Research.MediumTaler);
            Assert.AreEqual(1000.0, b.Research.TalerPerPoint);
            Assert.AreEqual(230L, b.Staff.MechanicWagePerDayTaler);
            Assert.AreEqual(0.85f, b.Visitors.ToleranceMin, 1e-6f);
            Assert.AreEqual(0.25f, b.Visitors.ShopMargin, 1e-6f);
            Assert.AreEqual(45, b.PlayerPrices.LiftPassDefault("pass-1d"));
            Assert.AreEqual(2, b.PlayerPrices.LiftPassDefaults.Count);
            Assert.AreEqual(999, b.PlayerPrices.LiftPassMax);
            Assert.AreEqual(25, b.PlayerPrices.Rental.DefaultTaler);
            Assert.AreEqual(9999, b.PlayerPrices.NightlyMax);
        }

        [Test]
        public void Parse_BuildsThePriceList()
        {
            var prices = BalanceFile.Parse(Sample).Prices;
            Assert.AreEqual(250L, prices.Lift("lift.tow.tbar").PerMetreTaler);
            Assert.AreEqual(150L, prices.PerTreeTaler);
            Assert.AreEqual(20L, prices.PerSlopeMetreTaler);
        }

        [Test]
        public void Parse_MissingSection_NamesItsPath()
        {
            var json = Sample.Replace(@"""staff"": { ""mechanicWagePerDayTaler"": 230, ""instructorWagePerDayTaler"": 190, ""winchGroomerConversionTaler"": 40000 },", string.Empty);
            var e = Assert.Throws<FormatException>(() => BalanceFile.Parse(json));
            StringAssert.Contains("'staff'", e.Message);
        }

        [Test]
        public void Parse_MissingValue_NamesItsPath()
        {
            var json = Sample.Replace(@"""stationTaler"": 100000, ", string.Empty);
            var e = Assert.Throws<FormatException>(() => BalanceFile.Parse(json));
            StringAssert.Contains("lifts['lift.tow.tbar'].stationTaler", e.Message);
        }

        /// <summary>bank-loans "Bank tuning in the balance file" (game-play-bank-loans 2.1): the section is read with its defaults.</summary>
        [Test]
        public void Parse_ReadsTheBankSection()
        {
            var bank = BalanceFile.Parse(Sample).Bank;
            Assert.AreEqual(500_000L, bank.StarterCreditTaler);
            Assert.AreEqual(0.5, bank.CollateralShare);
            Assert.AreEqual(4, bank.TermRatesBp.Count);
            Assert.AreEqual(700, bank.TermRatesBp[5]);
            Assert.AreEqual(1150, bank.RescueRateBp);
            Assert.IsEmpty(bank.Problems());
            var tuned = BalanceFile.Parse(Sample.Replace(@"""starterCreditTaler"": 500000", @"""starterCreditTaler"": 800000")).Bank;
            Assert.AreEqual(800_000L, tuned.StarterCreditTaler);
        }

        /// <summary>A missing bank key fails the balance file check (game-play-bank-loans 2.1).</summary>
        [Test]
        public void Parse_MissingBankValue_NamesItsPath()
        {
            var e = Assert.Throws<FormatException>(() => BalanceFile.Parse(Sample.Replace(@"""overdraftRateBp"": 1800, ", string.Empty)));
            StringAssert.Contains("bank.overdraftRateBp", e.Message);
        }

        /// <summary>An invalid bank value is reported by the check (game-play-bank-loans 2.1).</summary>
        [Test]
        public void Check_InvalidBankValue_IsReported()
        {
            var problems = BalanceValidator.Check(BalanceFile.Parse(Sample.Replace(@"""rescueTermSeasons"": 2", @"""rescueTermSeasons"": 4")));
            Assert.IsTrue(System.Linq.Enumerable.Any(problems, p => p.Contains("bank.rescueTermSeasons")), string.Join("\n", problems));
        }

        [Test]
        public void Parse_NotJson_IsAFormatError()
        {
            Assert.Throws<FormatException>(() => BalanceFile.Parse("{ nope"));
        }
    }
}
