using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Accommodation.Apartments;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>Building apartments through the session (game-play-build-appartments task 2.2).</summary>
    public sealed class BuildApartmentCommandTests
    {
        private static readonly float2 Centre = new float2(60f, 60f);
        private static readonly string MediumId = ApartmentCatalogue.IdOf(ApartmentSize.Medium, ApartmentVariant.Regular);

        /// <summary>Flat ground with 3 trees under a Medium at <see cref="Centre"/> (0, 1, 2) and one just outside (3).</summary>
        private static GameSession Session(float slopeDegrees = 0f)
        {
            var field = ApartmentPlacementTests.Field((x, z) => 1500f + x * math.tan(math.radians(slopeDegrees)), 121);
            var cover = new MapCover();
            var h = ApartmentCatalogue.Get(MediumId).FootprintM * 0.5f;
            foreach (var p in new[] { Centre, Centre + new float2(2f, 2f), Centre + new float2(-h.x + 0.3f, h.y - 0.3f), Centre + new float2(h.x + 0.2f, 0f) })
            {
                cover.Trees.Add(new TreePlacement { Position = p, Scale = 1f });
            }

            return GameSession.FromMap(field, cover);
        }

        [Test]
        public void ValidBuild_AddsOneApartment_AndRemovesExactlyItsTrees()
        {
            var session = Session();
            var events = new List<string>();
            int[] cleared = null;
            session.TreesCleared += t =>
            {
                events.Add("trees");
                cleared = t;
            };
            session.ApartmentBuilt += _ => events.Add("apartment");

            var result = new BuildApartmentCommand(MediumId, Centre, 30f).Execute(session);

            Assert.IsTrue(result.Built, result.Placement.Issue.ToString());
            Assert.AreEqual(1, session.Apartments.Count);
            var built = session.Apartments.All[0];
            Assert.AreSame(result.Apartment, built);
            Assert.AreEqual(MediumId, built.DesignId);
            Assert.AreEqual(Centre, built.Centre);
            Assert.AreEqual(30f, built.YawDegrees);
            Assert.AreEqual(1500f, built.FloorAltitude, 1e-3f);
            Assert.AreEqual(result.Placement.Poles.Length, built.Poles.Length);
            CollectionAssert.AreEqual(new[] { "trees", "apartment" }, events);
            CollectionAssert.AreEqual(new[] { 0, 1, 3 }, cleared, "rotated 30°, the corner tree falls outside and the one beside the wall inside");
            CollectionAssert.AreEquivalent(new[] { 0, 1, 3 }, session.RemovedTrees.ToArray());
        }

        [Test]
        public void ValidBuild_WithoutRotation_RemovesThreeTrees_AndLeavesTheOneOutside()
        {
            var session = Session();
            var result = new BuildApartmentCommand(MediumId, Centre, 0f).Execute(session);
            Assert.IsTrue(result.Built);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, result.Placement.Trees);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, session.RemovedTrees.ToArray());
        }

        [Test]
        public void InvalidBuild_ChangesNothing()
        {
            var session = Session(20f);
            var events = 0;
            session.TreesCleared += _ => events++;
            session.ApartmentBuilt += _ => events++;

            var result = new BuildApartmentCommand(MediumId, Centre, 0f).Execute(session);

            Assert.IsFalse(result.Built);
            Assert.AreEqual(PlacementIssue.TooSteep, result.Placement.Issue);
            Assert.AreEqual(0, session.Apartments.Count);
            Assert.AreEqual(0, events);
            Assert.IsEmpty(session.RemovedTrees);
        }

        [Test]
        public void CheckAlone_RemovesNoTree()
        {
            var session = Session();
            var check = session.CheckApartment(ApartmentCatalogue.Get(MediumId), Centre, 0f);
            Assert.IsTrue(check.IsValid);
            Assert.AreEqual(3, check.Trees.Length);
            Assert.IsEmpty(session.RemovedTrees);
            Assert.AreEqual(0, session.Apartments.Count);
        }

        [Test]
        public void SecondBuildOnTheSameSpot_IsRefused_WithSpaceTaken()
        {
            var session = Session();
            Assert.IsTrue(new BuildApartmentCommand(MediumId, Centre, 0f).Execute(session).Built);
            var second = new BuildApartmentCommand(MediumId, Centre, 0f).Execute(session);
            Assert.IsFalse(second.Built);
            Assert.AreEqual(PlacementIssue.SpaceTaken, second.Placement.Issue);
            Assert.AreEqual(1, session.Apartments.Count);
            Assert.AreEqual(PlacementIssue.SpaceTaken, session.CheckApartment(ApartmentCatalogue.Get(MediumId), Centre, 0f).Issue);
        }
    }
}
