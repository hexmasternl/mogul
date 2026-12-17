using Mogul.Simulation.Progression;
using Mogul.Simulation.Services;
using NUnit.Framework;

namespace Mogul.Tests.Progression
{
    /// <summary>game-ui-expansion-requirement-help tasks 1.1–1.2: player-facing requirement texts.</summary>
    public sealed class RequirementTextTests
    {
        // ---- 1.1 goal sentence ----

        [Test]
        public void Goal_AnyLifts_NamesTheFamiliesThatCount() =>
            Assert.AreEqual("Build 2 lifts (tow, chair or detachable)", new AreaRequirement(RequirementKind.Lifts, 2).Goal);

        [Test]
        public void Goal_OneLift_IsSingular() =>
            Assert.AreEqual("Build 1 lift (tow, chair or detachable)", new AreaRequirement(RequirementKind.Lifts, 1).Goal);

        [Test]
        public void Goal_LiftFamily_UsesTheFamily()
        {
            Assert.AreEqual("Build 1 chair lift", new AreaRequirement(RequirementKind.Lifts, 1, AreaRequirement.ChairFamily).Goal);
            Assert.AreEqual("Build 2 tow lifts", new AreaRequirement(RequirementKind.Lifts, 2, AreaRequirement.TowFamily).Goal);
            Assert.AreEqual("Build 1 detachable lift", new AreaRequirement(RequirementKind.Lifts, 1, AreaRequirement.DetachableFamily).Goal);
        }

        [Test]
        public void Goal_Slopes() => Assert.AreEqual("Build 3 slopes", new AreaRequirement(RequirementKind.Slopes, 3).Goal);

        [Test]
        public void Goal_DailySkiers() =>
            Assert.AreEqual("Have 150 different skiers ride a lift on one day", new AreaRequirement(RequirementKind.DailySkiers, 150).Goal);

        [Test]
        public void Goal_Reputation() =>
            Assert.AreEqual("Reach a reputation of 40 (out of 100)", new AreaRequirement(RequirementKind.Reputation, 40).Goal);

        [Test]
        public void Goal_Building_UsesTheCatalogueName()
        {
            Assert.AreEqual("Build 1 Maintenance garage",
                new AreaRequirement(RequirementKind.Buildings, 1, ServiceBuildingCatalogue.MaintenanceGarageId).Goal);
            Assert.AreEqual("Build 2 Rescue stations",
                new AreaRequirement(RequirementKind.Buildings, 2, ServiceBuildingCatalogue.RescueStationId).Goal);
        }

        [Test]
        public void Goal_Research_UsesTheItemName()
        {
            var project = Mogul.Simulation.Research.ResearchCatalogue.Find(Mogul.Simulation.Research.ResearchCatalogue.All,
                Mogul.Simulation.Research.ResearchCatalogue.TripleChairLiftId);
            Assert.IsNotNull(project);
            Assert.AreEqual("Research " + project.Name,
                new AreaRequirement(RequirementKind.Research, 1, Mogul.Simulation.Research.ResearchCatalogue.TripleChairLiftId).Goal);
        }

        // ---- 1.1 hint ----

        [Test]
        public void Hint_AnyLifts_SaysGondolasAndCableCarsDontCount() =>
            StringAssert.Contains("Gondolas and cable cars don't count", new AreaRequirement(RequirementKind.Lifts, 2).Hint);

        [Test]
        public void Hint_Slopes_SaysSlopesCountOnceBuilt() =>
            StringAssert.Contains("once it is built", new AreaRequirement(RequirementKind.Slopes, 3).Hint);

        [Test]
        public void Hint_DailySkiers_ExplainsTheBestDayAndHowToRaiseIt()
        {
            var hint = new AreaRequirement(RequirementKind.DailySkiers, 150).Hint;
            StringAssert.Contains("best day so far", hint);
            StringAssert.Contains("different visitors who rode at least one lift", hint);
            StringAssert.Contains("More lifts, slopes and lodging bring more visitors", hint);
        }

        [Test]
        public void Hint_Reputation_SaysItChangesOvernightFromDayRatings() =>
            StringAssert.Contains("Reputation changes overnight from how visitors rate their day",
                new AreaRequirement(RequirementKind.Reputation, 40).Hint);

        [Test]
        public void Hint_EveryKind_IsNotEmpty()
        {
            foreach (RequirementKind kind in System.Enum.GetValues(typeof(RequirementKind)))
            {
                Assert.IsNotEmpty(new AreaRequirement(kind, 1, kind == RequirementKind.Buildings ? ServiceBuildingCatalogue.RescueStationId : null).Hint, kind.ToString());
            }
        }

        // ---- 1.2 missing phrase ----

        [Test]
        public void Missing_OneSlope() =>
            Assert.AreEqual("1 more slope", new RequirementProgress(new AreaRequirement(RequirementKind.Slopes, 3), 2).Missing);

        [Test]
        public void Missing_Reputation() =>
            Assert.AreEqual("reputation +9", new RequirementProgress(new AreaRequirement(RequirementKind.Reputation, 40), 31).Missing);

        [Test]
        public void Missing_Met_IsNull()
        {
            Assert.IsNull(new RequirementProgress(new AreaRequirement(RequirementKind.Lifts, 2), 3).Missing);
            Assert.IsNull(new RequirementProgress(new AreaRequirement(RequirementKind.Lifts, 2), 2).Missing);
        }

        [Test]
        public void Missing_Plurals()
        {
            Assert.AreEqual("2 more slopes", new RequirementProgress(new AreaRequirement(RequirementKind.Slopes, 3), 1).Missing);
            Assert.AreEqual("110 more daily skiers", new RequirementProgress(new AreaRequirement(RequirementKind.DailySkiers, 150), 40).Missing);
            Assert.AreEqual("1 more daily skier", new RequirementProgress(new AreaRequirement(RequirementKind.DailySkiers, 150), 149).Missing);
            Assert.AreEqual("1 more lift", new RequirementProgress(new AreaRequirement(RequirementKind.Lifts, 2), 1).Missing);
            Assert.AreEqual("2 more chair lifts",
                new RequirementProgress(new AreaRequirement(RequirementKind.Lifts, 2, AreaRequirement.ChairFamily), 0).Missing);
            Assert.AreEqual("1 more Maintenance garage",
                new RequirementProgress(new AreaRequirement(RequirementKind.Buildings, 1, ServiceBuildingCatalogue.MaintenanceGarageId), 0).Missing);
        }
    }
}
