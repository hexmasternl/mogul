using System.Linq;
using Mogul.Editor.Import;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Services.FoodAndDrink;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Partygoers on a slopeside terrace (game-play-food-drink-catalogue-expansion task 6.3).</summary>
    public sealed class TerracePartyPoseTests
    {
        private static BuiltVenue PartyAlm()
        {
            var session = GameSession.FromMap(FlattenCheckTests.Slope(15f), new MapCover());
            return session.AddVenue(VenueCatalogue.PartyAlmId, new float2(600f, 650f));
        }

        /// <summary>A guest in <paramref name="venue"/> for stop kind <paramref name="stop"/>; ids run from 1 in spawn order.</summary>
        private static System.Collections.Generic.List<Visitor> Guests(int count, BuiltVenue venue, byte stop = VisitorSystem.StopParty)
        {
            var (system, world) = VisitorSim.HotelWorld(count + 10);
            for (var i = 0; i < count; i += 4)
            {
                system.Spawn(world, VisitorKind.StayGuest, world.AccommodationList[0], math.min(4, count - i), 3, VisitorSystem.At(VisitorSim.DayOf(2027, 1, 12), 12.0));
            }

            var all = system.Registry.All.ToList();
            foreach (var v in all)
            {
                v.State = VisitorState.InVenue;
                v.VenueId = venue.Id;
                v.VenueStop = stop;
            }

            return all;
        }

        [Test]
        public void APartygoer_StandsOnTheTerraceDeck_InADancingOrDrinkingPose()
        {
            var alm = PartyAlm();
            var design = alm.Design;
            foreach (var v in Guests(200, alm))
            {
                var id = v.Id;
                Assert.IsTrue(VisitorRenderSource.TryTerracePlace(v, alm, 0, out var spot, out _, out var pose));
                CollectionAssert.Contains(new[] { VenueTerraceSpots.DancePose, VenueTerraceSpots.DrinkPose }, pose);
                var local = VenueTerraceSpots.LocalSpot(design, id);
                Assert.AreEqual(VenueTerraceSpots.Spot(design, alm.Position.Value, alm.YawDegrees, id), spot);
                Assert.IsTrue(math.all(math.abs(local) <= design.FullFootprint * 0.5f), "on the deck");
                Assert.IsTrue(math.abs(local.x) > design.BuildingSize.x * 0.5f || math.abs(local.y) > design.BuildingSize.y * 0.5f,
                    "outside the building");
            }
        }

        [Test]
        public void BothPosesAreUsed_AndAVisitorKeepsTheirSpotAndPose()
        {
            var alm = PartyAlm();
            var poses = Enumerable.Range(1, 100).Select(VenueTerraceSpots.PoseOf).ToList();
            Assert.Greater(poses.Count(p => p == VenueTerraceSpots.DancePose), 30);
            Assert.Greater(poses.Count(p => p == VenueTerraceSpots.DrinkPose), 15);
            Assert.AreEqual(VenueTerraceSpots.LocalSpot(alm.Design, 7), VenueTerraceSpots.LocalSpot(alm.Design, 7));
            Assert.AreEqual(VenueTerraceSpots.PoseOf(7), VenueTerraceSpots.PoseOf(7));
        }

        [Test]
        public void ThePartyPoses_CarryNoGear_AndLoop()
        {
            foreach (var name in new[] { VenueTerraceSpots.DancePose, VenueTerraceSpots.DrinkPose })
            {
                var clip = VisitorBaker.Clips.Single(c => c.Name == name);
                Assert.IsTrue(clip.Loop);
                Assert.IsEmpty(clip.Gear, name + " shows no skis, board or poles");
            }
        }

        [Test]
        public void GuestsBeyondTheTerracePlaces_AndLunchGuests_AreNotDrawn()
        {
            var alm = PartyAlm();
            Assert.IsFalse(VisitorRenderSource.TryTerracePlace(Guests(1, alm)[0], alm, alm.Design.TerracePlaces, out _, out _, out _),
                "the rest are indoors");
            Assert.IsFalse(VisitorRenderSource.TryTerracePlace(Guests(1, alm, VisitorSystem.StopLunch)[0], alm, 0, out _, out _, out _));
        }
    }
}
