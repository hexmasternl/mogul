using System.IO;
using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Services;
using Mogul.Simulation.Session;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>Built service buildings are saved (service-build-tool spec; game-play-build-service-buildings task 2.4).</summary>
    public sealed class ServiceBuildingSaveTests
    {
        [Test]
        public void SaveAndContinue_WithAGarageAndARescueStation_GivesTheSameBuildingsAndVehicles_AndAnIdenticalSecondSave()
        {
            var session = SaveTestWorld.RichWithServices(out var baseField, out var cover);
            Assert.AreEqual(2, session.ServiceBuildings.Count);
            var first = session.Capture();
            SaveTestWorld.AddPresentation(first);
            var file = SaveFormat.Encode(SaveTestWorld.Header(session), first, SaveFormat.Deflate);

            var (header, decoded) = SaveFormat.Decode(file);
            var restored = GameSession.Restore(decoded, baseField, cover);

            Assert.AreEqual(session.ServiceBuildings.Count, restored.ServiceBuildings.Count);
            for (var i = 0; i < session.ServiceBuildings.Count; i++)
            {
                var a = session.ServiceBuildings.All[i];
                var b = restored.ServiceBuildings.All[i];
                Assert.AreEqual(a.Id, b.Id);
                Assert.AreEqual(a.DesignId, b.DesignId);
                Assert.AreEqual(a.Centre, b.Centre);
                Assert.AreEqual(a.YawDegrees, b.YawDegrees);
                Assert.AreEqual(a.FloorAltitude, b.FloorAltitude);
                CollectionAssert.AreEqual(a.Vehicles.Select(v => (v.Id, v.Kind, v.ParkingSpot)).ToArray(),
                    b.Vehicles.Select(v => (v.Id, v.Kind, v.ParkingSpot)).ToArray());
            }

            CollectionAssert.AreEqual(new[] { ServiceBuildingCatalogue.MaintenanceGarageId, ServiceBuildingCatalogue.RescueStationId },
                restored.ServiceBuildings.All.Select(b => b.DesignId).ToArray());
            Assert.AreEqual(4, restored.ServiceBuildings.Vehicles.Count());

            var second = restored.Capture();
            SaveTestWorld.CopyPresentation(decoded, second);
            CollectionAssert.AreEqual(file, SaveFormat.Encode(header, second, header.Codec), "saving the continued game gives the same file");
        }

        [Test]
        public void Restore_RaisesServiceBuildingBuilt_PerBuilding()
        {
            var session = SaveTestWorld.RichWithServices(out var baseField, out var cover);
            var fresh = GameSession.FromMap(baseField.Clone(), cover);
            var built = 0;
            fresh.ServiceBuildingBuilt += _ => built++;
            fresh.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())));
            Assert.AreEqual(2, built);
        }

        [Test]
        public void IdsContinue_AfterAContinue()
        {
            var session = SaveTestWorld.RichWithServices(out var baseField, out var cover);
            var restored = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);
            restored.InPlayArea = _ => true;
            var before = restored.ServiceBuildings.Vehicles.Select(v => v.Id).ToArray();

            // One more garage on a fresh flatten after the continue: its ids follow the restored ones.
            var spot = new Unity.Mathematics.float2(2300f, 1200f);
            var flatten = restored.Flatten(restored.PlanFlatten(spot, 36f));
            Assert.IsTrue(flatten.Applied, string.Join(", ", flatten.Issues));
            var more = new BuildServiceBuildingCommand(ServiceBuildingCatalogue.MaintenanceGarageId, spot, 0f).Execute(restored);
            Assert.IsTrue(more.Built, more.Placement.Issue.ToString());
            Assert.Greater(more.Building.Id, restored.ServiceBuildings.All.Take(2).Max(b => b.Id));
            foreach (var v in more.Building.Vehicles)
            {
                CollectionAssert.DoesNotContain(before, v.Id);
            }
        }

        [Test]
        public void AVersion1Save_LoadsWithNoServiceBuildings()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v1.mgl")));
            Assert.AreEqual(1, header.FormatVersion);
            Assert.IsNotNull(snapshot.ServiceBuildings);
            Assert.AreEqual(0, snapshot.ServiceBuildings.Count);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(0, session.ServiceBuildings.Count);
            Assert.AreEqual(1, session.Apartments.Count, "the rest of the version-1 game still loads");
        }

        [Test]
        public void TheVersion1To2Step_AddsAnEmptyServiceBuildingList()
        {
            var body = Migrations.Run(JObject.Parse("{\"Apartments\":[]}"), 1);
            Assert.AreEqual(JTokenType.Array, body["ServiceBuildings"]?.Type);
            Assert.AreEqual(0, ((JArray)body["ServiceBuildings"]).Count);
        }

        [Test]
        public void TheVersion2Fixture_HasTheServiceBuildings()
        {
            var (header, snapshot) = SaveFormat.Decode(File.ReadAllBytes(Path.Combine(SaveMigrationTests.FixturesFolder, "v2.mgl")));
            Assert.AreEqual(2, header.FormatVersion);
            var session = GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
            Assert.AreEqual(2, session.ServiceBuildings.Count);
            Assert.AreEqual(4, session.ServiceBuildings.Vehicles.Count());
        }
    }
}
