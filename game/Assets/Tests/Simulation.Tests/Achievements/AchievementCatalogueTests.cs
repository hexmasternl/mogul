using System.Linq;
using Mogul.Simulation.Achievements;
using NUnit.Framework;

namespace Mogul.Tests.Achievements
{
    /// <summary>The achievement catalogue (game-play-achievements task 1.1; achievements "Achievement definitions", "Catalogue is checked").</summary>
    public sealed class AchievementCatalogueTests
    {
        [Test]
        public void TheShippedCatalogue_HasNoProblems()
        {
            CollectionAssert.IsEmpty(AchievementCatalogue.Check(AchievementCatalogue.All));
        }

        [Test]
        public void TheCatalogue_HoldsAtLeast20_AndAtLeastTwoHidden()
        {
            Assert.GreaterOrEqual(AchievementCatalogue.All.Count, 20);
            Assert.GreaterOrEqual(AchievementCatalogue.All.Count(a => a.Hidden), 2);
        }

        [Test]
        public void EveryRow_HasAKebabCaseId_TextAnIcon_AndATargetOfAtLeastOne()
        {
            foreach (var a in AchievementCatalogue.All)
            {
                Assert.IsTrue(AchievementCatalogue.IsKebabCase(a.Id), a.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(a.Name), a.Id);
                Assert.IsFalse(string.IsNullOrWhiteSpace(a.Description), a.Id);
                Assert.IsTrue(AchievementCatalogue.IsKebabCase(a.IconId), a.Id + " icon");
                Assert.GreaterOrEqual(a.Target, 1, a.Id);
                Assert.IsTrue(System.Enum.IsDefined(typeof(AchievementMetric), a.Metric), a.Id);
            }
        }

        [Test]
        public void Season10000_IsCounted_WithATargetOf10000()
        {
            var a = AchievementCatalogue.Find(AchievementCatalogue.Season10000Id);
            Assert.AreEqual(10_000, a.Target);
            Assert.IsTrue(a.IsCounted);
            Assert.IsFalse(AchievementCatalogue.Find(AchievementCatalogue.FirstLiftId).IsCounted);
        }

        [Test]
        public void SeasonEndChecks_AreMarkedSeasonEnd()
        {
            Assert.IsTrue(AchievementCatalogue.Find(AchievementCatalogue.NoBreakdownsId).IsSeasonEnd);
            Assert.IsTrue(AchievementCatalogue.Find(AchievementCatalogue.ProfitableSeasonId).IsSeasonEnd);
            Assert.IsTrue(AchievementCatalogue.Find(AchievementCatalogue.ComebackId).IsSeasonEnd);
            Assert.IsFalse(AchievementCatalogue.Find(AchievementCatalogue.Lifts10Id).IsSeasonEnd);
        }

        [Test]
        public void ADuplicateId_FailsTheCheck()
        {
            var catalogue = AchievementCatalogue.All.Append(new AchievementDefinition(AchievementCatalogue.FirstLiftId, "Again", "Twice.", AchievementMetric.Lifts, 1));
            var problems = AchievementCatalogue.Check(catalogue);
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("first-lift", problems[0]);
        }

        [Test]
        public void ABadId_AnUnknownMetric_AndAZeroTarget_FailTheCheck()
        {
            var problems = AchievementCatalogue.Check(new[]
            {
                new AchievementDefinition("First_Lift", "A", "A.", AchievementMetric.Lifts, 1),
                new AchievementDefinition("unknown-metric", "B", "B.", (AchievementMetric)999, 1),
                new AchievementDefinition("zero-target", "C", "C.", AchievementMetric.Lifts, 0),
            });
            Assert.AreEqual(3, problems.Count);
            StringAssert.Contains("First_Lift", problems[0]);
            StringAssert.Contains("unknown-metric", problems[1]);
            StringAssert.Contains("zero-target", problems[2]);
        }
    }
}
