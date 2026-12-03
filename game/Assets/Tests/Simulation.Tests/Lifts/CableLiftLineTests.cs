using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Chair;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The shared chairlift line record (detachable task 1.2): tower heights from the type's range.</summary>
    public sealed class CableLiftLineTests
    {
        private static CableLiftLine Line(int height, int min, int max) =>
            new CableLiftLine("any", new float2(100f, 100f), new float2(100f, 900f), new[] { new ChairTower(400f, height) }, min, max);

        [TestCase(6, true)]
        [TestCase(25, true)]
        [TestCase(5, false)]
        [TestCase(26, false)]
        public void Heights_OutsideTheRange_AreRefused(int height, bool ok)
        {
            Assert.AreEqual(ok, Line(height, 6, 25).IsWellFormed(out var error), error);
            if (!ok)
            {
                StringAssert.Contains("6–25", error);
            }
        }

        [Test]
        public void FixedGripLine_KeepsIts6To20Range_AndItsTypeCheck()
        {
            var line = new ChairLiftLine(ChairLiftCatalogue.QuadId, new float2(100f, 100f), new float2(100f, 900f), new[] { new ChairTower(400f, 21) });
            Assert.IsInstanceOf<CableLiftLine>(line);
            Assert.AreEqual(20, line.MaxTowerHeight);
            Assert.IsFalse(line.IsWellFormed(out var error));
            StringAssert.Contains("6–20", error);
            var unknown = new ChairLiftLine("lift.chair.nope", new float2(100f, 100f), new float2(100f, 900f), new ChairTower[0]);
            Assert.IsFalse(unknown.IsWellFormed(out error));
            StringAssert.Contains("Unknown", error);
        }

        [Test]
        public void SharedSupports_MatchTheFixedGripPath()
        {
            var field = ChairLiftTestLines.Slope(20f);
            var line = ChairLiftTestLines.Line(ChairLiftCatalogue.TripleId, 800f, 200f, 12);
            var path = ChairCablePath.Build(line, field);
            var supports = line.Supports(field, ChairLiftCatalogue.StationCableHeight, out var ground);
            Assert.AreEqual(path.Supports.Count, supports.Length);
            for (var i = 0; i < supports.Length; i++)
            {
                Assert.AreEqual(path.Supports[i], supports[i]);
            }

            Assert.AreEqual(path.TowerGround.Count, ground.Length);
            CollectionAssert.AreEqual(path.HeadMismatches, line.HeadMismatches(supports, ChairCablePath.SagFraction));
        }
    }
}
