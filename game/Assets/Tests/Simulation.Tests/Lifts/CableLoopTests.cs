using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Cable;
using Mogul.Simulation.Lifts.Tow;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Lifts
{
    /// <summary>The shared cable-loop core (chair task 1.1, 1.2): path, drive, carrier ring and figures.</summary>
    public sealed class CableLoopTests
    {
        private static readonly LineFrame Frame = new LineFrame(new float2(100f, 100f), new float2(100f, 600f));

        private static CableLoopPath TwoWheels(float length, float gauge, float sag) =>
            CableLoopBuilder.Loop(Frame, new (float, float)[] { (0f, 1500f), (length, 1700f) }, gauge * 0.5f, sag);

        [Test]
        public void TwoWheelsAndOneSpan_LoopIsTwoSpansPlusTheWheels()
        {
            const float length = 500f;
            const float gauge = 4f;
            var path = TwoWheels(length, gauge, 0f);
            var span = math.length(new float2(length, 200f));
            Assert.AreEqual(2.0 * span + math.PI * gauge, path.Length, 0.05, "2L + πD");

            // With sag the cable is a little longer.
            Assert.Greater(TwoWheels(length, gauge, 0.015f).Length, path.Length);
            Assert.AreEqual(path.SampleAt(0).x, path.SampleAt(path.SampleCount - 1).x, 1e-3f, "closed");
            Assert.AreEqual(path.SampleAt(0).z, path.SampleAt(path.SampleCount - 1).z, 1e-3f, "closed");
        }

        [Test]
        public void Evaluate_ReturnsTheWheelTangents_AtTheMarks()
        {
            var path = TwoWheels(500f, 4f, 0f);
            var right = new float3(Frame.Right.x, 0f, Frame.Right.y);
            var forward = new float3(Frame.Forward.x, 0f, Frame.Forward.y);

            var upStart = path.Evaluate(0.0);
            Assert.AreEqual(CableSide.Up, upStart.Side);
            Assert.AreEqual(2f, math.dot(upStart.Position - new float3(100f, 1500f, 100f), right), 1e-3f, "up side at +gauge/2");
            Assert.Greater(math.dot(upStart.Tangent, forward), 0.9f, "up the line");

            var topIn = path.Evaluate(path.UpEnd + 0.01);
            Assert.AreEqual(CableSide.TopWheel, topIn.Side);
            var downStart = path.Evaluate(path.TopWheelEnd + 0.01);
            Assert.AreEqual(CableSide.Down, downStart.Side);
            Assert.Less(math.dot(downStart.Tangent, forward), -0.9f, "down the line");
            Assert.AreEqual(-2f, math.dot(downStart.Position - new float3(100f, 1500f, 100f), right), 1e-2f, "down side at −gauge/2");
            Assert.AreEqual(CableSide.BaseWheel, path.SideAt(path.DownEnd + 0.01));
            Assert.AreEqual(CableSide.Up, path.SideAt(path.Length + 0.01), "wraps");
            Assert.AreEqual(path.Length - 1.0, path.Ahead(1.0, 0.0), 1e-9);
        }

        [Test]
        public void Drive_RampsAtMostHalfAMetrePerSecondSquared_AndClampsTheSetting()
        {
            var drive = CableDrive.StartedAt(3.2f);
            Assert.AreEqual(0f, drive.Speed);
            var previous = 0f;
            for (var i = 0; i < 100; i++)
            {
                drive.Step(0.1f, 2000.0);
                Assert.LessOrEqual(drive.Speed - previous, 0.05f + 1e-6f);
                previous = drive.Speed;
            }

            Assert.AreEqual(3.2f, drive.Speed, 1e-5f);
            drive.SetTargetSpeed(5f, 3.2f);
            Assert.AreEqual(3.2f, drive.TargetSpeed);
            drive.SetTargetSpeed(0.1f, 3.2f);
            Assert.AreEqual(0.5f, drive.TargetSpeed);
            drive.Running = false;
            var moved = 0.0;
            for (var i = 0; i < 70; i++)
            {
                moved += drive.Step(0.1f, 2000.0);
            }

            Assert.AreEqual(0f, drive.Speed);
            Assert.Less(drive.CableOffset, 2000.0);
            Assert.Greater(moved, 0.0);
        }

        [TestCase(2016.0, 25.6f, 78)]
        [TestCase(100.0, 14f, 7)]
        [TestCase(10.0, 14f, 1)]
        public void CarrierRing_FitsFloorOfLoopOverNominal(double loop, float nominal, int count)
        {
            var ring = new CarrierRing(loop, nominal);
            Assert.AreEqual(count, ring.Count);
            Assert.AreEqual(loop / count, ring.Spacing, 1e-9);
            Assert.GreaterOrEqual(ring.Spacing, math.min(nominal, loop));
            Assert.AreEqual(ring.Spacing * 2 % loop, ring.PositionOf(2, 0.0), 1e-9);
            Assert.AreEqual(0.0, ring.PositionOf(count, 0.0), 1e-6, "wraps");
        }

        [Test]
        public void Figures_ForTowLifts_ThroughTheSharedCore()
        {
            Assert.AreEqual(642.86f, CarrierLiftFigures.Capacity(1, 2.5f, 14f), 0.01f);
            Assert.AreEqual(1080f, CarrierLiftFigures.Capacity(2, 3.0f, 20f), 0.01f);
            Assert.AreEqual(TowLiftFigures.NominalCapacity(TowLiftCatalogue.TBar), CarrierLiftFigures.Capacity(2, 3.0f, 20f));
            Assert.AreEqual(0f, CarrierLiftFigures.Capacity(4, 0f, 25.6f));
            Assert.AreEqual(375f, CarrierLiftFigures.RideTimeSeconds(1200f, 3.2f), 1e-3f);
        }
    }
}
