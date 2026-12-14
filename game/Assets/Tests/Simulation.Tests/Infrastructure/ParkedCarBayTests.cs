using Mogul.Simulation.Services;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Infrastructure
{
    /// <summary>Parked cars square in their bays (game-play-parked-car-bays).</summary>
    public sealed class ParkedCarBayTests
    {
        /// <summary>The bay centre as worked out before the shared layout (the old BayPosition maths).</summary>
        private static float2 OldBayPosition(BuiltParkingLot lot, int index)
        {
            var perRow = math.max(1, (int)math.floor(lot.SizeM.x / 2.5f));
            var rows = math.max(1, (lot.Spaces + perRow - 1) / perRow);
            var row = index / perRow;
            var col = index % perRow;
            var x = -lot.SizeM.x * 0.5f + (col + 0.5f) * lot.SizeM.x / perRow;
            var y = lot.SizeM.y * 0.5f - (row + 0.5f) * lot.SizeM.y / rows;
            return ServiceBuildingPlacement.ToWorld(lot.Centre, lot.YawDegrees, new float2(x, y));
        }

        [Test]
        public void BayPositions_AreUnchanged_ForTheDefaultLots([Values("parking-lot", "parking-lot-large")] string typeId)
        {
            var lot = new BuiltParkingLot(1, new float2(200f, 200f), 15f, null, typeId);
            Assert.Greater(lot.Spaces, 0);
            for (var i = 0; i < lot.Spaces; i++)
            {
                Assert.That(math.distance(lot.BayPosition(i), OldBayPosition(lot, i)), Is.LessThan(1e-3f), $"bay {i}");
            }
        }

        [Test]
        public void BayFacing_IsTheLotsMinusZ([Values(0f, 15f, 45f, 90f)] float yaw)
        {
            var lot = new BuiltParkingLot(1, new float2(200f, 200f), yaw);
            math.sincos(math.radians(yaw), out var s, out var c);
            var expected = new float2(-s, -c); // local (0, -1) turned by the lot's yaw
            Assert.That(math.distance(lot.BayFacing, expected), Is.LessThan(1e-4f));
            Assert.AreEqual(1f, math.length(lot.BayFacing), 1e-4f);
            var back = math.normalize(lot.Centre - lot.Entrance);
            Assert.AreEqual(1f, math.dot(lot.BayFacing, back), 1e-4f, "away from the entrance, towards the back edge");
        }

        [Test]
        public void EveryBayCentre_LiesInsideTheLot([Values("parking-lot", "parking-lot-large")] string typeId, [Values(0f, 15f, 45f, 90f)] float yaw)
        {
            var type = ParkingLotTypes.Find(typeId);
            for (var x = type.MinSideM; x <= type.MaxSideM + 1e-3f; x += 5f)
            {
                for (var z = type.MinSideM; z <= type.MaxSideM + 1e-3f; z += 5f)
                {
                    var lot = new BuiltParkingLot(1, new float2(500f, 500f), yaw, new float2(x, z), typeId);
                    var footprint = lot.Footprint;
                    var layout = lot.Layout;
                    Assert.AreEqual(lot.Spaces, layout.Spaces);
                    Assert.LessOrEqual(layout.Rows * layout.PerRow, lot.Spaces + layout.PerRow - 1, $"{x} x {z}: no empty row");
                    for (var i = 0; i < lot.Spaces; i++)
                    {
                        Assert.IsTrue(footprint.Contains(lot.BayPosition(i)), $"{x} x {z} bay {i} inside the lot");
                    }
                }
            }
        }
    }
}
