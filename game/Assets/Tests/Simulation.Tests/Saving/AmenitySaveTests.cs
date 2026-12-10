using System.IO;
using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services.Amenities;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Services;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Saving
{
    /// <summary>Saving amenities, the new visitor fields and the amenity state (game-play-guest-amenities task 2.2, 6.2).</summary>
    public sealed class AmenitySaveTests
    {
        private static GameSession WithAmenities()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            Assert.IsTrue(new BuildAmenityCommand(AmenityCatalogue.PassOfficeId, new float2(150f, 150f), 30f).Execute(session).Built);
            Assert.IsTrue(new BuildAmenityCommand(AmenityCatalogue.ToiletsId, new float2(150f, 200f), 0f).Execute(session).Built);
            var visitors = session.Visitors;
            visitors.LockerPricing.Price = 9;
            visitors.Income.StartDay(3);
            visitors.Income.Lockers(new StructureRef(StructureKind.Amenity, 1), 40);
            visitors.Income.LiftPass(new StructureRef(StructureKind.Lift, 4), 450);
            return session;
        }

        private static GameSession RoundTrip(GameSession session)
        {
            var restored = BuildServiceBuildingCommandTests.Session();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())));
            return restored;
        }

        [Test]
        public void SaveLoadSave_GivesIdenticalContent()
        {
            var session = WithAmenities();
            var first = SaveFormat.ToJson(session.Capture());
            var restored = RoundTrip(session);
            Assert.AreEqual(first, SaveFormat.ToJson(restored.Capture()));
            Assert.AreEqual(2, restored.Amenities.Count);
            Assert.AreEqual(AmenityCatalogue.PassOfficeId, restored.Amenities.Find(1).DesignId);
            Assert.AreEqual(30f, restored.Amenities.Find(1).YawDegrees);
            Assert.AreEqual(9, restored.Visitors.LockerPricing.Price);
        }

        [Test]
        public void LockerAndSalesPointIncome_SurviveASave()
        {
            var restored = RoundTrip(WithAmenities());
            var income = restored.Visitors.Income;
            Assert.AreEqual(40, income.LockersToday);
            Assert.AreEqual(40, income.LockersSeason);
            Assert.AreEqual(40, income.ByLockerRoomSeason[new StructureRef(StructureKind.Amenity, 1)]);
            Assert.AreEqual(450, income.BySalesPointToday[new StructureRef(StructureKind.Lift, 4)]);
        }

        [Test]
        public void ThePreviousFixture_LoadsWithNoAmenities_AndEveryVisitorsPassesCoverTheirStay()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v26.mgl")));
            Assert.AreEqual(26, header.FormatVersion);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(0, session.Amenities.Count);
            Assert.AreEqual(5, session.Visitors.LockerPricing.Price);
            var visitors = session.Visitors.Registry.All.ToList();
            Assert.Greater(visitors.Count, 0);
            foreach (var v in visitors)
            {
                var lastDay = v.Kind == VisitorKind.StayGuest ? v.StayStartDay + v.StayDays - 1 : v.StayStartDay;
                Assert.AreEqual(lastDay, v.PassUntilDay, "paid on arrival");
                Assert.AreEqual(100f, v.Comfort);
                Assert.AreEqual(0, v.SalesPhase);
            }
        }
    }
}
