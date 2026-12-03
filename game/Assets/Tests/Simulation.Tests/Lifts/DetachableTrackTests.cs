using System.Linq;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Detachable;
using Mogul.Simulation.Terrain;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>Hand-made detachable lines for the tests.</summary>
    public static class DetachableTestLines
    {
        /// <summary>A straight line north from (1200, 200) of <paramref name="length"/> m with towers every ~<paramref name="towerSpacing"/> m.</summary>
        public static DetachableLiftLine Line(string typeId, float length, float towerSpacing = 250f, int height = 12)
        {
            var count = math.max(0, (int)math.ceil(length / towerSpacing) - 1);
            var towers = Enumerable.Range(1, count).Select(i => new ChairTower(length * i / (count + 1), height)).ToArray();
            return new DetachableLiftLine(typeId, new float2(1200f, 200f), new float2(1200f, 200f + length), towers);
        }

        public static DetachableCablePath Path(string typeId, float length, HeightField field = null) =>
            DetachableCablePath.Build(Line(typeId, length), field ?? ChairLiftTestLines.Flat());
    }

    /// <summary>The station track (detachable task 3.1).</summary>
    public sealed class DetachableTrackTests
    {
        private static DetachableTrack Track(string typeId = DetachableLiftCatalogue.QuadId, float length = 1000f, HeightField field = null) =>
            new DetachableTrack(DetachableTestLines.Path(typeId, length, field).Loop);

        [Test]
        public void RailMeetsTheCable_AtAttachAndDetach_WithoutAJump()
        {
            var path = DetachableTestLines.Path(DetachableLiftCatalogue.SixId, 1200f, ChairLiftTestLines.Slope(15f));
            var track = new DetachableTrack(path.Loop);
            var loop = path.Loop;
            var points = new[] { DetachableTrack.TerminalLength, loop.UpEnd - DetachableTrack.TerminalLength, track.TopAttachX, track.BaseDetachX };
            foreach (var x in points)
            {
                // Position: the same loop either side (no jump), and the terminal is level from here to the wheel.
                var before = track.Evaluate(x - 1e-4).Position;
                var after = track.Evaluate(x + 1e-4).Position;
                Assert.Less(math.distance(before, after), 1e-3f, $"position at {x:0.0}");
                // Speed factor reaches 1 exactly at the attach/detach point from the rail side.
                Assert.AreEqual(1f, track.FactorAt(x - 1e-6), 1e-3f, $"factor before {x:0.0}");
                Assert.AreEqual(1f, track.FactorAt(x + 1e-6), 1e-3f, $"factor after {x:0.0}");
            }

            // The rail is level: the cable in each terminal stays at the station cable height above the wheel ground.
            for (var x = 0.0; x <= DetachableTrack.TerminalLength; x += 0.5)
            {
                Assert.AreEqual(path.Supports[0].Altitude, track.Evaluate(x).Position.y, 1e-3f, $"base terminal at {x}");
                Assert.AreEqual(path.Supports[path.Supports.Count - 1].Altitude, track.Evaluate(loop.UpEnd - x).Position.y, 1e-3f, $"top terminal at {x}");
            }
        }

        [TestCase(5.0f, 1.0f)]
        [TestCase(3.0f, 0.6f)]
        public void SlowZoneSpeed_IsAFifthOfTheLineSpeed(float line, float station)
        {
            var track = Track();
            Assert.AreEqual(station, line * track.FactorAt(track.LoadLineX), 1e-5f, "at the load line");
            Assert.AreEqual(station, line * track.FactorAt(track.UnloadX), 1e-5f, "at the unloading point");
            Assert.AreEqual(station, line * track.FactorAt((track.Loop.UpEnd + track.Loop.TopWheelEnd) / 2), 1e-5f, "in the top turnaround");
            Assert.AreEqual(line, line * track.FactorAt(track.Loop.UpEnd / 2), 1e-5f, "on the cable");
        }

        [Test]
        public void Deceleration_IsAtMost1_At5MetresPerSecond()
        {
            var track = Track();
            const double v = 5.0, du = 0.02;
            var maxA = 0.0;
            // Chair speed along the path = v f(x(u)); acceleration = d(speed)/dt with dt = du / v.
            for (var u = 0.0; u < track.VirtualLength - du; u += 0.01)
            {
                var s0 = v * track.FactorAt(track.XOf(u));
                var s1 = v * track.FactorAt(track.XOf(u + du));
                maxA = math.max(maxA, math.abs(s1 - s0) / (du / v));
            }

            Assert.LessOrEqual(maxA, 1.0 + 1e-3, "max |a|");
            Assert.Greater(maxA, 0.95, "the ramps use the whole 1.0 m/s²");
        }

        [Test]
        public void VirtualLoop_Of1000mQuad_Is2184m_AndXOfU_IsStrictlyIncreasing()
        {
            var track = Track();
            var side = track.Loop.UpEnd;
            Assert.AreEqual(1000.0, side, 1.0, "side length between the tangents");
            var r = DetachableLiftCatalogue.Quad.Gauge / 2;
            var expected = 2 * (side + 48) + 2 * math.PI_DBL * r / 0.2;
            Assert.AreEqual(expected, track.VirtualLength, 0.05, "2 (L + 48) + 2πr / 0.2");
            Assert.AreEqual(2184.0, track.VirtualLength, 2.0);

            var previous = -1.0;
            for (var u = 0.0; u < track.VirtualLength; u += 0.05)
            {
                var x = track.XOf(u);
                Assert.Greater(x, previous, $"x(u) at u = {u:0.00}");
                Assert.AreEqual(u, track.UOf(x), 1e-6, "u(x(u)) = u");
                previous = x;
            }

            Assert.Less(previous, track.Loop.Length);
        }

        [Test]
        public void StationMarks_AndSwingWeights()
        {
            var track = Track();
            Assert.AreEqual(2.0, track.LoadLineX, 1e-9);
            Assert.AreEqual(track.Loop.UpEnd - 2.0, track.UnloadX, 1e-9);
            Assert.IsTrue(track.OnRail(1.0));
            Assert.IsFalse(track.OnRail(100.0));
            Assert.AreEqual(0f, track.SwingWeight(2.0), "held in the slow zone");
            Assert.AreEqual(0f, track.SwingWeight((track.Loop.UpEnd + track.Loop.TopWheelEnd) / 2), "held in the turnaround");
            Assert.AreEqual(1f, track.SwingWeight(100.0), "free on the cable");
            Assert.That(track.SwingWeight(10.0), Is.InRange(0.1f, 0.9f), "blended on the ramp");
        }

        [Test]
        public void TowersInATerminal_AreRefused()
        {
            var line = new DetachableLiftLine(DetachableLiftCatalogue.QuadId, new float2(0f, 0f), new float2(0f, 1000f), new[] { new ChairTower(10f, 10) });
            Assert.IsFalse(line.IsWellFormed(out var error));
            StringAssert.Contains("terminal", error);
            var tall = new DetachableLiftLine(DetachableLiftCatalogue.QuadId, new float2(0f, 0f), new float2(0f, 1000f), new[] { new ChairTower(500f, 25) });
            Assert.IsTrue(tall.IsWellFormed(out error), error);
        }
    }
}
