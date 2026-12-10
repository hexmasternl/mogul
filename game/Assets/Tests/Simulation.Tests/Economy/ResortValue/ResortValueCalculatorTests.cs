using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Progression;
using Mogul.Simulation.Research;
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

        /// <summary>
        /// Worked example A (resort-value.md §9): one Button lift at its nominal capacity in a new game (the research
        /// start set: drag lifts and fixed chairs, so relative comfort 0.6 ÷ 0.8), no slopes, beds, seats, services or
        /// parking; reputation 20, so D = 270.
        /// </summary>
        internal static ResortValueResult ExampleA()
        {
            var features = FeatureResearch.StartingSet(new ResearchSystem());
            var availability = new FeatureAvailability(features);
            var pistes = new FixedPistes();
            var lifts = new FixedLifts(3600f * 2.5f / 14f, 0.6f);
            return Calculator(new TerrainProvider(pistes, availability), new LiftServiceProvider(lifts, null, availability),
                new AccommodationProvider(new FixedBeds(0, 0), availability), new FoodAndDrinkProvider(new FixedSeats(0, 0), availability, id => new ResearchSystem().IsUnlocked(id)),
                new ServicesProvider(new FixedServices(new ServiceChecklist(0, 0, false, rentalExists: true, parkingExists: true)), availability),
                new ValueForMoneyProvider(pistes, lifts, new FixedPrice(30), availability)).Compute(270f);
        }

        /// <summary>
        /// Worked example B (resort-value.md §9): every feature available; 3 blue, 4 red and 1 black piste; lifts 4,800 pph
        /// at comfort 0.9; 400 regular apartment beds, a 50-room regular hotel (100 beds) and 100 luxurious beds; 300
        /// seats, a third on the mountain; ski school with instructors, first aid, a rental near the school and 8 parking
        /// lots (1,200 spaces); day pass Tl 30; reputation 50, so D = 500 × 0.9 + 600 = 1,050.
        /// </summary>
        internal static ResortValueResult ExampleB()
        {
            var pistes = PisteAndServiceFactorTests.ExampleB();
            var lifts = new FixedLifts(4800f, 0.9f);
            return Calculator(new TerrainProvider(pistes), new PisteQualityProvider(pistes), new SnowConditionsProvider(pistes),
                new LiftServiceProvider(lifts), new AccommodationProvider(new FixedBeds(500, 100)), new FoodAndDrinkProvider(new FixedSeats(300, 100)),
                new ServicesProvider(new FixedServices(new ServiceChecklist(1, 1, true, rentalExists: true, rental: true, parkingExists: true, parkingSpaces: 1200))),
                new ValueForMoneyProvider(pistes, lifts, new FixedPrice(30))).Compute(1050f);
        }

        [Test]
        public void WorkedExampleA_OneTowLiftStarterWithoutSlopes()
        {
            var result = ExampleA();
            Assert.AreEqual(75.25f, result.Score(ResortFactor.LiftService), 0.01f, "79.2 × (0.8 + 0.2 × 0.75)");
            Assert.IsTrue(result.IsAvailable(ResortFactor.Terrain));
            Assert.AreEqual(0f, result.Score(ResortFactor.Terrain));
            Assert.IsTrue(result.IsAvailable(ResortFactor.FoodAndDrink));
            Assert.IsTrue(result.IsAvailable(ResortFactor.ValueForMoney));
            Assert.IsFalse(result.IsAvailable(ResortFactor.PisteQuality));
            Assert.IsFalse(result.IsAvailable(ResortFactor.SnowConditions));
            Assert.AreEqual(15f, result.Value, 0.01f, "the Terrain essential caps every segment at 0 + 15");
            Assert.AreEqual(ValueBand.Poor, result.Band);
            Assert.AreEqual(1, result.Stars);
            Assert.AreEqual(3, result.Reasons.Count);
            Assert.AreEqual("No suitable pistes for beginners, novices, intermediates, advanced skiers, experts and freeriders", result.Reasons[0].Text);
            Assert.AreEqual(23.77f, result.Reasons[0].Cost, 0.05f);
            Assert.AreEqual("No pistes for intermediates, so lift passes are not worth their price", result.Reasons[1].Text);
            Assert.AreEqual(9.56f, result.Reasons[1].Cost, 0.05f);
            Assert.AreEqual("Not enough places to eat and drink for standard guests", result.Reasons[2].Text);
            Assert.AreEqual(9.19f, result.Reasons[2].Cost, 0.05f);
        }

        [Test]
        public void WorkedExampleB_MidSizeResortWithHotelBeds()
        {
            var result = ExampleB();
            var standard = Factors.Segment(SkillProfile.Intermediate, VisitorBudget.Standard).Index;
            var premium = Factors.Segment(SkillProfile.Intermediate, VisitorBudget.Premium).Index;
            Assert.AreEqual(98f, result.Score(ResortFactor.LiftService), 0.01f);
            Assert.AreEqual(71.63f, result.Score(ResortFactor.FoodAndDrink), 0.01f);
            Assert.AreEqual(96.57f, result.Score(ResortFactor.Accommodation, standard), 0.01f);
            Assert.AreEqual(81.97f, result.Score(ResortFactor.Accommodation, premium), 0.01f);
            Assert.AreEqual(98.10f, result.Score(ResortFactor.Services, standard), 0.01f);
            Assert.AreEqual(98.57f, result.Score(ResortFactor.Services, Factors.Segment(SkillProfile.Beginner).Index), 0.01f);
            Assert.AreEqual(66.19f, result.Value, 0.05f);
            Assert.AreEqual(4, result.Stars);
            Assert.AreEqual(15f, result.Appeal(0), 0.01f);
            Assert.AreEqual(56f, result.Appeal(Factors.Segment(SkillProfile.Novice).Index), 0.05f);
            Assert.AreEqual(74.33f, result.Appeal(standard), 0.05f);
            Assert.AreEqual(82.73f, result.Appeal(20), 0.05f);
            Assert.AreEqual("No suitable pistes for beginners", result.Reasons[0].Text);
            Assert.AreEqual(19.12f, result.Reasons[0].Cost, 0.05f);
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
