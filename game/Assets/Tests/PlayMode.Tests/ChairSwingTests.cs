using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mogul.Presentation.Lifts.Chair;
using Mogul.Simulation.Lifts.Chair;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mogul.Tests
{
    /// <summary>The chair swing (chair task 5.4): forward on a stop, never past 10°, still within 10 s, grips untouched.</summary>
    public sealed class ChairSwingTests
    {
        private const float Dt = 0.1f;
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

        [UnityTest]
        public IEnumerator StopFrom3Point2_SwingsForward_NeverPast10Degrees_AndIsStillWithin10Seconds()
        {
            var lift = ChairViewLines.Even(ChairLiftCatalogue.QuadId, 600f, ChairViewLines.Slope(20f));
            var view = ChairLiftView.Create(Mogul.Simulation.Terrain.MapProfile.Base, null, ChairViewLines.LoadInfo(), lift);
            _created.Add(view.gameObject);
            view.ForceChairLod = 0;
            yield return null;

            // Run up to full speed and let the start swing die out.
            for (var i = 0; i < 400; i++)
            {
                ChairLiftSystem.Step(lift, Dt);
                view.StepSwing(Dt);
            }

            Assert.AreEqual(3.2f, lift.State.Speed, 1e-3f);
            Assert.Less(Mathf.Abs(view.SwingRadians), 1e-3f, "steady at full speed");

            lift.Stop();
            var maxForward = 0f;
            var maxAbs = 0f;
            var standstill = -1;
            for (var step = 0; step < 400; step++)
            {
                ChairLiftSystem.Step(lift, Dt);
                view.StepSwing(Dt);
                maxForward = Mathf.Max(maxForward, view.SwingRadians);
                maxAbs = Mathf.Max(maxAbs, Mathf.Abs(view.SwingRadians));
                if (standstill < 0 && lift.State.Speed == 0f)
                {
                    standstill = step;
                }

                if (step % 10 == 0)
                {
                    AssertGripsOnTheCable(view, lift);
                }

                if (standstill >= 0 && step == standstill + (int)(10f / Dt))
                {
                    Assert.Less(Mathf.Abs(view.SwingRadians) * Mathf.Rad2Deg, 0.2f, "still 10 s after standstill");
                    Assert.Less(Mathf.Abs(view.Swing.Omega) * Mathf.Rad2Deg, 0.5f, "no motion left");
                }
            }

            Assert.GreaterOrEqual(standstill, 0, "the lift stopped");
            Assert.Greater(maxForward * Mathf.Rad2Deg, 1f, "the seats swing forward on a stop");
            Assert.LessOrEqual(maxAbs * Mathf.Rad2Deg, 10f + 1e-3f, "never beyond 10°");
            Debug.Log($"[ChairSwing] stop from 3.2 m/s: max forward {maxForward * Mathf.Rad2Deg:0.00}°, standstill after {standstill * Dt:0.0} s");
        }

        [Test]
        public void HardAcceleration_IsClampedTo10Degrees()
        {
            var swing = new ChairSwing();
            for (var i = 0; i < 200; i++)
            {
                swing.Step(-5f, Dt);
                Assert.LessOrEqual(Mathf.Abs(swing.Theta), ChairSwing.MaxAngle + 1e-6f);
            }

            Assert.AreEqual(ChairSwing.MaxAngle, swing.Theta, 1e-6f, "a hard stop pins the swing at +10°");
        }

        private static void AssertGripsOnTheCable(ChairLiftView view, ChairLift lift)
        {
            view.PlaceChairs(view.BaseStation.transform.position, 1f, false);
            var chairs = view.Chairs;
            var drawn = Enumerable.Range(0, ChairDrawer.Buckets)
                .SelectMany(b => Enumerable.Range(0, chairs.Count(b)).Select(n => (Vector3)chairs.Matrix(b, n).GetColumn(3))).ToList();
            Assert.AreEqual(lift.ChairCount, drawn.Count);
            for (var i = 0; i < lift.ChairCount; i++)
            {
                var grip = view.transform.TransformPoint((Vector3)lift.Loop.Evaluate(lift.ChairArcLength(i)).Position);
                Assert.Less(drawn.Min(p => (p - grip).sqrMagnitude), 1e-4f, $"chair {i} grip on the cable");
            }
        }
    }
}
