using System.Collections.Generic;
using Mogul.Simulation.Buildings;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The refusal rules of a station levelling (game-play-lift-station-levelling task 1.3).</summary>
    public sealed class StationLevellingCheckTests
    {
        private static readonly float2 At = new float2(500f, 500f);

        private static OrientedRect Footprint => new OrientedRect(At, new float2(0f, 1f), 5f, 5f);

        private sealed class Occupancy : ILiftOccupancy
        {
            public IReadOnlyList<OrientedRect> Occupied { get; set; } = new OrientedRect[0];
        }

        private static List<LevellingIssue> Check(SyntheticTowTerrain terrain, LevellingSite site = null)
        {
            var plan = StationLevelling.Plan(terrain, Footprint, ApronSides.Behind, FlattenLimits.Default);
            return StationLevellingCheck.Issues(plan, terrain, site);
        }

        [Test]
        public void TwentyDegrees_NothingNearby_IsAccepted()
        {
            CollectionAssert.IsEmpty(Check(SyntheticTowTerrain.Slope(20f)));
        }

        [Test]
        public void Cliff_DeeperThanEightMetres_IsTooSteepToLevel()
        {
            CollectionAssert.Contains(Check(SyntheticTowTerrain.Slope(45f)), LevellingIssue.TooSteepToLevel);
        }

        [Test]
        public void BuiltLiftUnderTheBand_IsALiftInTheWay()
        {
            var lifts = new Occupancy { Occupied = new[] { new OrientedRect(At + new float2(14f, 0f), new float2(0f, 1f), 10f, 2f) } };
            CollectionAssert.AreEqual(new[] { LevellingIssue.LiftInTheWay }, Check(SyntheticTowTerrain.Slope(20f), new LevellingSite { Lifts = lifts }));
        }

        [Test]
        public void BuildingUnderTheBand_IsABuildingInTheWay()
        {
            var site = new LevellingSite { Buildings = new[] { new BuildingFootprint(At + new float2(-15f, 0f), 0f, new float2(6f, 6f)) } };
            CollectionAssert.AreEqual(new[] { LevellingIssue.BuildingInTheWay }, Check(SyntheticTowTerrain.Slope(20f), site));
        }

        [Test]
        public void ShackUnderTheBand_IsABuildingInTheWay()
        {
            var terrain = SyntheticTowTerrain.Slope(20f).WithShack(At + new float2(0f, 20f));
            CollectionAssert.AreEqual(new[] { LevellingIssue.BuildingInTheWay }, Check(terrain));
        }

        [Test]
        public void RoadThroughTheBand_IsTheRoadInTheWay()
        {
            var terrain = SyntheticTowTerrain.Slope(20f);
            terrain.Road.Add(At + new float2(-100f, 14f));
            terrain.Road.Add(At + new float2(100f, 14f));
            CollectionAssert.AreEqual(new[] { LevellingIssue.RoadInTheWay }, Check(terrain));
        }

        [Test]
        public void SlopeUnderTheBand_IsASlopeInTheWay()
        {
            var site = new LevellingSite { OnSlope = rect => rect.Contains(At + new float2(12f, 0f)) };
            CollectionAssert.AreEqual(new[] { LevellingIssue.SlopeInTheWay }, Check(SyntheticTowTerrain.Slope(20f), site));
        }

        [Test]
        public void BandLeavingThePlayArea_IsOutsideTheArea()
        {
            var site = new LevellingSite { InPlayArea = p => p.x < At.x + 12f };
            CollectionAssert.AreEqual(new[] { LevellingIssue.OutsideArea }, Check(SyntheticTowTerrain.Slope(20f), site));
        }

        [Test]
        public void TreesAndRocksInTheBand_AreMarkedForClearing()
        {
            var terrain = SyntheticTowTerrain.Slope(20f).WithTree(At + new float2(8f, 0f)).WithTree(At + new float2(80f, 0f)).WithRock(At + new float2(-9f, 0f));
            var plan = StationLevelling.Plan(terrain, Footprint, ApronSides.Behind, FlattenLimits.Default);
            CollectionAssert.AreEqual(new[] { 0 }, plan.Trees);
            CollectionAssert.AreEqual(new[] { 0 }, plan.Rocks);
        }
    }
}
