using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Lifts.Chair;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>The instanced chairs (chair task 5.3): plumb, yawed with travel, bucketed by bar pose × LOD.</summary>
    public sealed class ChairDrawerTests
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

        private ChairLiftView View(ChairLift lift)
        {
            var view = ChairLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, ChairViewLines.LoadInfo(), lift);
            _created.Add(view.gameObject);
            return view;
        }

        /// <summary>Every drawn chair: (bucket, matrix).</summary>
        private static IEnumerable<(int Bucket, Matrix4x4 Matrix)> Drawn(ChairDrawer chairs) =>
            Enumerable.Range(0, ChairDrawer.Buckets).SelectMany(b => Enumerable.Range(0, chairs.Count(b)).Select(n => (b, chairs.Matrix(b, n))));

        [UnityTest]
        public IEnumerator Seats_StayLevel_OnA40DegreeSpan()
        {
            // 40° terrain with towers of one height: the up-side spans are ~40° steep.
            var lift = ChairViewLines.Even(ChairLiftCatalogue.QuadId, 400f, ChairViewLines.Slope(40f), 100f, 10);
            var view = View(lift);
            yield return null;
            view.PlaceChairs(view.BaseStation.transform.position, 1f, false);

            var info = ChairViewLines.LoadInfo();
            var seats = info.Get(ChairLiftCatalogue.QuadId).SittingPoints;
            var steep = 0;
            for (var i = 0; i < lift.ChairCount; i++)
            {
                var s = lift.ChairArcLength(i);
                if (lift.Loop.SideAt(s) != CableSide.Up || s < 20 || s > lift.Loop.UpEnd - 20)
                {
                    continue;
                }

                var tangent = lift.Loop.Evaluate(s).Tangent;
                var pitch = math.degrees(math.asin(tangent.y));
                if (pitch < 38f)
                {
                    continue;
                }

                steep++;
            }

            Assert.Greater(steep, 3, "chairs on spans of 38° or more");
            foreach (var (_, m) in Drawn(view.Chairs))
            {
                Assert.AreEqual(1f, m.GetColumn(1).y, 1e-4f, "hanging plumb: up is world up");
                var ys = seats.Select(p => m.MultiplyPoint3x4(p).y).ToArray();
                Assert.AreEqual(ys.Max(), ys.Min(), 1e-3f, "seat level across");
                Assert.AreEqual(0f, m.GetColumn(2).y, 1e-4f, "no pitch");
            }
        }

        [UnityTest]
        public IEnumerator Chairs_FaceTheTravelDirection_OnBothSides_AndSitAtTheirGrip()
        {
            var lift = ChairViewLines.Even(ChairLiftCatalogue.DoubleId, 600f, ChairViewLines.Slope(20f));
            var view = View(lift);
            yield return null;
            view.ForceChairLod = 0;
            view.PlaceChairs(view.BaseStation.transform.position, 1f, false);

            var forward = new Vector3(lift.Line.Frame.Forward.x, 0f, lift.Line.Frame.Forward.y);
            var chairs = view.Chairs;
            var matrices = Drawn(chairs).Select(d => d.Matrix).ToList();
            int up = 0, down = 0;
            for (var i = 0; i < lift.ChairCount; i++)
            {
                var s = chairs.DrawnArcLength(i);
                Assert.AreEqual(lift.ChairArcLength(i), s, 1e-6, "drawn at the simulation's offset (alpha 1)");
                var grip = view.transform.TransformPoint((Vector3)lift.Loop.Evaluate(s).Position);
                var m = matrices.OrderBy(x => ((Vector3)x.GetColumn(3) - grip).sqrMagnitude).First();
                Assert.Less(((Vector3)m.GetColumn(3) - grip).magnitude, 1e-2f, $"chair {i} at its grip");
                var side = lift.Loop.SideAt(s);
                var facing = Vector3.Dot(m.GetColumn(2), forward);
                if (side == CableSide.Up)
                {
                    up++;
                    Assert.Greater(facing, 0.99f, $"chair {i} faces up the line");
                }
                else if (side == CableSide.Down)
                {
                    down++;
                    Assert.Less(facing, -0.99f, $"chair {i} faces down the line after the top wheel");
                }
            }

            Assert.Greater(up, 10);
            Assert.Greater(down, 10);
        }

        [UnityTest]
        public IEnumerator BarPose_MatchesTheSimulation_AndEachNonEmptyBucket_IsOneDrawCall()
        {
            var lift = ChairViewLines.Even(ChairLiftCatalogue.TripleId, 800f, ChairViewLines.Slope(20f));
            var view = View(lift);
            lift.Start();
            lift.SetTargetSpeed(3.2f);
            for (var step = 0; step < 1500; step++)
            {
                // Seat riders on whatever chair is at the load line.
                for (var i = 0; i < lift.ChairCount; i++)
                {
                    if (lift.RidersOn(i) == 0 && lift.IsLoadedStretch(lift.ChairArcLength(i)) && lift.ChairArcLength(i) < lift.Path.LoadLine + 4)
                    {
                        lift.SetRiders(i, 2);
                    }
                }

                ChairLiftSystem.Step(lift, 0.1f);
            }

            yield return null;
            var info = ChairViewLines.LoadInfo();
            var kit = info.Get(ChairLiftCatalogue.TripleId);
            Assert.IsTrue(kit.ChairBarUp.Concat(kit.ChairBarDown).All(m => m.subMeshCount == 1), "one sub-mesh per chair mesh");

            // Camera at the base: the near chairs use LOD0, the far ones LOD1.
            view.PlaceChairs(view.BaseStation.transform.position + Vector3.up * 20f, 1f, true);
            var chairs = view.Chairs;
            var barDown = Enumerable.Range(0, lift.ChairCount).Count(i => lift.IsBarDown(i));
            Assert.Greater(barDown, 5, "riders with the bar down");
            Assert.Greater(lift.ChairCount - barDown, 5);
            Assert.AreEqual(barDown, chairs.Count(ChairDrawer.Bucket(true, 0)) + chairs.Count(ChairDrawer.Bucket(true, 1)), "bar-down chairs");
            Assert.AreEqual(lift.ChairCount, Enumerable.Range(0, ChairDrawer.Buckets).Sum(chairs.Count), "every chair drawn once");
            var nonEmpty = Enumerable.Range(0, ChairDrawer.Buckets).Count(b => chairs.Count(b) > 0);
            Assert.AreEqual(4, nonEmpty, "both poses near and far");
            Assert.AreEqual(nonEmpty, chairs.DrawCalls);

            // Each chair's bucket pose follows IsBarDown at the drawn arc length.
            for (var b = 0; b < ChairDrawer.Buckets; b++)
            {
                var poseDown = (b & 2) != 0;
                for (var n = 0; n < chairs.Count(b); n++)
                {
                    var p = (Vector3)chairs.Matrix(b, n).GetColumn(3);
                    var i = Enumerable.Range(0, lift.ChairCount)
                        .OrderBy(c => (view.transform.TransformPoint((Vector3)lift.Loop.Evaluate(lift.ChairArcLength(c)).Position) - p).sqrMagnitude).First();
                    Assert.AreEqual(lift.IsBarDown(i), poseDown, $"chair {i} in bucket {b}");
                }
            }
        }
    }
}
