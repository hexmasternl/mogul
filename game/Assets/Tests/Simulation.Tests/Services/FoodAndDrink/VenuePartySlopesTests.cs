using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;
using Mogul.Simulation.Slopes;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Services.FoodAndDrink
{
    /// <summary>The valley connection and party slopes (game-play-food-drink-catalogue-expansion task 2.1, design §6).</summary>
    public sealed class VenuePartySlopesTests
    {
        /// <summary>The valley lies below z = 400 m.</summary>
        private sealed class ValleyBelow : IMapRegions
        {
            public MapRegion Classify(float x, float z) => z < 400f ? MapRegion.Valley : MapRegion.Mountain;
        }

        private static GameSession Session()
        {
            var field = FlattenCheckTests.Slope(15f);
            var session = GameSession.FromMap(field, new MapCover());
            session.Regions = new ValleyBelow();
            return session;
        }

        private static Slope AddSlope(GameSession s, SlopeZone from, SlopeZone to)
        {
            var slope = new Slope(s.SlopeNetwork.NextSlopeId, from.Id, to.Id, new[] { from.Centre, to.Centre }, 30f, s.Field);
            s.SlopeNetwork.AddSlope(slope);
            return slope;
        }

        /// <summary>A Party Alm (40 × 32 m) whose footprint edge is 10 m from the edge of the slope strip along x = 600.</summary>
        private static BuiltVenue PartyAlmBeside(GameSession s, float z) => s.AddVenue(VenueCatalogue.PartyAlmId, new float2(600f + 15f + 10f + 20f, z));

        [Test]
        public void DeletingThePartySlope_ReadsPartyClosed_AndANewValleySlopeRestoresTheParty()
        {
            // game-play-food-drink-catalogue-expansion task 6.2.
            var s = Session();
            var top = s.SlopeNetwork.AddZone(new float2(600f, 1000f), 60f);
            var valley = s.SlopeNetwork.AddZone(new float2(600f, 300f), 60f);
            var slope = AddSlope(s, top, valley);
            var alm = PartyAlmBeside(s, 650f);
            Assert.AreEqual(VenueStatus.Party, VenueHours.Status(alm.Design, 17.0, 0, s.PartySlopes.IsConnected(alm)).Status);

            s.Demolish(new StructureRef(StructureKind.Slope, slope.Id));
            Assert.IsFalse(s.PartySlopes.IsConnected(alm));
            Assert.AreEqual(VenueStatus.PartyClosed, VenueHours.Status(alm.Design, 17.0, 0, s.PartySlopes.IsConnected(alm)).Status);

            var top2 = s.SlopeNetwork.AddZone(new float2(600f, 1000f), 60f);
            var valley2 = s.SlopeNetwork.AddZone(new float2(600f, 300f), 60f);
            AddSlope(s, top2, valley2);
            Assert.IsTrue(s.PartySlopes.IsConnected(alm), "reconnected");
            Assert.AreEqual(VenueStatus.Party, VenueHours.Status(alm.Design, 17.0, 0, s.PartySlopes.IsConnected(alm)).Status);
        }

        [Test]
        public void SingleValleySlope_Connects()
        {
            var s = Session();
            var top = s.SlopeNetwork.AddZone(new float2(600f, 1000f), 60f);
            var valley = s.SlopeNetwork.AddZone(new float2(600f, 300f), 60f);
            var slope = AddSlope(s, top, valley);

            Assert.IsTrue(SlopeValleyConnection.ReachesValley(s.SlopeNetwork, s.Regions, slope));
            var alm = PartyAlmBeside(s, 650f);
            Assert.IsTrue(s.PartySlopes.IsConnected(alm));
            CollectionAssert.AreEqual(new[] { slope.Id }, s.PartySlopes.Of(alm));
        }

        [Test]
        public void ChainToTheValley_Connects()
        {
            var s = Session();
            var top = s.SlopeNetwork.AddZone(new float2(600f, 1000f), 60f);
            var mid = s.SlopeNetwork.AddZone(new float2(600f, 700f), 60f);
            var valley = s.SlopeNetwork.AddZone(new float2(600f, 300f), 60f);
            var a = AddSlope(s, top, mid);
            AddSlope(s, mid, valley);

            Assert.IsTrue(SlopeValleyConnection.ReachesValley(s.SlopeNetwork, s.Regions, a));
            Assert.IsTrue(s.PartySlopes.IsConnected(PartyAlmBeside(s, 850f)));
        }

        [Test]
        public void SlopeEndingAtAMountainLiftBase_WithNoContinuation_DoesNotConnect()
        {
            var s = Session();
            var top = s.SlopeNetwork.AddZone(new float2(600f, 1000f), 60f);
            var liftBase = s.SlopeNetwork.AddZone(new float2(600f, 700f), 60f);
            var a = AddSlope(s, top, liftBase);
            s.SlopeNetwork.Connect(new[] { new LiftEnds(7, "T-bar 1", new float2(600f, 700f), new float2(600f, 1000f)) });

            Assert.IsFalse(SlopeValleyConnection.ReachesValley(s.SlopeNetwork, s.Regions, a));
            Assert.IsFalse(s.PartySlopes.IsConnected(PartyAlmBeside(s, 850f)));
        }

        [Test]
        public void FarFromAValleySlope_DoesNotConnect()
        {
            var s = Session();
            var top = s.SlopeNetwork.AddZone(new float2(600f, 1000f), 60f);
            var valley = s.SlopeNetwork.AddZone(new float2(600f, 300f), 60f);
            AddSlope(s, top, valley);
            var far = s.AddVenue(VenueCatalogue.PartyAlmId, new float2(600f + 15f + 31f + 20f, 650f));
            Assert.IsFalse(s.PartySlopes.IsConnected(far), "31 m from the strip edge is beyond the 30 m reach");
        }

        [Test]
        public void DeletingTheSlope_InvalidatesTheCache()
        {
            var s = Session();
            var top = s.SlopeNetwork.AddZone(new float2(600f, 1000f), 60f);
            var valley = s.SlopeNetwork.AddZone(new float2(600f, 300f), 60f);
            var slope = AddSlope(s, top, valley);
            var alm = PartyAlmBeside(s, 650f);
            Assert.IsTrue(s.PartySlopes.IsConnected(alm));
            var rebuilds = s.PartySlopes.Rebuilds;
            Assert.IsTrue(s.PartySlopes.IsConnected(alm));
            Assert.AreEqual(rebuilds, s.PartySlopes.Rebuilds, "a repeat query is answered from the cache");

            s.Demolish(new StructureRef(StructureKind.Slope, slope.Id));

            Assert.IsFalse(s.PartySlopes.IsConnected(alm));
            Assert.Greater(s.PartySlopes.Rebuilds, rebuilds);
        }

        [Test]
        public void ValleyVenues_HaveNoPartySlopes()
        {
            var s = Session();
            var top = s.SlopeNetwork.AddZone(new float2(600f, 1000f), 60f);
            var valley = s.SlopeNetwork.AddZone(new float2(600f, 300f), 60f);
            AddSlope(s, top, valley);
            var pub = s.AddVenue(VenueCatalogue.VillagePubId, new float2(630f, 350f));
            CollectionAssert.IsEmpty(s.PartySlopes.Of(pub));
        }
    }
}
