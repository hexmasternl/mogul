using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>Resort value, bands, stars and reasons, with the doc's worked examples (resort-value.md §5, §9; tasks 1.1, 4.2).</summary>
    public sealed class ResortValueCalculatorTests
    {
        private static ResortValueCalculator Calculator(params IResortFactorProvider[] providers)
        {
            var c = new ResortValueCalculator(Factors.Tuning);
            foreach (var p in providers)
            {
                c.Register(p);
            }

            return c;
        }

        private static ResortValueCalculator WithPistes(FixedPistes pistes) => Calculator(
            new TerrainProvider(pistes), new PisteQualityProvider(pistes), new SnowConditionsProvider(pistes),
            new LiftServiceProvider(new FixedLifts(4800f, 0.9f)), new AccommodationProvider(new FixedBeds(400, 100)));

        [TestCase(72f, ValueBand.VeryGood, 4, "Very good")]
        [TestCase(19.9f, ValueBand.Poor, 1, "Poor")]
        [TestCase(20f, ValueBand.Fair, 2, "Fair")]
        [TestCase(59.9f, ValueBand.Good, 3, "Good")]
        [TestCase(80f, ValueBand.Excellent, 5, "Excellent")]
        public void Bands_FollowTheDoc(float value, ValueBand band, int stars, string label)
        {
            var b = ResortValueCalculator.BandOf(value, Factors.Tuning);
            Assert.AreEqual(band, b);
            Assert.AreEqual(stars, (int)b + 1);
            Assert.AreEqual(label, ResortValueCalculator.LabelOf(b));
        }

        [Test]
        public void WorkedExampleA_OneTowLiftStarter()
        {
            var result = Calculator(new LiftServiceProvider(new FixedLifts(3600f * 2.5f / 14f, 0.6f)),
                new AccommodationProvider(new FixedBeds(0, 0)), new ServicesProvider(new FixedServices(new ServiceChecklist(0, 0, false)))).Compute(270f);
            Assert.AreEqual(44.33f, result.Value, 0.05f);
            Assert.AreEqual(ValueBand.Good, result.Band);
            Assert.AreEqual(3, result.Stars);
            Assert.AreEqual(46.08f, result.Appeal(Factors.Segment(SkillProfile.Intermediate).Index), 0.05f);
            Assert.AreEqual(38.8f, result.Appeal(Factors.Segment(SkillProfile.Beginner).Index), 0.05f);
            Assert.AreEqual(2, result.Reasons.Count);
            Assert.AreEqual("No beds: standard guests cannot stay overnight", result.Reasons[0].Text);
            Assert.AreEqual(16.67f, result.Reasons[0].Cost, 0.05f);
            Assert.AreEqual("Missing services for intermediates (ski school, first aid)", result.Reasons[1].Text);
            Assert.IsFalse(result.IsAvailable(ResortFactor.FoodAndDrink));
            Assert.AreEqual(0f, result.Score(ResortFactor.FoodAndDrink));
        }

        [Test]
        public void WorkedExampleB_MidSizeResortWithoutGreenPistes()
        {
            var pistes = PisteAndServiceFactorTests.ExampleB();
            var lifts = new FixedLifts(4800f, 0.9f);
            var result = Calculator(new TerrainProvider(pistes), new PisteQualityProvider(pistes), new SnowConditionsProvider(pistes),
                new LiftServiceProvider(lifts), new AccommodationProvider(new FixedBeds(400, 100)), new FoodAndDrinkProvider(new FixedSeats(300, 100)),
                new ServicesProvider(new FixedServices(new ServiceChecklist(1, 1, true))), new ValueForMoneyProvider(pistes, lifts, new FixedPrice(30))).Compute(950f);
            Assert.AreEqual(66.19f, result.Value, 0.05f);
            Assert.AreEqual(4, result.Stars);
            Assert.AreEqual(15f, result.Appeal(0), 0.01f);
            Assert.AreEqual(56f, result.Appeal(Factors.Segment(SkillProfile.Novice).Index), 0.05f);
            Assert.AreEqual(82.73f, result.Appeal(20), 0.05f);
            Assert.AreEqual("No suitable pistes for beginners", result.Reasons[0].Text);
            Assert.AreEqual(19.51f, result.Reasons[0].Cost, 0.05f);
            Assert.AreEqual(SkillProfile.Novice, result.Reasons[0].Segment.Skill);
            Assert.AreEqual(ResortFactor.SnowConditions, result.Reasons[1].Factor);
            Assert.AreEqual(ResortFactor.PisteQuality, result.Reasons[2].Factor);
        }

        [Test]
        public void OnlyRedAndBlackPistes_GiveABeginnerTerrainReason()
        {
            var result = WithPistes(new FixedPistes(new PisteInfo(3000f, PisteColour.Red), new PisteInfo(3000f, PisteColour.Black))).Compute(950f);
            var found = false;
            foreach (var r in result.Reasons)
            {
                found |= r.Factor == ResortFactor.Terrain && r.Text.Contains("beginners");
            }

            Assert.IsTrue(found, string.Join(" | ", result.Reasons));
        }

        [Test]
        public void BlackOnlyTerrain_RatesExpertsAtLeastAsHighAsBeginners_AndGreenPistesSuitBeginners()
        {
            var black = WithPistes(new FixedPistes(new PisteInfo(5000f, PisteColour.Black))).Compute(950f);
            var green = WithPistes(new FixedPistes(new PisteInfo(5000f, PisteColour.Green))).Compute(950f);
            var beginner = Factors.Segment(SkillProfile.Beginner).Index;
            var expert = Factors.Segment(SkillProfile.Expert).Index;
            Assert.Greater(black.Appeal(expert), black.Appeal(beginner));
            Assert.Greater(green.Appeal(beginner), black.Appeal(beginner));
            Assert.GreaterOrEqual(black.Appeal(expert), green.Appeal(expert) - 1e-4f);
        }

        [Test]
        public void TheValue_FromAvailableFactorsOnly_IsUnchangedByAnUnavailableProvider()
        {
            var a = Calculator(new LiftServiceProvider(new FixedLifts(900f, 0.6f)), new AccommodationProvider(new FixedBeds(100, 0))).Compute(400f);
            var b = Calculator(new LiftServiceProvider(new FixedLifts(900f, 0.6f)), new AccommodationProvider(new FixedBeds(100, 0)),
                new FoodAndDrinkProvider(null)).Compute(400f);
            Assert.IsFalse(b.IsAvailable(ResortFactor.FoodAndDrink));
            Assert.AreEqual(a.Value, b.Value);
        }

        [Test]
        public void NoLifts_WithExcellentExtras_GivesAValueBelowTwenty()
        {
            var result = Calculator(new LiftServiceProvider(new FixedLifts(0f, 0f)), new AccommodationProvider(new FixedBeds(5000, 5000)),
                new FoodAndDrinkProvider(new FixedSeats(5000, 5000)), new ServicesProvider(new FixedServices(new ServiceChecklist(2, 5, true)))).Compute(400f);
            Assert.Less(result.Value, 20f);
            Assert.AreEqual("No lifts yet: nobody can get up the mountain", result.Reasons[0].Text);
        }
    }
}
