using System.Collections.Generic;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The terrain view with planned levellings (game-play-lift-station-levelling task 1.4).</summary>
    public sealed class LevelledTowTerrainTests
    {
        private static OrientedRect Footprint(float z) => new OrientedRect(new float2(500f, z), new float2(0f, 1f), 5f, 5f);

        [Test]
        public void NoLevellings_ReturnsTheBaseTerrain()
        {
            var terrain = SyntheticTowTerrain.Slope(20f);
            var view = new LevelledTowTerrain(terrain);
            Assert.AreEqual(terrain.AltitudeAt(501f, 503f), view.AltitudeAt(501f, 503f), 1e-4f);
            Assert.AreEqual(terrain.SteepnessAt(501f, 503f, 2f), view.SteepnessAt(501f, 503f, 2f), 1e-4f);
        }

        [Test]
        public void InsideAPlannedLevelling_HeightsAreFlat_OutsideTheBaseTerrain()
        {
            var terrain = SyntheticTowTerrain.Slope(20f);
            var view = new LevelledTowTerrain(terrain);
            var plan = view.Plan(Footprint(500f), ApronSides.Behind, FlattenLimits.Default);
            view.Add(plan);
            Assert.AreEqual(plan.FlatHeight, view.AltitudeAt(500f, 500f), 1e-3f);
            Assert.AreEqual(plan.FlatHeight, view.AltitudeAt(503f, 494f), 1e-3f);
            Assert.Less(view.SteepnessAt(500f, 498f, 2f), 0.5f);
            Assert.AreEqual(terrain.AltitudeAt(500f, 700f), view.AltitudeAt(500f, 700f), 1e-4f);
            Assert.AreEqual(20f, view.SteepnessAt(500f, 700f, 2f), 0.1f);
        }

        [Test]
        public void LevellingsInOrder_TheLaterOneIsPlannedOnTheEarlierResult()
        {
            var terrain = SyntheticTowTerrain.Slope(20f);
            var view = new LevelledTowTerrain(terrain);
            var first = view.Plan(Footprint(500f), ApronSides.Behind, FlattenLimits.Default);
            view.Add(first);
            var second = view.Plan(Footprint(520f), ApronSides.Ahead, FlattenLimits.Default);
            view.Add(second);
            Assert.AreEqual(second.FlatHeight, view.AltitudeAt(500f, 520f), 1e-3f);

            // The second levelling read the first's flat ground: replanning it on the bare slope differs.
            var bare = StationLevelling.Plan(terrain, Footprint(520f), ApronSides.Ahead, FlattenLimits.Default);
            Assert.AreNotEqual(bare.Volume, second.Volume);
            Assert.AreEqual(2, view.Plans.Count);
        }

        [Test]
        public void TreesALevellingClears_AreNoLongerObstacles()
        {
            var terrain = SyntheticTowTerrain.Slope(20f).WithTree(new float2(503f, 500f)).WithTree(new float2(500f, 800f));
            var view = new LevelledTowTerrain(terrain);
            view.Add(view.Plan(Footprint(500f), ApronSides.Behind, FlattenLimits.Default));
            var found = new List<TowObstacle>();
            view.QueryObstacles(new float2(0f, 0f), new float2(2048f, 2048f), found);
            Assert.AreEqual(1, found.Count);
            Assert.AreEqual(1, found[0].Index);
        }
    }
}
