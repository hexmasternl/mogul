using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services.FoodAndDrink
{
    /// <summary>The slope rules of the food-and-drink-placement delta (game-play-food-drink-catalogue-expansion task 2.2).</summary>
    public sealed class VenueSlopeRuleTests
    {
        /// <summary>The ground falls towards +Z, so the valley (z &gt; 500 m) is at the bottom of the map.</summary>
        private static readonly IMapRegions ValleyAtTheBottom =
            new VenuePlacementTests.Regions((x, z) => z > 500f ? MapRegion.Valley : MapRegion.Mountain);

        private static SlopeNetwork Network(HeightField field, params float[] zoneZs)
        {
            var network = new SlopeNetwork();
            SlopeZone previous = null;
            foreach (var z in zoneZs)
            {
                var zone = network.AddZone(new float2(300f, z), 60f);
                if (previous != null)
                {
                    network.AddSlope(new Slope(network.NextSlopeId, previous.Id, zone.Id, new[] { previous.Centre, zone.Centre }, 30f, field));
                }

                previous = zone;
            }

            return network;
        }

        private static VenuePlacementResult Check(string id, HeightField field, IMapRegions regions, SlopeNetwork slopes, float2 at) =>
            VenuePlacement.Evaluate(field, regions, VenueCatalogue.Get(id), at, 0f, slopes);

        [Test]
        public void PubOnASlope_IsOnASlope()
        {
            var field = VenuePlacementTests.Field((x, z) => VenuePlacementTests.Floor);
            var slopes = Network(field, 100f, 500f);
            var r = Check(VenueCatalogue.VillagePubId, field, VenuePlacementTests.AllValley, slopes, new float2(300f, 300f));
            Assert.AreEqual(VenuePlacementIssue.OnSlope, r.Issue);
            Assert.AreEqual(VenuePlacementIssue.None,
                Check(VenueCatalogue.VillagePubId, field, VenuePlacementTests.AllValley, slopes, new float2(340f, 300f)).Issue);
        }

        [Test]
        public void PartyAlm_TenMetresBesideAValleyRun_IsValid_WithThatPartySlope()
        {
            var field = VenuePlacementTests.Slope(20f);
            var slopes = Network(field, 50f, 560f);
            var at = new float2(300f + 15f + 10f + 20f, 300f);
            var r = Check(VenueCatalogue.PartyAlmId, field, ValleyAtTheBottom, slopes, at);
            Assert.AreEqual(VenuePlacementIssue.None, r.Issue);
            Assert.Greater(r.Poles.Length, 0, "slopeside venues stand on poles");
            var party = SlopeValleyConnection.SlopesNear(slopes, ValleyAtTheBottom,
                VenueFootprint.Rect(VenueCatalogue.Get(VenueCatalogue.PartyAlmId), at, 0f), VenuePartySlopes.MaxDistanceM);
            Assert.AreEqual(1, party.Count);
            Assert.AreEqual(slopes.Slopes[0].Id, party[0].Id);
        }

        [Test]
        public void SnowLounge_BesideTheFirstSlopeOfAChain_IsValid()
        {
            var field = VenuePlacementTests.Slope(20f);
            var slopes = Network(field, 50f, 250f, 560f);
            var r = Check(VenueCatalogue.SnowLoungeId, field, ValleyAtTheBottom, slopes, new float2(300f + 15f + 15f + 16f, 150f));
            Assert.AreEqual(VenuePlacementIssue.None, r.Issue);
        }

        [Test]
        public void SnowLounge_BesideASlopeEndingOnTheMountain_HasNoSlopeToTheValley()
        {
            var field = VenuePlacementTests.Slope(20f);
            var slopes = Network(field, 50f, 250f);
            var r = Check(VenueCatalogue.SnowLoungeId, field, ValleyAtTheBottom, slopes, new float2(300f + 15f + 15f + 16f, 150f));
            Assert.AreEqual(VenuePlacementIssue.NoValleySlopeNearby, r.Issue);
        }

        [Test]
        public void PartyAlm_EightyMetresFromTheNearestSlope_HasNoSlopeToTheValley()
        {
            var field = VenuePlacementTests.Slope(20f);
            var slopes = Network(field, 50f, 560f);
            var r = Check(VenueCatalogue.PartyAlmId, field, ValleyAtTheBottom, slopes, new float2(300f + 15f + 80f + 20f, 300f));
            Assert.AreEqual(VenuePlacementIssue.NoValleySlopeNearby, r.Issue);
            Assert.AreEqual(VenuePlacementIssue.NoValleySlopeNearby,
                Check(VenueCatalogue.PartyAlmId, field, ValleyAtTheBottom, null, new float2(345f, 300f)).Issue, "no slopes at all");
        }

        [Test]
        public void OnASlope_ComesBeforeTooSteep()
        {
            var field = VenuePlacementTests.Slope(40f);
            var slopes = Network(field, 50f, 560f);
            var r = Check(VenueCatalogue.PartyAlmId, field, ValleyAtTheBottom, slopes, new float2(300f, 300f));
            Assert.AreEqual(VenuePlacementIssue.OnSlope, r.Issue);
            Assert.AreEqual(VenuePlacementIssue.TooSteep,
                Check(VenueCatalogue.PartyAlmId, field, ValleyAtTheBottom, slopes, new float2(345f, 300f)).Issue,
                "too steep comes before no slope to the valley");
        }

        [Test]
        public void TheSameInputs_GiveTheSameResult()
        {
            var field = VenuePlacementTests.Slope(20f);
            var slopes = Network(field, 50f, 560f);
            var at = new float2(345f, 300f);
            var a = Check(VenueCatalogue.PartyAlmId, field, ValleyAtTheBottom, slopes, at);
            var b = Check(VenueCatalogue.PartyAlmId, field, ValleyAtTheBottom, slopes, at);
            Assert.AreEqual(a.Issue, b.Issue);
            Assert.AreEqual(a.FloorAltitude, b.FloorAltitude);
            Assert.AreEqual(a.Poles.Length, b.Poles.Length);
            for (var i = 0; i < a.Poles.Length; i++)
            {
                Assert.AreEqual(a.Poles[i].Position, b.Poles[i].Position);
                Assert.AreEqual(a.Poles[i].TopAltitude, b.Poles[i].TopAltitude);
            }
        }
    }
}
