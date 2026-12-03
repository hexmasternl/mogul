using System;
using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>What can block a flatten (game-play-terrain-editor task 1.2), on a synthetic 15° slope with a tow lift.</summary>
    public sealed class FlattenCheckTests
    {
        private static readonly float2 LiftBase = new float2(500f, 200f);
        private static readonly float2 LiftTop = new float2(500f, 200f + 300f * math.cos(math.radians(15f)));
        private static readonly float2 Shack = new float2(300f, 300f);

        /// <summary>1,200 m square, rising along +Z at <paramref name="degrees"/>.</summary>
        internal static HeightField Slope(float degrees) =>
            TerrainFlattenTests.Field((x, z) => 1400f + (z - 200f) * math.tan(math.radians(degrees)), 601);

        private static (GameSession Session, SessionFlattenObstacles Obstacles) Game()
        {
            var field = Slope(15f);
            var session = GameSession.FromMap(field, null);
            var lift = new BuildTowLiftCommand(TowLiftCatalogue.ButtonId, LiftBase, LiftTop).Execute(session);
            Assert.IsTrue(lift.Built, string.Join(", ", lift.Plan.Issues));
            return (session, new SessionFlattenObstacles(session.Lifts, new[] { Shack }, session.Apartments));
        }

        private static FlattenIssue[] Issues(GameSession session, IFlattenObstacles obstacles, float2 centre, float side = 16f,
            Func<float2, bool> inPlayArea = null) =>
            FlattenCheck.Issues(TerrainFlatten.Plan(session.Field, centre, side, FlattenLimits.Default), obstacles, inPlayArea, FlattenLimits.Default).ToArray();

        [Test]
        public void OverTheBaseStation_ALiftIsInTheWay()
        {
            var (session, obstacles) = Game();
            CollectionAssert.AreEqual(new[] { FlattenIssue.LiftInTheWay }, Issues(session, obstacles, LiftBase));
        }

        [Test]
        public void OverTheLineCorridorMidway_ALiftIsInTheWay()
        {
            var (session, obstacles) = Game();
            CollectionAssert.AreEqual(new[] { FlattenIssue.LiftInTheWay }, Issues(session, obstacles, (LiftBase + LiftTop) * 0.5f + new float2(6f, 0f)));
        }

        [Test]
        public void OverAShack_ABuildingIsInTheWay()
        {
            var (session, obstacles) = Game();
            CollectionAssert.AreEqual(new[] { FlattenIssue.BuildingInTheWay }, Issues(session, obstacles, Shack + new float2(10f, 0f)));
        }

        [Test]
        public void OverABuiltApartment_ABuildingIsInTheWay()
        {
            var flat = TerrainFlattenTests.Field((x, z) => 1500f, 601);
            var game = GameSession.FromMap(flat, null);
            var design = Mogul.Simulation.Accommodation.Apartments.ApartmentCatalogue.All[0];
            Assert.IsTrue(new Mogul.Simulation.Accommodation.Apartments.BuildApartmentCommand(design.Id, new float2(600f, 600f), 0f).Execute(game).Built);
            var withApartment = new SessionFlattenObstacles(game.Lifts, null, game.Apartments);
            CollectionAssert.AreEqual(new[] { FlattenIssue.BuildingInTheWay }, Issues(game, withApartment, new float2(620f, 600f)));
            CollectionAssert.IsEmpty(Issues(game, withApartment, new float2(700f, 600f)));
        }

        [Test]
        public void BandAcrossThePlayAreaEdge_IsOutside()
        {
            var (session, obstacles) = Game();
            Func<float2, bool> area = p => p.x < 800f;
            CollectionAssert.AreEqual(new[] { FlattenIssue.OutsideArea }, Issues(session, obstacles, new float2(790f, 600f), 16f, area));
            CollectionAssert.IsEmpty(Issues(session, obstacles, new float2(740f, 600f), 16f, area), "the band ends inside");
        }

        [Test]
        public void PastTheMapEdge_IsOutside()
        {
            var (session, obstacles) = Game();
            CollectionAssert.AreEqual(new[] { FlattenIssue.OutsideArea }, Issues(session, obstacles, new float2(4f, 600f)));
        }

        [Test]
        public void EightyMetresOnThirtyDegrees_IsTooDeep_AndASmallerSizeIsAccepted()
        {
            var session = GameSession.FromMap(Slope(30f), null);
            var spot = new float2(600f, 600f);
            CollectionAssert.AreEqual(new[] { FlattenIssue.TooDeep }, Issues(session, null, spot, 80f));

            var side = 80f;
            while (side > FlattenLimits.Default.MinSide && Issues(session, null, spot, side).Length > 0)
            {
                side = FlattenLimits.Smaller(side);
            }

            CollectionAssert.IsEmpty(Issues(session, null, spot, side), "a smaller square is accepted");
            Assert.Less(side, 80f);
            Assert.Contains(FlattenIssue.TooDeep, Issues(session, null, spot, FlattenLimits.Larger(side)), "the next size up is too deep");
            Assert.LessOrEqual(TerrainFlatten.Plan(session.Field, spot, side, FlattenLimits.Default).DeepestChange, 8f);
        }

        [Test]
        public void AClearSpot_HasNoIssues()
        {
            var (session, obstacles) = Game();
            CollectionAssert.IsEmpty(Issues(session, obstacles, new float2(300f, 700f), 24f, p => true));
        }
    }
}
