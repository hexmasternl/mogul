using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>Segment appeal: renormalisation, asymmetry, rescaling and the essential cap (resort-value.md §4; task 4.1).</summary>
    public sealed class SegmentAppealTests
    {
        private static readonly ResortValueTuning T = Factors.Tuning;
        private static readonly SegmentTable Table = Factors.Table;

        private static bool[] All() => new[] { true, true, true, true, true, true, true, true };

        private static float[] Scores(float value) => new[] { value, value, value, value, value, value, value, value };

        [Test]
        public void AShortfall_CostsMoreThanAnEqualSurplus()
        {
            var premium = Factors.Segment(SkillProfile.Intermediate, VisitorBudget.Premium).Index;
            Assert.AreEqual(60f, Table.Expectation(premium, ResortFactor.FoodAndDrink));
            var scores = Scores(70f);
            scores[(int)ResortFactor.FoodAndDrink] = 60f;
            var at60 = SegmentAppealCalculator.Appeal(Table, premium, scores, All(), T);
            scores[(int)ResortFactor.FoodAndDrink] = 40f;
            var at40 = SegmentAppealCalculator.Appeal(Table, premium, scores, All(), T);
            scores[(int)ResortFactor.FoodAndDrink] = 80f;
            var at80 = SegmentAppealCalculator.Appeal(Table, premium, scores, All(), T);
            Assert.Greater(at60 - at40, at80 - at60);
            Assert.Greater(at80, at60);
        }

        [Test]
        public void AnAllHundredResort_GivesHundred_ForEverySegment()
        {
            for (var s = 0; s < SegmentTable.SegmentCount; s++)
            {
                Assert.AreEqual(100f, SegmentAppealCalculator.Appeal(Table, s, Scores(100f), All(), T), 1e-3f);
            }
        }

        [Test]
        public void NoLifts_WithExcellentExtras_StaysBelowTwenty()
        {
            var scores = Scores(100f);
            scores[(int)ResortFactor.LiftService] = 0f;
            for (var s = 0; s < SegmentTable.SegmentCount; s++)
            {
                Assert.LessOrEqual(SegmentAppealCalculator.Appeal(Table, s, scores, All(), T), 15f);
            }
        }

        [Test]
        public void UnavailableFactors_AreExcluded_NotCountedAsZero()
        {
            var seg = Factors.Segment(SkillProfile.Intermediate).Index;
            var scores = Scores(80f);
            var some = new bool[8];
            some[(int)ResortFactor.LiftService] = true;
            some[(int)ResortFactor.Accommodation] = true;
            var withTwo = SegmentAppealCalculator.Appeal(Table, seg, scores, some, T);
            Assert.AreEqual(SegmentAppealCalculator.Appeal(Table, seg, scores, All(), T), withTwo, 1e-3f, "80 everywhere is 80 however many factors count");
            scores[(int)ResortFactor.FoodAndDrink] = 0f; // not available, so its 0 must not matter
            Assert.AreEqual(withTwo, SegmentAppealCalculator.Appeal(Table, seg, scores, some, T), 1e-4f);
            Assert.AreEqual(0f, SegmentAppealCalculator.Appeal(Table, seg, scores, new bool[8], T));
        }

        [Test]
        public void TheEssentialCap_IsBookedOnTheLowestEssential()
        {
            var seg = Factors.Segment(SkillProfile.Novice).Index;
            var scores = Scores(100f);
            scores[(int)ResortFactor.Terrain] = 40f;
            var costs = new float[8];
            var appeal = SegmentAppealCalculator.Appeal(Table, seg, scores, All(), T, costs);
            Assert.AreEqual(55f, appeal, 1e-3f);
            Assert.Greater(costs[(int)ResortFactor.Terrain], 0f);
            Assert.AreEqual(0f, costs[(int)ResortFactor.LiftService]);
        }
    }
}
