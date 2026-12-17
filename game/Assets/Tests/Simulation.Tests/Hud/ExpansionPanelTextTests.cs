using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Progression;
using Mogul.UI.Hud;
using NUnit.Framework;

namespace Mogul.Tests.Hud
{
    /// <summary>game-ui-expansion-requirement-help: the Expansion panel's reason and context texts.</summary>
    public sealed class ExpansionPanelTextTests
    {
        [Test]
        public void StillNeeded_NamesEveryUnmetRequirement_InOrder()
        {
            var progress = new[]
            {
                new RequirementProgress(new AreaRequirement(RequirementKind.Lifts, 2), 2),
                new RequirementProgress(new AreaRequirement(RequirementKind.Slopes, 3), 2),
                new RequirementProgress(new AreaRequirement(RequirementKind.DailySkiers, 150), 40),
                new RequirementProgress(new AreaRequirement(RequirementKind.Reputation, 40), 31),
            };
            Assert.AreEqual("Still needed: 1 more slope, 110 more daily skiers, reputation +9", ExpansionPanel.StillNeededText(progress));
        }

        [Test]
        public void ActionButton_PerKind()
        {
            Assert.AreEqual(RequirementAction.BuildMenu, ExpansionPanel.ActionOf(new AreaRequirement(RequirementKind.Lifts, 2)));
            Assert.AreEqual(RequirementAction.BuildMenu, ExpansionPanel.ActionOf(new AreaRequirement(RequirementKind.Slopes, 3)));
            Assert.AreEqual(RequirementAction.BuildMenu,
                ExpansionPanel.ActionOf(new AreaRequirement(RequirementKind.Buildings, 1, Mogul.Simulation.Services.ServiceBuildingCatalogue.RescueStationId)));
            Assert.AreEqual(RequirementAction.Statistics, ExpansionPanel.ActionOf(new AreaRequirement(RequirementKind.DailySkiers, 150)));
            Assert.AreEqual(RequirementAction.Statistics, ExpansionPanel.ActionOf(new AreaRequirement(RequirementKind.Reputation, 40)));
            Assert.AreEqual(RequirementAction.None, ExpansionPanel.ActionOf(new AreaRequirement(RequirementKind.Research, 1, "x")));
        }

        [Test]
        public void ActionTargets_PerKind()
        {
            Assert.AreEqual(Mogul.UI.Build.BuildCategory.Lifts, ExpansionPanel.BuildCategoryOf(new AreaRequirement(RequirementKind.Lifts, 2)));
            Assert.AreEqual(Mogul.UI.Build.BuildCategory.Slopes, ExpansionPanel.BuildCategoryOf(new AreaRequirement(RequirementKind.Slopes, 3)));
            Assert.AreEqual(Mogul.UI.Build.BuildCategory.Services, ExpansionPanel.BuildCategoryOf(
                new AreaRequirement(RequirementKind.Buildings, 1, Mogul.Simulation.Services.ServiceBuildingCatalogue.MaintenanceGarageId)));
            Assert.IsNull(ExpansionPanel.BuildCategoryOf(new AreaRequirement(RequirementKind.Buildings, 1, "unknown")));
            Assert.AreEqual(StatisticsTab.Visitors, ExpansionPanel.StatisticsTabOf(new AreaRequirement(RequirementKind.DailySkiers, 150)));
            Assert.AreEqual(StatisticsTab.Satisfaction, ExpansionPanel.StatisticsTabOf(new AreaRequirement(RequirementKind.Reputation, 40)));
        }

        [Test]
        public void ContextTexts()
        {
            Assert.AreEqual("Today: 87", ExpansionPanel.TodayText(87));
            Assert.AreEqual("Today: 1,200", ExpansionPanel.TodayText(1200));
            Assert.AreEqual("Trend: rising", ExpansionPanel.TrendText(ReputationTrend.Rising));
            Assert.AreEqual("Trend: steady", ExpansionPanel.TrendText(ReputationTrend.Steady));
            Assert.AreEqual("Trend: falling", ExpansionPanel.TrendText(ReputationTrend.Falling));
        }
    }
}
