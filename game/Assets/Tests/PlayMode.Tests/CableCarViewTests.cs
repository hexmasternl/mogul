#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using Mogul.Presentation.Lifts.CableCar;
using Mogul.Simulation.Lifts.CableCar;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>
    /// The cable car view (game-play-cable-car task 6.1): the plinth meets steep ground with no gap, the ropes pass over
    /// every saddle, a 3,500 m line with three towers stays within 80,000 triangles at full detail, and the cabins follow
    /// the simulation with doors, swing and riders.
    /// </summary>
    public sealed class CableCarViewTests
    {
        public const string InfoPath = "Assets/Mogul/Content/Prefabs/Lifts/CableCar/CableCarModelInfo.asset";
        public const int TriangleCap = 80000;   // the 3,500 m line at full detail (game-art-detail-cable-cars 1.2)

        private static readonly float2 Base = new float2(1000f, 200f);

        private GameObject _root;

        private static CableCarModelInfo Info => AssetDatabase.LoadAssetAtPath<CableCarModelInfo>(InfoPath);

        [SetUp]
        public void MakeRoot() => _root = new GameObject("cable car view test");

        [TearDown]
        public void DropRoot() => Object.DestroyImmediate(_root);

        /// <summary>A valley floor at 1,500 m rising evenly to a top station whose footprint lies on a 40° face.</summary>
        private static Func<float, float, float> Ground(float length) => (x, z) =>
        {
            var a = z - Base.y;
            var top = 1500f + length * 0.5f;
            return a < length ? 1500f + math.max(0f, a) * 0.5f : top + (a - length) * math.tan(math.radians(40f));
        };

        private static CableCarPath Path(string typeId, float length, params float[] towers)
        {
            var ground = Ground(length);
            var line = new CableCarLine(typeId, Base, Base + new float2(0f, length),
                towers.Select(a => new CableCarTower(a, 40)).ToArray());
            return CableCarPath.Build(line, ground);
        }

        [Test]
        public void Info_HasEveryType()
        {
            Assert.IsNotNull(Info, InfoPath);
            foreach (var type in CableCarCatalogue.All)
            {
                Assert.IsNotNull(Info.Get(type.Id), type.Id);
            }
        }

        [Test]
        public void Plinth_MeetsThe40DegreeGround_WithNoGap()
        {
            var length = 2000f;
            var ground = Ground(length);
            var view = CableCarView.CreatePreview(_root.transform, Info, Path(CableCarCatalogue.CableCar100Id, length), ground);
            var deck = view.Path.TopGroundAltitude;
            var samples = view.PlinthSamples().ToList();
            Assert.Greater(samples.Count, 40);
            var range = samples.Max(s => ground(s.Bottom.x, s.Bottom.z)) - samples.Min(s => ground(s.Bottom.x, s.Bottom.z));
            Assert.GreaterOrEqual(range, 18f, "the footprint spans steep ground");
            Assert.LessOrEqual(range, 25f);
            var below = 0;
            foreach (var (bottom, top) in samples)
            {
                var g = ground(bottom.x, bottom.z);
                Assert.AreEqual(deck, top.y, 1e-3f, "the plinth starts at the deck");
                Assert.LessOrEqual(bottom.y, g - CableCarView.PlinthBury + 1e-3f, $"no gap at ({bottom.x:0.0}, {bottom.z:0.0})");
                if (g < deck - 1f)
                {
                    below++;
                }
            }

            Assert.Greater(below, 0, "part of the deck stands above the ground, skirted down to it");
            Assert.Greater(view.PlinthMesh.triangles.Length / 3, 0);
        }

        [Test]
        public void Ropes_PassOverEverySaddle()
        {
            var view = CableCarView.CreatePreview(_root.transform, Info, Path(CableCarCatalogue.CableCar100Id, 2400f, 700f, 1500f), Ground(2400f));
            Assert.AreEqual(6, view.RopeLines.Count, "four track ropes and two haul ropes");
            var frame = view.Path.Line.Frame;
            foreach (var (along, saddle) in view.Path.Supports)
            {
                for (var r = 0; r < 4; r++)
                {
                    var hit = view.RopeLines[r].Any(p => math.abs(frame.ToLocal(new float2(p.x, p.z)).y - along) < 0.01f && math.abs(p.y - saddle) < 0.01f);
                    Assert.IsTrue(hit, $"track rope {r} over the saddle at {along:0} m");
                }

                for (var r = 4; r < 6; r++)
                {
                    var hit = view.RopeLines[r].Any(p => math.abs(frame.ToLocal(new float2(p.x, p.z)).y - along) < 0.01f
                                                          && math.abs(p.y - saddle - CableCarModelInfo.HaulRopeAbove) < 0.01f);
                    Assert.IsTrue(hit, $"haul rope {r} over the rollers at {along:0} m");
                }
            }

            // Tracks 12 m apart, each rope 0.5 m either side of its track centre.
            var xs = view.RopeLines.Take(4).Select(l => frame.ToLocal(new float2(l[1].x, l[1].z)).x).OrderBy(x => x).ToArray();
            CollectionAssert.AreEqual(new[] { -6.5f, -5.5f, 5.5f, 6.5f }, xs.Select(x => (float)Math.Round(x, 2)).ToArray());
        }

        [Test]
        public void LongestLineWithThreeTowers_StaysWithinTheTriangleBudget()
        {
            var path = Path(CableCarCatalogue.CableCar150Id, 3130f, 780f, 1565f, 2350f);
            Assert.AreEqual(3500.0, path.Length, 60.0, "a 3,500 m cabin path");
            var view = CableCarView.Create(_root.transform, Info, new CableCar(1, path), Ground(3130f));
            var triangles = view.FullDetailTriangles();
            Debug.Log($"[CableCarView] 3,500 m Cable car 150 with 3 towers: {triangles} triangles at full detail");
            Assert.LessOrEqual(triangles, TriangleCap);
            Assert.AreEqual(2, view.TowerMeshes.Length, "towers merged per LOD");
        }

        [UnityTest]
        public IEnumerator Cabins_FollowTheSimulation_DoorsSwingWheelAndRiders()
        {
            var path = Path(CableCarCatalogue.CableCar100Id, 1600f);
            var car = new CableCar(1, path);
            var view = CableCarView.Create(_root.transform, Info, car, Ground(1600f));
            view.Refresh();
            Assert.IsTrue(view.CabinsOpen[0].activeSelf && !view.CabinsClosed[0].activeSelf, "dwelling: doors open");
            Assert.Less(Vector3.Distance(view.CabinPivots[0].localPosition, (Vector3)car.CabinPosition(0) + Vector3.up * CableCarModelInfo.Hanger), 1e-3f);
            car.SetRiders(0, 37);
            Assert.AreEqual(37, view.RiderCount(0));

            for (var i = 0; i < 150 * 30; i++)
            {
                CableCarSystem.Step(car, 1.0 / 30.0);
            }

            view.Refresh();
            yield return null;
            Assert.AreEqual(CableCarPhase.Travel, car.State.Phase);
            Assert.IsTrue(view.CabinsClosed[0].activeSelf && !view.CabinsOpen[0].activeSelf, "travelling: doors closed");
            Assert.Less(Vector3.Distance(view.CabinPivots[1].localPosition, (Vector3)car.CabinPosition(1) + Vector3.up * CableCarModelInfo.Hanger), 1e-3f);
            Assert.AreNotEqual(0f, view.WheelAngleDegrees, "the bullwheels turn with the haul rope");
            Assert.Less(Quaternion.Angle(view.BaseWheel.localRotation, Quaternion.Euler(0f, view.WheelAngleDegrees, 0f)), 0.1f);
            Assert.Less(Quaternion.Angle(view.TopWheel.localRotation, view.BaseWheel.localRotation), 0.1f, "both wheels turn together");
            Assert.AreNotEqual(0f, car.Swing[0], "the cabin swings while it accelerates");
            var yaw = Quaternion.Euler(0f, path.Line.Frame.YawDegrees, 0f);
            Assert.Less(Quaternion.Angle(view.CabinPivots[0].localRotation, yaw * Quaternion.Euler(car.Swing[0] * Mathf.Rad2Deg, 0f, 0f)), 0.01f,
                "about its carriage");
        }
    }
}
#endif
