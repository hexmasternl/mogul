using Mogul.Simulation.Saving;
using Mogul.Simulation.Services.Retail;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Services;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Saving
{
    /// <summary>Built retail buildings are saved (game-play-ski-rental-and-shop task 3.2).</summary>
    public sealed class RetailSaveTests
    {
        private static GameSession Fresh() =>
            GameSession.FromMap(ServiceBuildingPlacementTests.Field((x, z) => 1200f + z * 0.03f), new MapCover());

        [Test]
        public void RoundTrip_KeepsDesignPositionRotationAndFloorHeight()
        {
            var session = Fresh();
            Assert.IsTrue(new BuildRetailCommand(RetailCatalogue.SkiRentalId, new float2(150f, 150f), 30f).Execute(session).Built);
            Assert.IsTrue(new BuildRetailCommand(RetailCatalogue.SlopeSideShopId, new float2(300f, 220f), 90f).Execute(session).Built);

            var restored = Fresh();
            var built = 0;
            restored.RetailBuilt += _ => built++;
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())));

            Assert.AreEqual(2, built);
            Assert.AreEqual(2, restored.Retail.Count);
            for (var i = 0; i < 2; i++)
            {
                var a = session.Retail.All[i];
                var b = restored.Retail.All[i];
                Assert.AreEqual(a.Id, b.Id);
                Assert.AreEqual(a.DesignId, b.DesignId);
                Assert.AreEqual(a.Centre, b.Centre);
                Assert.AreEqual(a.YawDegrees, b.YawDegrees);
                Assert.AreEqual(a.FloorAltitude, b.FloorAltitude);
            }

            Assert.IsFalse(restored.CheckRetail(RetailCatalogue.Get(RetailCatalogue.SportsShopId), new float2(150f, 150f), 0f).IsValid,
                "the restored footprints block new buildings");
        }

        [Test]
        public void AVersion17Body_GetsAnEmptyRetailSection()
        {
            var body = new JObject();
            var migrated = Migrations.Run(body, 17);
            Assert.AreEqual(JTokenType.Array, migrated["Retail"].Type);
            Assert.AreEqual(0, ((JArray)migrated["Retail"]).Count);
        }

        [Test]
        public void ASaveWithoutRetail_LoadsWithNone()
        {
            var json = JObject.Parse(SaveFormat.ToJson(Fresh().Capture()));
            json.Remove("Retail");
            var restored = Fresh();
            restored.RestoreFrom(SaveFormat.FromJson(json.ToString()));
            Assert.AreEqual(0, restored.Retail.Count);
        }
    }
}
