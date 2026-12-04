using Mogul.Simulation.Economy.ResortValue;
using NUnit.Framework;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>The 21 segments, their shares and traits (resort-value spec "Visitor segments"; game-resort-value task 2.1).</summary>
    public sealed class SegmentTableTests
    {
        private static readonly SegmentTable Table = new SegmentTable(ResortValueTuning.CreateDefault());

        [Test]
        public void Shares_SumToOne_With21Segments()
        {
            Assert.AreEqual(21, Table.Segments.Count);
            var sum = 0.0;
            foreach (var s in Table.Segments)
            {
                sum += s.Share;
            }

            Assert.AreEqual(1.0, sum, 1e-5);
        }

        [Test]
        public void Freeriders_AreFivePercent_AndTheLastSegment()
        {
            var last = Table[20];
            Assert.IsTrue(last.IsFreerider);
            Assert.AreEqual(VisitorBudget.Standard, last.Budget);
            Assert.AreEqual(0.05f, last.Share, 1e-6f);
            Assert.AreEqual(0.05f, Table.SkillShare(SkillProfile.Freerider), 1e-6f);
        }

        [Test]
        public void AdvancedAndExpertShares_ShrinkByThreeAndTwoPercent()
        {
            Assert.AreEqual(0.22f - 0.03f, Table.SkillShare(SkillProfile.Advanced), 1e-5f);
            Assert.AreEqual(0.08f - 0.02f, Table.SkillShare(SkillProfile.Expert), 1e-5f);
            Assert.AreEqual(0.40f, Table.SkillShare(SkillProfile.Intermediate), 1e-5f);
        }

        [Test]
        public void Traits_DoubleBeginnerServices_AndRaiseEconomyValueAndPremiumExpectations()
        {
            var beginnerStandard = 1;   // beginner × standard
            var intermediateEconomy = 8;
            var intermediateLuxury = 11;
            Assert.AreEqual(0.12f, Table.Weight(beginnerStandard, ResortFactor.Services), 1e-6f);
            Assert.AreEqual(0.06f, Table.Weight(intermediateLuxury, ResortFactor.Services), 1e-6f);
            Assert.AreEqual(0.15f, Table.Weight(intermediateEconomy, ResortFactor.ValueForMoney), 1e-6f);
            Assert.AreEqual(70f, Table.Expectation(intermediateLuxury, ResortFactor.LiftService));
            Assert.AreEqual(50f, Table.Expectation(intermediateLuxury, ResortFactor.Terrain));
            Assert.AreEqual(60f, Table.Expectation(intermediateLuxury - 1, ResortFactor.Accommodation));
        }
    }
}
