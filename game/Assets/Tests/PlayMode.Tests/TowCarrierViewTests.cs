#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>Instanced carriers (tow lifts task 5.3): count, rider height, draw calls and the triangle budget.</summary>
    public sealed class TowCarrierViewTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created.Where(o => o != null))
            {
                Object.Destroy(o);
            }

            _created.Clear();
        }

        private (TowLiftView View, TowLift Lift) Make(in TowLiftType type, float length, float bump = 3f)
        {
            var terrain = new SlopeTowTerrain(bump: bump);
            var plan = TowLiftViewTests.Plan(type, terrain, length);
            var lift = new TowLift(1, plan);
            var view = TowLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, TowLiftViewTests.LoadSet(), plan, lift, terrain);
            _created.Add(view.gameObject);
            lift.Start();
            lift.SetTargetSpeed(type.MaxSpeed);
            for (var i = 0; i < 25; i++)
            {
                TowLiftSystem.Step(lift, 0.1f);
            }

            return (view, lift);
        }

        private static int RideEveryThird(TowLift lift)
        {
            var ridden = 0;
            for (var i = 0; i < lift.CarrierCount; i += 3)
            {
                ridden += lift.SetRidden(i, true) ? 1 : 0;
            }

            return ridden;
        }

        [UnityTest]
        public IEnumerator InstanceCount_IsTheCarrierCount([Values("lift.tow.button", "lift.tow.tbar")] string id)
        {
            var type = TowLiftCatalogue.Get(id);
            var (view, lift) = Make(type, type.Id == TowLiftCatalogue.ButtonId ? 300f : 600f);
            var ridden = RideEveryThird(lift);
            yield return null;

            view.DrawCarriers(Vector3.zero, 0.5f);
            var carriers = view.Carriers;
            Assert.AreEqual(lift.CarrierCount, carriers.InstanceCount);
            var empty = carriers.EmptyCount(0) + carriers.EmptyCount(1);
            var riding = carriers.RiddenCount(0) + carriers.RiddenCount(1);
            Assert.AreEqual(lift.CarrierCount, empty + riding);
            Assert.AreEqual(ridden, riding, "ridden carriers are only on the up side, drawn in the ridden pose");
            Assert.Greater(ridden, 3);
        }

        [UnityTest]
        public IEnumerator RiddenDiscOrBar_Is0_6To0_9AboveTheGround([Values("lift.tow.button", "lift.tow.tbar")] string id)
        {
            var type = TowLiftCatalogue.Get(id);
            var (view, lift) = Make(type, 450f, bump: 4f);
            RideEveryThird(lift);
            yield return null;

            view.DrawCarriers(Vector3.zero, 0f);
            var checkedCount = 0;
            for (var i = 0; i < lift.CarrierCount; i++)
            {
                if (!lift.IsRidden(i) || lift.CarrierSide(i) != TowCableSide.Up)
                {
                    Assert.IsNaN(view.Carriers.RidingHeight(i), $"carrier {i} is empty");
                    continue;
                }

                Assert.That(view.Carriers.RidingHeight(i), Is.InRange(0.6f, 0.9f), $"carrier {i}");
                checkedCount++;
            }

            Assert.Greater(checkedCount, 3);
        }

        [UnityTest]
        public IEnumerator Carriers_UseOneDrawCallPerBucketAndPiece()
        {
            var (view, lift) = Make(TowLiftCatalogue.TBar, 600f);
            yield return null;

            // Only empty carriers: one call per LOD bucket.
            view.ForceCarrierLod = 0;
            view.DrawCarriers(Vector3.zero, 0f);
            Assert.AreEqual(1, view.Carriers.DrawCalls, "all empty, LOD0");
            view.ForceCarrierLod = 1;
            view.DrawCarriers(Vector3.zero, 0f);
            Assert.AreEqual(1, view.Carriers.DrawCalls, "all empty, LOD1");

            // Ridden carriers add one call per rigid piece (head, rod, end) — the rod alone stretches.
            RideEveryThird(lift);
            view.ForceCarrierLod = -1;
            view.DrawCarriers(view.BaseStation.transform.position, 0f);
            Assert.Greater(view.Carriers.EmptyCount(1) + view.Carriers.RiddenCount(1), 0, "some carriers are far");
            Assert.Greater(view.Carriers.EmptyCount(0) + view.Carriers.RiddenCount(0), 0, "some carriers are near");
            Assert.LessOrEqual(view.Carriers.DrawCalls, 2 * (1 + 3));
        }

        [UnityTest]
        public IEnumerator LongestTBar_StaysWithin95000Triangles_AtFullDetail()
        {
            var (view, lift) = Make(TowLiftCatalogue.TBar, 1500f, bump: 0f);
            RideEveryThird(lift);
            yield return null;

            static int Tris(Mesh m) => Enumerable.Range(0, m.subMeshCount).Sum(s => (int)m.GetIndexCount(s)) / 3;
            var stations = new[] { view.BaseStation, view.TopStation }
                .SelectMany(s => s.GetComponentsInChildren<LODGroup>())
                .SelectMany(g => g.GetLODs()[0].renderers)
                .Sum(r => Tris(r.GetComponent<MeshFilter>().sharedMesh));
            var poles = Tris(view.PoleMeshes[0]);
            var cable = Tris(view.Cable.GetComponent<MeshFilter>().sharedMesh);
            view.ForceCarrierLod = 0;
            view.DrawCarriers(Vector3.zero, 0f);
            var carriers = view.Carriers.Triangles;
            var total = stations + poles + cable + carriers;
            Debug.Log($"[TowCarriers] 1,500 m T-bar at full detail: stations {stations} + {view.Plan.Poles.Length} poles {poles} + cable {cable} + {lift.CarrierCount} carriers {carriers} = {total}");
            Assert.GreaterOrEqual(view.Plan.Length, 1490f);
            Assert.LessOrEqual(total, 95000); // game-art-detail-tow-lifts 5.3 (was 60,000 before the detail pass)
        }
    }
}
#endif
