using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>Accommodation (resort-value.md §3; game-resort-value task 3.3).</summary>
    public sealed class AccommodationFactorTests
    {
        [Test]
        public void NoBeds_ScoresZero_ButIsAvailable()
        {
            var provider = new AccommodationProvider(new ApartmentBedSource(new ApartmentRegistry()));
            Assert.IsTrue(provider.IsAvailable);
            Assert.AreEqual(0f, Factors.Score(provider, 270f, Factors.Segment(SkillProfile.Intermediate)));
        }

        [Test]
        public void EnoughFittingBeds_ScoreHundred()
        {
            // D = 1000: stay demand 500, regular class 350, luxurious class 150; 120 % of the stay demand.
            var provider = new AccommodationProvider(new FixedBeds(420, 180));
            Assert.AreEqual(100f, Factors.Score(provider, 1000f, Factors.Segment(SkillProfile.Novice, VisitorBudget.Economy)), 1e-3f);
            Assert.AreEqual(100f, provider.Score(Factors.Segment(SkillProfile.Novice, VisitorBudget.Luxury)), 1e-3f);
        }

        [Test]
        public void ABudgetMismatch_LowersOnlyTheUnservedBudgets()
        {
            // Same 600 beds, all regular: luxury guests find nothing fitting.
            var provider = new AccommodationProvider(new FixedBeds(600, 0));
            var economy = Factors.Score(provider, 1000f, Factors.Segment(SkillProfile.Novice, VisitorBudget.Economy));
            var luxury = provider.Score(Factors.Segment(SkillProfile.Novice, VisitorBudget.Luxury));
            Assert.AreEqual(100f, economy, 1e-3f);
            Assert.AreEqual(60f, luxury, 1e-3f); // 0.6 × 100 + 0.4 × 0
        }

        [Test]
        public void TheExampleResort_MatchesTheDoc()
        {
            var provider = new AccommodationProvider(new FixedBeds(400, 100));
            Assert.AreEqual(91.16f, Factors.Score(provider, 950f, Factors.Segment(SkillProfile.Intermediate, VisitorBudget.Standard)), 0.01f);
            Assert.AreEqual(79.23f, provider.Score(Factors.Segment(SkillProfile.Intermediate, VisitorBudget.Premium)), 0.01f);
        }
    }
}
