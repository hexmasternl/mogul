using System;
using System.Linq;
using Mogul.Simulation.Lifts.Chair;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The chairlift line and cable path (chair task 3.1) and the derived line figures (task 2.2).</summary>
    public sealed class ChairCablePathTests
    {
        [Test]
        public void Path_IsClosed_AndPassesEveryTowerOnBothSides_AtItsHeight()
        {
            var field = ChairLiftTestLines.Slope(20f);
            var line = new ChairLiftLine(ChairLiftCatalogue.DoubleId, new float2(1200f, 200f), new float2(1200f, 800f), new[]
            {
                new ChairTower(120f, 8), new ChairTower(260f, 14), new ChairTower(390f, 11), new ChairTower(500f, 17),
            });
            var path = ChairCablePath.Build(line, field);
            var loop = path.Loop;
            Assert.Less(math.distance(loop.SampleAt(0), loop.SampleAt(loop.SampleCount - 1)), 1e-3f, "closed");
            var frame = line.Frame;
            for (var i = 0; i < line.Towers.Count; i++)
            {
                var tower = line.Towers[i];
                var expected = path.TowerGround[i] + tower.Height;
                foreach (var x in new[] { path.Radius, -path.Radius })
                {
                    var map = frame.ToMap(new float2(x, tower.DistanceAlong));
                    var nearest = Enumerable.Range(0, loop.SampleCount).Select(loop.SampleAt)
                        .OrderBy(p => math.distance(p.xz, map)).First();
                    Assert.Less(math.distance(nearest.xz, map), 1e-2f, $"tower {i} side {x}");
                    Assert.AreEqual(expected, nearest.y, 1e-2f, $"tower {i} at its height, side {x}");
                }
            }

            // Up side at x = +gauge/2: the first point is right of the line.
            var local = frame.ToLocal(loop.SampleAt(0).xz);
            Assert.AreEqual(2f, local.x, 1e-3f);
            Assert.AreEqual(field.AltitudeAt(1200f, 200f) + 3.2f, loop.SampleAt(0).y, 1e-3f, "cable 3.2 m above the station");
            Assert.IsEmpty(path.HeadMismatches);
        }

        [Test]
        public void Quad1000m_LoopIsAbout2016m()
        {
            var path = ChairCablePath.Build(ChairLiftTestLines.Line(ChairLiftCatalogue.QuadId, 1000f, 200f, 6), ChairLiftTestLines.Flat());
            Assert.AreEqual(2016.3, path.Loop.Length, 3.0);
            Assert.AreEqual(3.0, path.LoadLine);
            Assert.AreEqual(path.Loop.UpEnd - 4.0, path.UnloadPoint, 1e-9);
        }

        [Test]
        public void SupportHeadOnAnUpwardBend_IsFlagged()
        {
            // A dip of 40 m in the middle of a flat line.
            var field = ChairLiftTestLines.Field((x, z) => 1500f - 40f * math.exp(-math.pow((z - 500f) / 80f, 2f)));
            ChairLiftLine Line(ChairTowerHead head) => new ChairLiftLine(ChairLiftCatalogue.TripleId, new float2(1200f, 200f), new float2(1200f, 800f),
                new[] { new ChairTower(150f, 12), new ChairTower(300f, 6, head), new ChairTower(450f, 12) });
            Assert.Contains(1, ChairCablePath.Build(Line(ChairTowerHead.Support), field).HeadMismatches.ToArray());
            Assert.IsFalse(ChairCablePath.Build(Line(ChairTowerHead.Compression), field).HeadMismatches.Contains(1));
            Assert.Greater(ChairCablePath.Bend(ChairCablePath.Build(Line(ChairTowerHead.Compression), field).Supports, 2), 0f, "bends upward at the dip");
        }

        [TestCase(5)]
        [TestCase(21)]
        public void InvalidTowerHeights_AreRefused(int height)
        {
            var line = new ChairLiftLine(ChairLiftCatalogue.DoubleId, new float2(1200f, 200f), new float2(1200f, 800f), new[] { new ChairTower(300f, height) });
            Assert.IsFalse(line.IsWellFormed(out var error));
            StringAssert.Contains("6–20", error);
            Assert.Throws<ArgumentException>(() => ChairCablePath.Build(line, ChairLiftTestLines.Flat()));
        }

        [Test]
        public void TowersOutOfOrder_AreRefused()
        {
            var line = new ChairLiftLine(ChairLiftCatalogue.DoubleId, new float2(1200f, 200f), new float2(1200f, 800f),
                new[] { new ChairTower(300f, 10), new ChairTower(200f, 10) });
            Assert.IsFalse(line.IsWellFormed(out _));
        }

        [Test]
        public void Figures_RideTimeRiseGradients_AndRepeatable()
        {
            var flat = new ChairLineFigures(ChairCablePath.Build(ChairLiftTestLines.Line(ChairLiftCatalogue.TripleId, 1200f), ChairLiftTestLines.Flat()), 3.2f);
            Assert.AreEqual(1200f, flat.Length, 1e-3f);
            Assert.AreEqual(375f, flat.RideTimeSeconds, 1e-2f);
            Assert.AreEqual(5, flat.Towers);

            var line = ChairLiftTestLines.Line(ChairLiftCatalogue.QuadId, 800f);
            var field = ChairLiftTestLines.Slope(25f);
            var a = new ChairLineFigures(ChairCablePath.Build(line, field), 3.2f);
            var b = new ChairLineFigures(ChairCablePath.Build(line, field), 3.2f);
            Assert.AreEqual(a, b);
            Assert.AreEqual(800f * math.tan(math.radians(25f)), a.Rise, 0.5f);
            Assert.AreEqual(25f, a.AverageGradientDeg, 0.1f);
            Assert.GreaterOrEqual(a.SteepestGradientDeg, a.AverageGradientDeg);
            Assert.Greater(a.Chairs, 0);
            Assert.AreEqual(ChairLiftFigures.Capacity(ChairLiftCatalogue.Quad, 3.2f, (float)(new ChairLift(1, ChairCablePath.Build(line, field)).ChairSpacing)), a.Capacity, 1e-3f);
        }
    }
}
