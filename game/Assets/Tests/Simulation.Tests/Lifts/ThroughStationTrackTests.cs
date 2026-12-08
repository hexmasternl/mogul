using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Detachable;
using NUnit.Framework;

namespace Mogul.Tests.Lifts
{
    /// <summary>The generalised station track with a through station (gondola task 2.1).</summary>
    public sealed class ThroughStationTrackTests
    {
        private const float Factor = 0.05f;
        private const float Ramp = 18f;
        private const double MidSlowStart = 600.0;
        private const double MidSlowEnd = 616.0;

        /// <summary>A 1,200 m line, a base and a top turnaround (8 m slow each side) and a through station on the up side.</summary>
        private static DetachableTrack Track(out CableLoopPath loop)
        {
            loop = DetachableTestLines.Path(DetachableLiftCatalogue.EightId, 1200f).Loop;
            // The same station seen from the down side: mirrored along the line.
            var midDownStart = loop.TopWheelEnd + (loop.UpEnd - MidSlowEnd);
            var stations = new[]
            {
                (loop.DownEnd - 8.0, 8.0),
                (MidSlowStart, MidSlowEnd),
                (loop.UpEnd - 8.0, loop.TopWheelEnd + 8.0),
                (midDownStart, midDownStart + (MidSlowEnd - MidSlowStart)),
            };

            return new DetachableTrack(loop, stations, Factor, Ramp);
        }

        [Test]
        public void ThroughTheMidStation_LeavesAtLineSpeed_PassesSlow_AndRejoinsTheSameSide()
        {
            var track = Track(out var loop);
            const float line = 6f;

            // Leaves the cable at line speed, decelerates, passes the platform at a twentieth, accelerates back.
            Assert.AreEqual(line, line * track.FactorAt(MidSlowStart - Ramp - 0.01), 1e-3f, "on the cable before the station");
            Assert.AreEqual(0.3f, line * track.FactorAt((MidSlowStart + MidSlowEnd) * 0.5), 1e-4f, "past the platform");
            Assert.AreEqual(line, line * track.FactorAt(MidSlowEnd + Ramp + 0.01), 1e-3f, "back on the cable");
            Assert.IsTrue(track.OnRail(MidSlowStart + 1));
            Assert.IsFalse(track.OnRail(MidSlowStart - Ramp - 1));
            Assert.IsFalse(track.OnRail(MidSlowEnd + Ramp + 1));

            // Rejoins the same (up) side.
            Assert.AreEqual(CableSide.Up, loop.SideAt(MidSlowStart - Ramp - 1));
            Assert.AreEqual(CableSide.Up, loop.SideAt(MidSlowEnd + Ramp + 1));

            // No jump in speed: the factor is continuous across every boundary of the station.
            foreach (var x in new[] { MidSlowStart - Ramp, MidSlowStart, MidSlowEnd, MidSlowEnd + Ramp })
            {
                Assert.AreEqual(track.FactorAt(x - 1e-6), track.FactorAt(x + 1e-6), 1e-3f, $"factor at {x}");
            }

            // Deceleration at most 1.0 m/s² at 6 m/s: v dv/dx = line² × (f²)' / 2 = line² × b / 2.
            Assert.LessOrEqual(line * line * track.RampB / 2f, 1.0f + 1e-4f);

            // No jump in position: x(u) is continuous and strictly increasing through the station.
            var u0 = track.UOf(MidSlowStart - Ramp - 5);
            var u1 = track.UOf(MidSlowEnd + Ramp + 5);
            var previous = track.XOf(u0);
            for (var u = u0; u <= u1; u += 0.05)
            {
                var x = track.XOf(u);
                Assert.Greater(x, previous - 1e-9, $"monotonic at u={u}");
                Assert.Less(x - previous, 0.06, $"no jump at u={u}");
                previous = x;
            }

            // Round trip x → u → x.
            for (var x = MidSlowStart - Ramp - 3; x < MidSlowEnd + Ramp + 3; x += 0.7)
            {
                Assert.AreEqual(x, track.XOf(track.UOf(x)), 1e-6, $"round trip at {x}");
            }
        }

        [Test]
        public void TheDownSideStation_SlowsToo_AndTheTurnaroundsStillWork()
        {
            var track = Track(out var loop);
            var (start, end) = track.Stations[3];
            Assert.AreEqual(CableSide.Down, loop.SideAt(start));
            Assert.AreEqual(Factor, track.FactorAt((start + end) * 0.5), 1e-5f);
            Assert.AreEqual(Factor, track.FactorAt(1.0), 1e-5f, "base turnaround");
            Assert.AreEqual(Factor, track.FactorAt(loop.UpEnd + 1.0), 1e-5f, "top turnaround");
            Assert.AreEqual(1f, track.FactorAt(300.0), 1e-5f, "line");
            Assert.AreEqual(17, track.ZoneCount, "the base start, then ramp up, line, ramp down and slow per further station and the wrap");
        }
    }
}
