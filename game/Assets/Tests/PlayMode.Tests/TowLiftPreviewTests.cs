#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>Preview mode (tow lifts task 5.5): ghost parts, invalid tint, rings and warnings; previews are not part of the world.</summary>
    public sealed class TowLiftPreviewTests
    {
        private TowLiftView _preview;

        [TearDown]
        public void TearDown()
        {
            if (_preview != null)
            {
                Object.Destroy(_preview.gameObject);
            }
        }

        private static (GameSession Session, SlopeTowTerrain Terrain, HashSet<int> Removed) Session()
        {
            var terrain = new SlopeTowTerrain();
            for (var i = 0; i < 6; i++)
            {
                terrain.Obstacles.Add(new TowObstacle { Kind = TowObstacleKind.Tree, Index = i, Position = new float2(500f + (i % 2 == 0 ? 2f : -2f), 380f + 20f * i), Radius = 0f });
            }

            var removed = new HashSet<int>();
            return (new GameSession(terrain, removed), terrain, removed);
        }

        private static float2 Tree(SlopeTowTerrain terrain, int index) => terrain.Obstacles.First(o => o.Kind == TowObstacleKind.Tree && o.Index == index).Position;

        [UnityTest]
        public IEnumerator ValidPreview_IsAGhost_WithRingsAtClearedTrees_AndChangesNothing()
        {
            var (session, terrain, removed) = Session();
            var plan = session.PlanTowLine(TowLiftCatalogue.Button, new float2(500f, 300f), new float2(500f, 300f + 300f * math.cos(math.radians(15f))));
            Assert.IsTrue(plan.IsValid, string.Join(", ", plan.Issues));
            Assert.AreEqual(6, plan.ClearedTrees.Length);
            var set = TowLiftViewTests.LoadSet();

            _preview = TowLiftView.CreatePreview(Mogul.Simulation.Terrain.MapProfile.Base, null, set, plan, terrain, i => Tree(terrain, i));
            yield return null;

            Assert.IsTrue(_preview.IsPreview);
            Assert.IsNull(_preview.Lift);
            Assert.IsNull(_preview.Carriers, "a preview has no carriers");
            Assert.AreEqual(6, _preview.ClearedTreeRings);
            Assert.IsEmpty(_preview.Warnings);
            foreach (var renderer in _preview.BaseStation.GetComponentsInChildren<Renderer>().Concat(_preview.TopStation.GetComponentsInChildren<Renderer>()))
            {
                Assert.IsTrue(renderer.sharedMaterials.All(m => m == set.Ghost), renderer.name);
            }

            Assert.IsFalse(_preview.Cable.HasPropertyBlock(), "a valid line keeps the cable colour");
            Assert.IsEmpty(session.Lifts.TowLifts, "no lift in the registry");
            Assert.IsEmpty(removed, "no trees removed");
            Assert.IsEmpty(session.Lifts.Occupied, "no ground taken");
        }

        [UnityTest]
        public IEnumerator InvalidPreview_IsTinted_WithAWarningPerIssue()
        {
            var (session, terrain, _) = Session();
            var plan = session.PlanTowLine(TowLiftCatalogue.Button, new float2(500f, 300f), new float2(500f, 340f)); // 40 m: too short
            Assert.IsFalse(plan.IsValid);
            var set = TowLiftViewTests.LoadSet();

            _preview = TowLiftView.CreatePreview(Mogul.Simulation.Terrain.MapProfile.Base, null, set, plan, terrain, i => Tree(terrain, i));
            yield return null;

            Assert.AreEqual(plan.Issues.Count, _preview.Warnings.Count);
            Assert.IsTrue(_preview.BaseStationInvalid && _preview.TopStationInvalid && _preview.LineInvalid);
            Assert.IsTrue(_preview.BaseStation.GetComponentsInChildren<Renderer>().All(r => r.sharedMaterials.All(m => m == set.GhostInvalid)));
            Assert.IsTrue(_preview.Cable.HasPropertyBlock(), "the cable is tinted");
            for (var i = 0; i < plan.Issues.Count; i++)
            {
                var p = plan.Issues[i].Position;
                var at = _preview.transform.InverseTransformPoint(_preview.Warnings[i].position);
                Assert.AreEqual(p.x, at.x, 0.01f);
                Assert.AreEqual(p.y, at.z, 0.01f);
                Assert.AreEqual(terrain.AltitudeAt(p.x, p.y) + TowLiftView.WarningHeight, at.y, 0.01f);
            }

            Assert.IsEmpty(session.Lifts.TowLifts);
        }

        [UnityTest]
        public IEnumerator DisposingAPreview_LeavesNothingBehind()
        {
            var (session, terrain, _) = Session();
            var set = TowLiftViewTests.LoadSet();
            var warm = TowLiftView.CreatePreview(Mogul.Simulation.Terrain.MapProfile.Base, null, set, session.PlanTowLine(TowLiftCatalogue.Button, new float2(500f, 300f), new float2(500f, 340f)), terrain);
            warm.Dispose(); // first use loads the prefab assets; count after that
            yield return null;

            int GameObjects() => Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int Meshes() => Resources.FindObjectsOfTypeAll<Mesh>().Length;
            int Materials() => Resources.FindObjectsOfTypeAll<Material>().Length;
            var before = (GameObjects(), Meshes(), Materials());

            foreach (var top in new[] { 340f, 300f + 300f * math.cos(math.radians(15f)) })
            {
                var preview = TowLiftView.CreatePreview(Mogul.Simulation.Terrain.MapProfile.Base, null, set, session.PlanTowLine(TowLiftCatalogue.Button, new float2(500f, 300f), new float2(500f, top)), terrain, i => Tree(terrain, i));
                yield return null;
                Assert.Greater(GameObjects(), before.Item1);
                preview.Dispose();
                yield return null;
            }

            Assert.AreEqual(before, (GameObjects(), Meshes(), Materials()), "(game objects, meshes, materials)");
        }
    }
}
#endif
