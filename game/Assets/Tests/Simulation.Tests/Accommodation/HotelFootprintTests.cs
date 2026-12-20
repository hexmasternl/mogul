using Mogul.Simulation.Accommodation.Hotels;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The hotel footprint as one rectangle per module (game-play-hotel-build-tool design D3).</summary>
    public sealed class HotelFootprintTests
    {
        private static HotelLayout Layout(HotelSize size, HotelShape shape, int left, int right) =>
            new HotelLayout(HotelCatalogue.Get(size, HotelVariant.Regular), shape, left, right);

        [Test]
        public void StraightWithoutSections_GivesThreeRectanglesOnOneLine()
        {
            var at = new float2(500f, 400f);
            var rects = HotelFootprint.For(Layout(HotelSize.Small, HotelShape.Straight, 0, 0), at, 0f);
            Assert.AreEqual(3, rects.Length);
            foreach (var r in rects)
            {
                Assert.AreEqual(0f, r.YawDegrees, 1e-4f);
                Assert.AreEqual(at.y - HotelGeometry.Depth * 0.5f, r.Centre.y, 1e-3f, "all on one line behind the entrance front");
                Assert.AreEqual(HotelGeometry.Depth, r.SizeM.y, 1e-4f);
            }

            Assert.AreEqual(at.x - 10f, rects[0].Centre.x, 1e-3f, "left end cap");
            Assert.AreEqual(at.x, rects[1].Centre.x, 1e-3f, "entrance");
            Assert.AreEqual(HotelGeometry.EntranceWidth, rects[1].SizeM.x, 1e-4f);
            Assert.AreEqual(at.x + 10f, rects[2].Centre.x, 1e-3f, "right end cap");
            Assert.IsFalse(rects[0].Overlaps(rects[1]), "neighbouring modules only touch");
            Assert.IsFalse(rects[1].Overlaps(rects[2]));
        }

        [Test]
        public void AngledWings_DifferByThirtyDegrees()
        {
            var rects = HotelFootprint.For(Layout(HotelSize.Medium, HotelShape.Angled, 2, 2), new float2(500f, 400f), 20f);
            Assert.AreEqual(7, rects.Length);
            var left = rects[0].YawDegrees;
            var right = rects[rects.Length - 1].YawDegrees;
            Assert.AreEqual(30f, left - right, 1e-3f);
            Assert.AreEqual(35f, left, 1e-3f, "the hotel's yaw plus the wing's turn");
            Assert.AreEqual(20f, rects[3].YawDegrees, 1e-3f, "the entrance keeps the hotel's yaw");
        }

        [Test]
        public void SameInputs_GiveSameRectangles()
        {
            var layout = Layout(HotelSize.Large, HotelShape.Angled, 3, 5);
            var a = HotelFootprint.For(layout, new float2(812.5f, 1033f), 45f);
            var b = HotelFootprint.For(layout, new float2(812.5f, 1033f), 45f);
            Assert.AreEqual(a.Length, b.Length);
            for (var i = 0; i < a.Length; i++)
            {
                Assert.AreEqual(a[i].Centre, b[i].Centre);
                Assert.AreEqual(a[i].YawDegrees, b[i].YawDegrees);
                Assert.AreEqual(a[i].SizeM, b[i].SizeM);
            }
        }

        [Test]
        public void Rectangles_ContainTheModuleCorners()
        {
            var layout = Layout(HotelSize.Small, HotelShape.Angled, 2, 1);
            var at = new float2(300f, 300f);
            const float yaw = 30f;
            var geometry = HotelGeometry.Build(layout);
            var rects = HotelFootprint.For(geometry, at, yaw);
            for (var i = 0; i < rects.Length; i++)
            {
                var m = geometry.Modules[i];
                foreach (var corner in new[] { m.FrontLeft, m.FrontRight, m.BackRight, m.BackLeft })
                {
                    var world = HotelPlacement.ToWorld(at, yaw, corner);
                    var inward = (HotelPlacement.ToWorld(at, yaw, (m.FrontLeft + m.BackRight) * 0.5f) - world) * 0.001f;
                    Assert.IsTrue(rects[i].Contains(world + inward), $"{m} corner {corner}");
                }
            }
        }
    }
}
