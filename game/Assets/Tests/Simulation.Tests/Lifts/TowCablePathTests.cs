using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;
using Unity.Mathematics;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Lifts
{
    /// <summary>The cable loop (tow lift task 3.1).</summary>
    public sealed class TowCablePathTests
    {
        private static TowCablePath Path(float length = 300f, TowLiftType? type = null)
        {
            var plan = Solve(SyntheticTowTerrain.Slope(15f), TopFor(length, 15f), type);
            Assert.IsTrue(plan.IsValid, string.Join(", ", plan.Issues));
            return new TowCablePath(plan);
        }

        [Test]
        public void Loop_IsClosed()
        {
            var path = Path();
            Assert.Less(math.distance(path.SampleAt(0), path.SampleAt(path.SampleCount - 1)), 1e-3f);
            Assert.Less(math.distance(path.Evaluate(0).Position, path.Evaluate(path.Length).Position), 1e-3f);
            for (var i = 1; i < path.SampleCount; i++)
            {
                Assert.LessOrEqual(math.distance(path.SampleAt(i - 1), path.SampleAt(i)), TowCablePath.MaxSampleSpacing + 1e-3f, $"sample {i}");
            }
        }

        [TestCase(300f, "lift.tow.button")]
        [TestCase(50f, "lift.tow.button")]
        [TestCase(900f, "lift.tow.tbar")]
        public void Length_IsWithin1PercentOf2LPlusPiD(float length, string typeId)
        {
            var type = TowLiftCatalogue.Get(typeId);
            var path = Path(length, type);
            var expected = 2.0 * path.Plan.Length + math.PI * type.Gauge;
            Assert.AreEqual(expected, path.Length, expected * 0.01);
            Assert.AreEqual(path.Plan.LoopLength, path.Length, path.Length * 0.002, "the plan's estimate agrees");
        }

        [Test]
        public void Button300m_LoopIsAbout608m()
        {
            Assert.AreEqual(608.0, Path().Length, 2.0);
        }

        [Test]
        public void UpSideIsRightOfTheLine_DownSideLeft()
        {
            var path = Path();
            var frame = path.Plan.Frame;
            for (var s = 1.0; s < path.Length; s += 7.3)
            {
                var p = path.Evaluate(s);
                var local = frame.ToLocal(p.Position.xz);
                switch (p.Side)
                {
                    case TowCableSide.Up:
                        Assert.AreEqual(1.25f, local.x, 1e-3f, $"s {s}");
                        Assert.Greater(p.Tangent.y, 0f, "the up side climbs");
                        break;
                    case TowCableSide.Down:
                        Assert.AreEqual(-1.25f, local.x, 1e-3f, $"s {s}");
                        Assert.Less(p.Tangent.y, 0f, "the return side descends");
                        break;
                    default:
                        Assert.AreEqual(1.25f, math.length(local - new float2(0f, p.Side == TowCableSide.TopWheel ? path.Plan.HorizontalLength : 0f)), 1e-2f, "on the wheel rim");
                        break;
                }
            }
        }

        [Test]
        public void PassesEveryPolesSheavesWithin1cm()
        {
            var path = Path();
            var frame = path.Plan.Frame;
            foreach (var pole in path.Plan.Poles)
            {
                foreach (var x in new[] { 1.25f, -1.25f })
                {
                    var map = frame.ToMap(new float2(x, pole.DistanceAlong));
                    var sheave = new float3(map.x, pole.CableAltitude, map.y);
                    var nearest = float.MaxValue;
                    for (var i = 0; i < path.SampleCount; i++)
                    {
                        nearest = math.min(nearest, math.distance(path.SampleAt(i), sheave));
                    }

                    Assert.Less(nearest, 0.01f, $"pole at {pole.DistanceAlong:0} m, side {x}");
                }
            }
        }

        [Test]
        public void SidesFollowInOrder()
        {
            var path = Path();
            Assert.AreEqual(TowCableSide.Up, path.SideAt(0.1));
            Assert.AreEqual(TowCableSide.TopWheel, path.SideAt(path.UpEnd + 0.1));
            Assert.AreEqual(TowCableSide.Down, path.SideAt(path.TopWheelEnd + 0.1));
            Assert.AreEqual(TowCableSide.BaseWheel, path.SideAt(path.DownEnd + 0.1));
            Assert.AreEqual(math.PI * 1.25, path.TopWheelEnd - path.UpEnd, 0.01);
            Assert.AreEqual(TowCableSide.Up, path.SideAt(path.Length + 0.1), "wraps");
        }
    }
}
