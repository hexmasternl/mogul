using System.Linq;
using System.Reflection;
using Mogul.Simulation.Accommodation.Hotels;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Accommodation
{
    /// <summary>The hotel-layout spec: sections per wing, module geometry for both shapes, and rooms (design §2).</summary>
    public sealed class HotelLayoutTests
    {
        private const float Mm = 1e-3f;

        private static HotelLayout Layout(HotelSize size, HotelShape shape, int left, int right, HotelVariant variant = HotelVariant.Regular) =>
            new HotelLayout(HotelCatalogue.Get(size, variant), shape, left, right);

        private static float DirectionDegrees(float2 from, float2 to)
        {
            var d = to - from;
            return math.degrees(math.atan2(d.y, d.x));
        }

        [Test]
        public void Wings_ChangeIndependently()
        {
            var small = Layout(HotelSize.Small, HotelShape.Straight, 1, 1);
            var next = small.WithSections(HotelSide.Right, 1, out var changed);
            Assert.IsTrue(changed);
            Assert.AreEqual(1, next.LeftSections);
            Assert.AreEqual(2, next.RightSections);
            var modules = HotelGeometry.Build(next).Modules;
            Assert.AreEqual(HotelModuleKind.EndCap, modules[modules.Length - 1].Kind);
            Assert.AreEqual(HotelSide.Right, modules[modules.Length - 1].Side);

            next = next.WithSections(HotelSide.Left, -1, out changed);
            Assert.IsTrue(changed);
            Assert.AreEqual(0, next.LeftSections);
            Assert.AreEqual(2, next.RightSections);
        }

        [Test]
        public void PastTheLimit_OrBelowZero_IsUnchangedAndFalse()
        {
            var full = Layout(HotelSize.Small, HotelShape.Straight, 4, 0);
            var next = full.WithSections(HotelSide.Left, 1, out var changed);
            Assert.IsFalse(changed);
            Assert.AreEqual(full, next);
            Assert.AreEqual(4, next.LeftSections);

            next = full.WithSections(HotelSide.Right, -1, out changed);
            Assert.IsFalse(changed);
            Assert.AreEqual(full, next);

            Assert.AreEqual(8, Layout(HotelSize.Large, HotelShape.Angled, 7, 0).WithSections(HotelSide.Left, 5, out changed).LeftSections, "clamped");
            Assert.IsTrue(changed);
            Assert.AreEqual(full, full.WithSections(HotelSide.Centre, 1, out changed));
            Assert.IsFalse(changed);
        }

        [Test]
        public void RemoveToNone_EndCapJoinsTheEntrance()
        {
            var one = Layout(HotelSize.Medium, HotelShape.Straight, 1, 0);
            var none = one.WithSections(HotelSide.Left, -1, out var changed);
            Assert.IsTrue(changed);
            var m = HotelGeometry.Build(none).Modules;
            Assert.AreEqual(HotelModuleKind.EndCap, m[0].Kind);
            Assert.AreEqual(HotelModuleKind.EntranceStraight, m[1].Kind);
            Assert.That(math.distance(m[0].FrontRight, m[1].FrontLeft), Is.LessThan(Mm));
        }

        [Test]
        public void LayoutType_OffersNoWayToChangeStories()
        {
            var members = typeof(HotelLayout).GetMembers(BindingFlags.Public | BindingFlags.Instance).Select(m => m.Name).ToArray();
            Assert.IsFalse(members.Any(n => n.Contains("Stor") || n.Contains("Floor")), string.Join(", ", members));
        }

        [TestCase(HotelShape.Straight)]
        [TestCase(HotelShape.Angled)]
        public void ModuleOrder_EndCapSectionsEntranceSectionsEndCap(HotelShape shape)
        {
            var m = HotelGeometry.Build(Layout(HotelSize.Large, shape, 3, 2)).Modules;
            var entrance = shape == HotelShape.Angled ? HotelModuleKind.EntranceAngled : HotelModuleKind.EntranceStraight;
            var expected = new[]
            {
                HotelModuleKind.EndCap, HotelModuleKind.Section, HotelModuleKind.Section, HotelModuleKind.Section, entrance,
                HotelModuleKind.Section, HotelModuleKind.Section, HotelModuleKind.EndCap,
            };
            CollectionAssert.AreEqual(expected, m.Select(x => x.Kind).ToArray());
            CollectionAssert.AreEqual(new[] { HotelSide.Left, HotelSide.Left, HotelSide.Left, HotelSide.Left, HotelSide.Centre, HotelSide.Right, HotelSide.Right, HotelSide.Right },
                m.Select(x => x.Side).ToArray());
        }

        [Test]
        public void SmallestHotel_IsCapEntranceCap_WithTheEntranceInTheMiddle()
        {
            var m = HotelGeometry.Build(Layout(HotelSize.Small, HotelShape.Straight, 0, 0)).Modules;
            Assert.AreEqual(3, m.Length);
            Assert.AreEqual(HotelModuleKind.EntranceStraight, m[1].Kind);
            Assert.That(math.abs((m[1].FrontLeft.x + m[1].FrontRight.x) * 0.5f), Is.LessThan(Mm));
        }

        [TestCase(HotelShape.Straight, 0, 0)]
        [TestCase(HotelShape.Straight, 3, 5)]
        [TestCase(HotelShape.Angled, 0, 0)]
        [TestCase(HotelShape.Angled, 2, 2)]
        [TestCase(HotelShape.Angled, 8, 1)]
        public void NeighbouringJoints_Coincide(HotelShape shape, int left, int right)
        {
            var m = HotelGeometry.Build(Layout(HotelSize.Large, shape, left, right)).Modules;
            for (var i = 0; i + 1 < m.Length; i++)
            {
                Assert.That(math.distance(m[i].FrontRight, m[i + 1].FrontLeft), Is.LessThan(Mm), $"front joint {i}");
                Assert.That(math.distance(m[i].BackRight, m[i + 1].BackLeft), Is.LessThan(Mm), $"back joint {i}");
            }

            foreach (var x in m)
            {
                Assert.That(math.distance(x.Position, x.FrontLeft), Is.LessThan(Mm), "pivot at the front-left joint corner");
                Assert.AreEqual(HotelGeometry.Depth, math.distance(x.FrontLeft, x.BackLeft), Mm, "left joint face 16 m deep");
                Assert.AreEqual(HotelGeometry.Depth, math.distance(x.FrontRight, x.BackRight), Mm, "right joint face 16 m deep");
                Assert.AreEqual(x.Width, math.distance(x.FrontLeft, x.FrontRight), Mm);
            }
        }

        [Test]
        public void Straight_FrontsAreCollinear()
        {
            var m = HotelGeometry.Build(Layout(HotelSize.Medium, HotelShape.Straight, 3, 3)).Modules;
            foreach (var x in m)
            {
                Assert.AreEqual(0f, x.FrontLeft.y, Mm);
                Assert.AreEqual(0f, x.FrontRight.y, Mm);
                Assert.AreEqual(0f, x.YawDegrees, Mm);
            }
        }

        [Test]
        public void Angled_WingsAre30DegreesApart_WithTheFrontInside()
        {
            var m = HotelGeometry.Build(Layout(HotelSize.Medium, HotelShape.Angled, 2, 2)).Modules;
            var entrance = m[3];
            Assert.AreEqual(HotelModuleKind.EntranceAngled, entrance.Kind);

            // Wing directions, each walked outward from the entrance along the front.
            var left = DirectionDegrees(m[0].FrontRight, m[0].FrontLeft);
            var right = DirectionDegrees(m[6].FrontLeft, m[6].FrontRight);
            Assert.AreEqual(165f, left, 0.01f);
            Assert.AreEqual(15f, right, 0.01f);
            Assert.AreEqual(150f, left - right, 0.01f, "30° bend between the wings");

            // Every module of a wing on one line.
            for (var i = 0; i < 3; i++)
            {
                Assert.AreEqual(left, DirectionDegrees(entrance.FrontLeft, m[i].FrontLeft), 0.01f);
                Assert.AreEqual(right, DirectionDegrees(entrance.FrontRight, m[4 + i].FrontRight), 0.01f);
            }

            // The front is on the inside of the bend: wing ends move toward +Z, the side the front faces.
            Assert.Greater(m[0].FrontLeft.y, 0f);
            Assert.Greater(m[m.Length - 1].FrontRight.y, 0f);
            // The wedge's back edge is longer than its 12 m front.
            Assert.Greater(math.distance(entrance.BackLeft, entrance.BackRight), HotelGeometry.EntranceWidth + 8f);
        }

        [TestCase(HotelShape.Straight)]
        [TestCase(HotelShape.Angled)]
        public void EndCaps_StayAtTheWingEnds_AfterAddingAndRemoving(HotelShape shape)
        {
            var layout = Layout(HotelSize.Large, shape, 2, 2);
            for (var step = 0; step < 6; step++)
            {
                layout = layout.WithSections(step % 2 == 0 ? HotelSide.Right : HotelSide.Left, step < 4 ? 1 : -1, out _);
                var m = HotelGeometry.Build(layout).Modules;
                Assert.AreEqual(HotelModuleKind.EndCap, m[0].Kind);
                Assert.AreEqual(HotelSide.Left, m[0].Side);
                Assert.AreEqual(HotelModuleKind.EndCap, m[m.Length - 1].Kind);
                Assert.AreEqual(HotelSide.Right, m[m.Length - 1].Side);
                Assert.AreEqual(layout.LeftSections + layout.RightSections + 3, m.Length);
                Assert.AreEqual(1, m.Count(x => x.Side == HotelSide.Centre));
            }
        }

        [TestCase(HotelShape.Straight)]
        [TestCase(HotelShape.Angled)]
        public void Outline_IsClosedAroundEveryModule(HotelShape shape)
        {
            var g = HotelGeometry.Build(Layout(HotelSize.Large, shape, 4, 1));
            var o = g.Outline;
            Assert.AreEqual(2 * g.Modules.Length + 2, o.Length);
            Assert.That(math.distance(o[0], g.Modules[0].FrontLeft), Is.LessThan(Mm));
            Assert.That(math.distance(o[o.Length - 1], g.Modules[0].BackLeft), Is.LessThan(Mm));
            foreach (var m in g.Modules)
            {
                foreach (var corner in new[] { m.FrontLeft, m.FrontRight, m.BackRight, m.BackLeft })
                {
                    Assert.IsTrue(o.Any(p => math.distance(p, corner) < Mm), $"{m} corner {corner} on the outline");
                }
            }
        }

        [Test]
        public void RepeatedBuilds_AreIdentical()
        {
            var layout = Layout(HotelSize.Medium, HotelShape.Angled, 5, 2);
            var a = HotelGeometry.Build(layout);
            var b = HotelGeometry.Build(layout);
            CollectionAssert.AreEqual(a.Outline, b.Outline);
            for (var i = 0; i < a.Modules.Length; i++)
            {
                Assert.AreEqual(a.Modules[i].Position, b.Modules[i].Position);
                Assert.AreEqual(a.Modules[i].YawDegrees, b.Modules[i].YawDegrees);
                Assert.AreEqual(a.Modules[i].BackRight, b.Modules[i].BackRight);
            }

            Assert.AreEqual(HotelCapacity.Rooms(layout), HotelCapacity.Rooms(new HotelLayout(layout.DesignId, layout.Shape, 5, 2)));
        }

        [Test]
        public void Rooms_SmallestSmall_18Rooms36Guests()
        {
            var layout = Layout(HotelSize.Small, HotelShape.Straight, 0, 0);
            Assert.AreEqual(18, HotelCapacity.Rooms(layout));
            Assert.AreEqual(36, HotelCapacity.Guests(layout));
        }

        [Test]
        public void Rooms_Medium2And3_Is182_InBothShapesAndVariants()
        {
            foreach (var shape in new[] { HotelShape.Straight, HotelShape.Angled })
            {
                foreach (var variant in new[] { HotelVariant.Regular, HotelVariant.Luxurious })
                {
                    Assert.AreEqual(182, HotelCapacity.Rooms(Layout(HotelSize.Medium, shape, 2, 3, variant)), $"{shape} {variant}");
                }
            }
        }

        [Test]
        public void Rooms_WidestLarge_Is1330()
        {
            var layout = Layout(HotelSize.Large, HotelShape.Straight, 8, 8);
            Assert.AreEqual(1330, HotelCapacity.Rooms(layout));
            Assert.AreEqual(2660, HotelCapacity.Guests(layout));
        }
    }
}
