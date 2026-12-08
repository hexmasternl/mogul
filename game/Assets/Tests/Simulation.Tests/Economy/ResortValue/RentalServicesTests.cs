using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Services;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Services.SkiSchool;
using Mogul.Simulation.Session;
using Mogul.Tests.Services;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Economy.ResortValue
{
    /// <summary>The rental item in Services for beginners and novices (game-play-ski-rental-and-shop task 6.1).</summary>
    public sealed class RentalServicesTests
    {
        private static readonly float2 School = new float2(200f, 200f);

        private static ServiceBuildingPlacementResult Placed => new ServiceBuildingPlacementResult(ServicePlacementIssue.None, 1200f, 1200f, null, null);

        private static GameSession SchoolAndMedical()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            var school = session.SkiSchools.Add(School, 0f, 1200f);
            Assert.IsTrue(new HireInstructorCommand(school.Id).Execute(session), "an instructor is hired");
            Assert.IsTrue(new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MedicalCentreId, new float2(450f, 450f), 0f).Execute(session).Built);
            return session;
        }

        private static ServicesProvider Provider(GameSession session) =>
            new ServicesProvider(new SessionServiceSource(session.SkiSchools, session.ServiceBuildings, session.SkiGardens, session.Retail));

        private static float Score(ServicesProvider provider, SkillProfile skill) => Factors.Score(provider, 300f, Factors.Segment(skill));

        [Test]
        public void RentalBesideTheSkiSchool_ScoresTheItem100_AndBeginnersMatchIntermediates()
        {
            var session = SchoolAndMedical();
            session.Retail.Add(RetailCatalogue.SkiRentalId, School + new float2(120f, 0f), 0f, Placed);
            var provider = Provider(session);
            Assert.AreEqual(100f, Score(provider, SkillProfile.Intermediate), 1e-3f);
            Assert.AreEqual(100f, Score(provider, SkillProfile.Beginner), 1e-3f);
            Assert.AreEqual(100f, Score(provider, SkillProfile.Novice), 1e-3f);
            Assert.IsNull(provider.RentalReason(SkillProfile.Beginner));
        }

        [Test]
        public void NoRental_BeginnersAndNovicesScoreLower_IntermediatesAsBefore()
        {
            var session = SchoolAndMedical();
            var provider = Provider(session);
            var intermediate = Score(provider, SkillProfile.Intermediate);
            Assert.AreEqual(100f, intermediate, 1e-3f, "school with instructors and first aid, as before this change");
            Assert.Less(Score(provider, SkillProfile.Beginner), intermediate);
            Assert.Less(Score(provider, SkillProfile.Novice), intermediate);
            Assert.AreEqual("No ski rental for beginners", provider.RentalReason(SkillProfile.Beginner));
            Assert.IsNull(provider.RentalReason(SkillProfile.Intermediate));

            var withoutRetail = new ServicesProvider(new SessionServiceSource(session.SkiSchools, session.ServiceBuildings));
            Assert.AreEqual(Score(withoutRetail, SkillProfile.Intermediate), intermediate, 1e-3f);
        }

        [Test]
        public void RentalFarFromTheGarden_ScoresTheItem50()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            session.SkiGardens.Add(School, 0f);
            session.Retail.Add(RetailCatalogue.SlopeSideRentalId, School + new float2(900f, 0f), 0f, Placed);
            var source = new SessionServiceSource(session.SkiSchools, session.ServiceBuildings, session.SkiGardens, session.Retail);
            Assert.AreEqual(50f, source.Checklist().RentalScore);
        }

        [Test]
        public void ARentalWithNeitherSchoolNorGarden_Scores100_AShopIsNoRental()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            var source = new SessionServiceSource(session.SkiSchools, session.ServiceBuildings, session.SkiGardens, session.Retail);
            session.Retail.Add(RetailCatalogue.SportsShopId, School, 0f, Placed);
            Assert.AreEqual(0f, source.Checklist().RentalScore, "a shop is no rental");
            session.Retail.Add(RetailCatalogue.SlopeSideRentalId, School + new float2(0f, 50f), 0f, Placed);
            Assert.AreEqual(100f, source.Checklist().RentalScore);
        }
    }
}
