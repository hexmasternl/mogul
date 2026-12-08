#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Presentation.Session;
using Mogul.Presentation.Terrain;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>Cleared trees leave the terrain (tow lifts task 5.4), on the committed base map.</summary>
    public sealed class TowLiftTreeClearingTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
            {
                Object.Destroy(_root);
            }
        }

        private (BaseMapLoader Loader, SimulationRunner Runner, TowLiftPresenter Presenter) Load()
        {
            _root = new GameObject("Tree clearing test");
            _root.SetActive(false);
            var loader = _root.AddComponent<BaseMapLoader>();
            loader.Map = UnityEditor.AssetDatabase.LoadAssetAtPath<BaseMapDefinition>("Assets/Mogul/Content/Maps/Base/BaseMap.asset");
            var runner = _root.AddComponent<SimulationRunner>();
            runner.Loader = loader;
            runner.GameSpeed = 0f;
            var presenter = new GameObject("Lifts").AddComponent<TowLiftPresenter>();
            presenter.transform.SetParent(_root.transform, false);
            presenter.Runner = runner;
            presenter.Prefabs = TowLiftViewTests.LoadSet();
            _root.SetActive(true);
            presenter.Attach();
            return (loader, runner, presenter);
        }

        private static List<Vector3> StandingTrees(BaseMapLoader loader)
        {
            var kinds = loader.Map.PrototypeKinds;
            var trees = new List<Vector3>();
            foreach (var terrain in loader.Terrains)
            {
                trees.AddRange(terrain.terrainData.treeInstances
                    .Where(t => kinds[t.prototypeIndex] != PrototypeKind.Boulder && kinds[t.prototypeIndex] != PrototypeKind.Outcrop)
                    .Select(t => terrain.transform.position + Vector3.Scale(t.position, terrain.terrainData.size)));
            }

            return trees;
        }

        [UnityTest]
        public IEnumerator TreeIndexMap_MatchesTheCoverOrder()
        {
            var (loader, _, _) = Load();
            yield return null;

            var cover = loader.Map.BuildCover();
            Assert.AreEqual(cover.Trees.Count, loader.CoverTreeCount);
            for (var i = 0; i < cover.Trees.Count; i += 97)
            {
                var (tile, instance) = loader.TreeInstanceOf(i);
                var terrain = loader.Terrains[tile];
                var p = terrain.transform.position + Vector3.Scale(terrain.terrainData.treeInstances[instance].position, terrain.terrainData.size);
                Assert.AreEqual(cover.Trees[i].Position.x, p.x, 0.01f, $"tree {i}");
                Assert.AreEqual(cover.Trees[i].Position.y, p.z, 0.01f, $"tree {i}");
            }
        }

        [UnityTest]
        public IEnumerator BuildingThroughForest_RemovesExactlyTheListedTrees()
        {
            var (loader, runner, presenter) = Load();
            yield return null;
            var session = runner.Session;
            Assert.IsNotNull(session);

            // Find a valid T-bar line that clears some forest.
            TowLinePlan plan = null;
            var size = MapAltitude.MapSize;
            var directions = new[] { new float2(0f, 1f), new float2(1f, 0f), new float2(0f, -1f), new float2(-1f, 0f) };
            for (var z = 300f; z < size - 300f && plan == null; z += 120f)
            {
                for (var x = 300f; x < size - 300f && plan == null; x += 120f)
                {
                    foreach (var d in directions)
                    {
                        var candidate = session.PlanTowLine(TowLiftCatalogue.TBar, new float2(x, z), new float2(x, z) + d * 420f);
                        if (candidate.IsValid && candidate.ClearedTrees.Length >= 3)
                        {
                            plan = candidate;
                            break;
                        }
                    }
                }
            }

            Assert.IsNotNull(plan, "a valid T-bar line through forest on the base map");
            var cover = loader.Map.BuildCover();
            var cleared = plan.ClearedTrees.Select(i => cover.Trees[i].Position).ToArray();
            var before = StandingTrees(loader);
            var drawnBefore = loader.Trees.InstanceCount;

            session.DebugInvent(Mogul.Simulation.Research.ResearchCatalogue.TBarLiftId); // the T-bar needs research (game-play-research-panel)
            var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, plan.Request.Base, plan.Request.Top).Execute(session);
            Assert.IsTrue(result.Built);
            yield return null;

            var after = StandingTrees(loader);
            Assert.AreEqual(before.Count - cleared.Length, after.Count, "exactly the cleared trees are gone");
            foreach (var c in cleared)
            {
                Assert.IsFalse(after.Any(t => math.distance(new float2(t.x, t.z), c) < 0.01f), $"tree at {c} removed");
                Assert.IsTrue(before.Any(t => math.distance(new float2(t.x, t.z), c) < 0.01f), $"tree at {c} was standing");
            }

            Assert.AreEqual(drawnBefore - cleared.Length, loader.Trees.InstanceCount, "the tree renderer redraws without them");
            Assert.AreEqual(1, presenter.Views.Count, "the lift is shown");
            Assert.AreSame(result.Lift, presenter.Views[0].Lift);
            Debug.Log($"[TowTrees] {plan.Type.DisplayName} {plan.Length:0} m from {plan.Request.Base} cleared {cleared.Length} trees");
        }
    }
}
#endif
