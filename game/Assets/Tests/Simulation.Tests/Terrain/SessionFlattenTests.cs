using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Terrain;
using Mogul.Simulation.Terrain.Editing;
using Mogul.Simulation.Terrain.Generation;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Terrain
{
    /// <summary>Flattening through the session (game-play-terrain-editor task 1.3).</summary>
    public sealed class SessionFlattenTests
    {
        private static readonly float2 Spot = new float2(400f, 400f);

        /// <summary>A 12° slope with 2 trees and 1 rock in a 16 m flatten at <see cref="Spot"/> (indices 0, 1 and rock 0), one tree and rock far away.</summary>
        private static GameSession Session(out HeightField original)
        {
            var field = FlattenCheckTests.Slope(12f);
            original = field.Clone();
            var cover = new MapCover();
            cover.Trees.Add(new TreePlacement { Position = Spot + new float2(2f, 3f), Scale = 1f });
            cover.Trees.Add(new TreePlacement { Position = Spot + new float2(-6f, 9f), Scale = 1f });
            cover.Trees.Add(new TreePlacement { Position = new float2(900f, 900f), Scale = 1f });
            cover.Rocks.Add(new RockPlacement { Position = Spot + new float2(9f, -9f), Scale = 1f });
            cover.Rocks.Add(new RockPlacement { Position = new float2(950f, 950f), Scale = 1f });
            return GameSession.FromMap(field, cover);
        }

        [Test]
        public void InvalidPlan_ChangesNothing_AndRaisesNothing()
        {
            var session = Session(out var original);
            var raised = 0;
            session.TerrainEdited += _ => raised++;
            session.TreesCleared += _ => raised++;
            session.RocksCleared += _ => raised++;
            var plan = session.PlanFlatten(new float2(2f, 400f), 16f); // past the map edge
            var result = session.Flatten(plan);
            Assert.IsFalse(result.Applied);
            CollectionAssert.Contains(result.Issues.ToList(), FlattenIssue.OutsideArea);
            CollectionAssert.AreEqual(original.Heights, session.Field.Heights);
            Assert.AreEqual(0, raised);
            Assert.IsEmpty(session.Flattens);
        }

        [Test]
        public void ValidPlan_ChangesTheField_AndRaisesTheEvents()
        {
            var session = Session(out var original);
            SampleRect? edited = null;
            int[] trees = null;
            int[] rocks = null;
            session.TerrainEdited += r => edited = r;
            session.TreesCleared += t => trees = t;
            session.RocksCleared += r => rocks = r;
            var plan = session.PlanFlatten(Spot, 16f);
            Assert.IsEmpty(session.CheckFlatten(plan));

            var result = session.Flatten(plan);

            Assert.IsTrue(result.Applied);
            Assert.AreEqual(plan.Region, edited);
            Assert.AreEqual(plan.FlatHeight, session.Field.AltitudeAt(Spot.x, Spot.y), 0.05f);
            Assert.AreNotEqual(original.AltitudeAt(Spot.x + 6f, Spot.y + 6f), session.Field.AltitudeAt(Spot.x + 6f, Spot.y + 6f));
            CollectionAssert.AreEqual(new[] { 0, 1 }, trees);
            CollectionAssert.AreEqual(new[] { 0 }, rocks);
            CollectionAssert.AreEquivalent(new[] { 0, 1 }, session.RemovedTrees.ToArray());
            CollectionAssert.AreEquivalent(new[] { 0 }, session.RemovedRocks.ToArray());
            Assert.AreEqual(1, session.Flattens.Count);
            Assert.AreEqual(plan.Centre, session.Flattens[0].Centre);
            Assert.AreEqual(plan.Side, session.Flattens[0].Side);
        }

        [Test]
        public void TheTowSolver_ReadsTheFlattenedSpotAsLevel()
        {
            var session = Session(out _);
            var before = session.TowTerrain.SteepnessAt(Spot.x, Spot.y, 4f);
            Assert.Greater(before, 10f);
            Assert.IsTrue(session.Flatten(session.PlanFlatten(Spot, 24f)).Applied);
            Assert.AreEqual(0f, session.TowTerrain.SteepnessAt(Spot.x, Spot.y, 4f), 0.5f);
            var issues = TowLineSolver.CheckBase(Spot, session.TowTerrain, session.Lifts);
            Assert.IsFalse(issues.Any(i => i.Kind == TowLineIssueKind.BaseGround), "the base station reads level ground");
        }

        [Test]
        public void ClearedTreesAndRocks_AreReportedOnce_AndStopBeingObstacles()
        {
            var session = Session(out _);
            var obstacles = new List<TowObstacle>();
            session.TowTerrain.QueryObstacles(Spot - 20f, Spot + 20f, obstacles);
            Assert.AreEqual(3, obstacles.Count, "2 trees and a rock before");

            var cleared = new List<int>();
            session.TreesCleared += t => cleared.AddRange(t);
            session.RocksCleared += r => cleared.AddRange(r.Select(i => 100 + i));
            Assert.IsTrue(session.Flatten(session.PlanFlatten(Spot, 16f)).Applied);
            Assert.IsTrue(session.Flatten(session.PlanFlatten(Spot + new float2(4f, 0f), 16f)).Applied, "a second flatten over the same spot");

            CollectionAssert.AreEquivalent(new[] { 0, 1, 100 }, cleared, "each tree and rock once");
            obstacles.Clear();
            session.TowTerrain.QueryObstacles(Spot - 20f, Spot + 20f, obstacles);
            Assert.IsEmpty(obstacles);
            obstacles.Clear();
            session.TowTerrain.QueryObstacles(new float2(880f), new float2(970f), obstacles);
            Assert.AreEqual(2, obstacles.Count, "the far tree and rock still stand");
        }

        [Test]
        public void ReplayingTheOperations_OnTheOriginal_GivesIdenticalHeights()
        {
            var session = Session(out var original);
            Assert.IsTrue(session.Flatten(session.PlanFlatten(Spot, 16f)).Applied);
            Assert.IsTrue(session.Flatten(session.PlanFlatten(new float2(600f, 300f), 40f)).Applied);
            Assert.IsTrue(session.Flatten(session.PlanFlatten(Spot + new float2(10f, 12f), 20f)).Applied);

            // Replayed through a session on the original map: a session rounds each edit to whole centimetres from
            // the base map (game-save-game design §4), so the same operations give the same heights.
            var replay = GameSession.FromMap(original.Clone(), new MapCover());
            replay.InPlayArea = session.InPlayArea;
            foreach (var op in session.Flattens)
            {
                Assert.IsTrue(replay.Flatten(replay.PlanFlatten(op.Centre, op.Side)).Applied);
            }

            CollectionAssert.AreEqual(session.Field.Heights, replay.Field.Heights);
        }
    }
}
