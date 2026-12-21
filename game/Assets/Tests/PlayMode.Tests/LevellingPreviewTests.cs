using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain.Editing;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Tests
{
    /// <summary>Planned station levellings drawn like the flatten mask (game-play-lift-station-levelling tasks 4.1 and 4.2).</summary>
    public sealed class LevellingPreviewTests
    {
        private GameObject _root;
        private LevellingPreview _preview;

        [SetUp]
        public void Make()
        {
            _root = new GameObject("Levelling preview test");
            _preview = new LevellingPreview(_root.transform, null);
        }

        [TearDown]
        public void Clean()
        {
            _preview.Dispose();
            Object.DestroyImmediate(_root);
        }

        private static OrientedRect Footprint(float2 at, float yaw)
        {
            math.sincos(math.radians(yaw), out var s, out var c);
            return new OrientedRect(at, new float2(s, c), 5f, 4.5f);
        }

        [Test]
        public void ALevelling_IsDrawnAsItsTurnedAreaAndBand_AndFollowsTheStation()
        {
            var terrain = new SlopeTowTerrain(20f);
            var plan = StationLevelling.Plan(terrain, Footprint(new float2(500f, 500f), 30f), ApronSides.Behind, FlattenLimits.Default);
            _preview.Show(new[] { plan }, null, terrain, Mogul.Simulation.Terrain.MapProfile.Base);
            Assert.AreEqual(1, _preview.Shown.Count);
            var mask = _preview.Shown[0];
            Assert.IsTrue(mask.IsShowing);
            Assert.IsTrue(mask.IsValidStyle);
            Assert.IsFalse(mask.Dashed);
            Assert.AreEqual(plan.Band, mask.Band, 1e-4f);
            Assert.AreEqual(plan.Area.Centre.x, mask.Area.Centre.x, 1e-4f);
            Assert.AreEqual(plan.Area.AxisZ.x, mask.Area.AxisZ.x, 1e-4f, "turned with the station");
            Assert.Greater(mask.SquarePoints.Count, 0);
            Assert.Greater(mask.BandPoints.Count, 0);

            var moved = StationLevelling.Plan(terrain, Footprint(new float2(560f, 520f), 75f), ApronSides.Behind, FlattenLimits.Default);
            _preview.Show(new[] { moved }, null, terrain, Mogul.Simulation.Terrain.MapProfile.Base);
            Assert.AreSame(mask, _preview.Shown[0], "the same mask moves with the station");
            Assert.AreEqual(moved.Area.Centre.x, mask.Area.Centre.x, 1e-4f);
            Assert.AreEqual(moved.Area.AxisZ.x, mask.Area.AxisZ.x, 1e-4f);
        }

        [Test]
        public void ARefusedLevelling_IsDashedAndHatched_NotOnlyRed()
        {
            var terrain = new SlopeTowTerrain(20f);
            var plan = StationLevelling.Plan(terrain, Footprint(new float2(500f, 500f), 0f), ApronSides.Ahead, FlattenLimits.Default);
            _preview.Show(null, new[] { plan }, terrain, Mogul.Simulation.Terrain.MapProfile.Base);
            var mask = _preview.Shown[0];
            Assert.IsFalse(mask.IsValidStyle);
            Assert.IsTrue(mask.Dashed);
            Assert.IsTrue(mask.Hatched);
            Assert.AreEqual(FlattenMaskView.InvalidColour, mask.Colour);
            CollectionAssert.IsEmpty(_preview.MarkedTrees, "a refused levelling clears nothing");

            _preview.Clear();
            Assert.AreEqual(0, _preview.Shown.Count);
            Assert.IsFalse(mask.IsShowing);
        }

        [Test]
        public void TreesAndRocks_TheLevellingClears_AreMarked_AndTheGroundIsUnchanged()
        {
            var terrain = new SlopeTowTerrain(20f);
            terrain.Obstacles.Add(new TowObstacle { Kind = TowObstacleKind.Tree, Index = 4, Position = new float2(503f, 498f) });
            terrain.Obstacles.Add(new TowObstacle { Kind = TowObstacleKind.Tree, Index = 9, Position = new float2(900f, 900f) });
            terrain.Obstacles.Add(new TowObstacle { Kind = TowObstacleKind.Rock, Index = 2, Position = new float2(510f, 500f), Radius = 1.5f });
            var before = terrain.AltitudeAt(500f, 495f);
            var plan = StationLevelling.Plan(terrain, Footprint(new float2(500f, 500f), 0f), ApronSides.Behind, FlattenLimits.Default);
            _preview.Show(new[] { plan }, null, terrain, Mogul.Simulation.Terrain.MapProfile.Base);
            CollectionAssert.AreEqual(new[] { 4 }, _preview.MarkedTrees);
            CollectionAssert.AreEqual(new[] { 2 }, _preview.MarkedRocks);
            Assert.AreEqual(before, terrain.AltitudeAt(500f, 495f), "previews never change the ground");
        }
    }
}
