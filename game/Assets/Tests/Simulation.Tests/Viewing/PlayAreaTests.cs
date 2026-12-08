using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Viewing;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Viewing
{
    /// <summary>The play-area-bounds scenarios that need no camera (navigation task 1.5).</summary>
    public sealed class PlayAreaTests
    {
        private static AreaDefinition Rect(string id, float x1, float x2, float z1, float z2) =>
            new AreaDefinition(id, id, new[] { new float2(x1, z1), new float2(x2, z1), new float2(x2, z2), new float2(x1, z2) });

        /// <summary>The placeholder areas of design §11.</summary>
        private static PlayAreaDefinition Placeholder() => new PlayAreaDefinition(new[]
        {
            Rect("foot", 1448f, 2648f, 150f, 1350f),
            Rect("lower-slopes", 1248f, 2848f, 1350f, 1800f),
            Rect("west-flank", 600f, 1448f, 400f, 2200f),
            Rect("east-flank", 2648f, 3500f, 400f, 2200f),
            Rect("upper-mountain", 900f, 3200f, 1800f, 3000f),
            Rect("summit", 600f, 3500f, 3000f, 3900f),
        }, "foot", new[] { "lower-slopes", "west-flank", "east-flank", "upper-mountain", "summit" });

        [Test]
        public void ANewGameRevealsOnlyTheStartArea_UnderAQuarterOfTheMap()
        {
            var area = new PlayArea(Placeholder());
            CollectionAssert.AreEqual(new[] { "foot" }, area.Revealed);
            Assert.That(area.Definition.Get("foot").Area, Is.LessThan(0.25f * 4096f * 4096f));
        }

        [Test]
        public void UnionOfTwoTouchingAreas()
        {
            var area = new PlayArea(Placeholder());
            area.Reveal("lower-slopes");
            Assert.IsTrue(area.Contains(new float2(2000f, 600f)), "in foot");
            Assert.IsTrue(area.Contains(new float2(1300f, 1500f)), "in lower-slopes only");
            Assert.IsFalse(area.Contains(new float2(1300f, 600f)), "in neither (west of foot, south of lower-slopes)");
            Assert.IsFalse(area.Contains(new float2(2000f, 3500f)), "summit");
        }

        [Test]
        public void RevealTheNextArea_AddsItAndKeepsTheStart()
        {
            var area = new PlayArea(Placeholder());
            Assert.That(area.RevealNext(), Is.EqualTo("lower-slopes"));
            CollectionAssert.AreEquivalent(new[] { "foot", "lower-slopes" }, area.Revealed);
            Assert.That(area.NextToReveal, Is.EqualTo("west-flank"));
        }

        [Test]
        public void RevealingTwice_ChangesNothing()
        {
            var area = new PlayArea(Placeholder());
            var notices = 0;
            area.AreaRevealed += _ => notices++;
            Assert.IsTrue(area.Reveal("summit"));
            Assert.IsFalse(area.Reveal("summit"));
            Assert.IsFalse(area.Reveal("foot"));
            Assert.That(notices, Is.EqualTo(1));
            CollectionAssert.AreEquivalent(new[] { "foot", "summit" }, area.Revealed);
        }

        [Test]
        public void EverythingRevealed_ThereIsNoNext()
        {
            var area = new PlayArea(Placeholder());
            for (var i = 0; i < 5; i++)
            {
                Assert.IsNotNull(area.RevealNext());
            }

            Assert.IsNull(area.NextToReveal);
            var before = area.Revealed.ToArray();
            Assert.IsNull(area.RevealNext());
            CollectionAssert.AreEqual(before, area.Revealed);
        }

        [Test]
        public void PointQuery_StartAreaInside_SummitOutside()
        {
            var area = new PlayArea(Placeholder());
            Assert.IsTrue(area.Contains(new float2(2048f, 700f)));
            Assert.IsFalse(area.Contains(new float2(2048f, 3500f)));
        }

        [Test]
        public void RevealNotices_TellEveryListenerWhichArea()
        {
            var area = new PlayArea(Placeholder());
            var first = new List<string>();
            var second = new List<string>();
            area.AreaRevealed += first.Add;
            area.AreaRevealed += second.Add;
            area.RevealNext();
            area.Reveal("summit");
            CollectionAssert.AreEqual(new[] { "lower-slopes", "summit" }, first);
            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void ResetToStart_LeavesOnlyTheStartArea()
        {
            var area = new PlayArea(Placeholder());
            var changes = 0;
            area.Changed += () => changes++;
            area.RevealNext();
            area.RevealNext();
            area.ResetToStart();
            CollectionAssert.AreEqual(new[] { "foot" }, area.Revealed);
            Assert.That(changes, Is.EqualTo(3));
            Assert.IsFalse(area.Contains(new float2(2000f, 1500f)));
        }

        [Test]
        public void AConcaveOutline_UsesTheEvenOddRule()
        {
            // A U shape open to the north: the notch between the arms is outside.
            var u = new AreaDefinition("u", "U", new[]
            {
                new float2(0f, 0f), new float2(300f, 0f), new float2(300f, 300f), new float2(200f, 300f),
                new float2(200f, 100f), new float2(100f, 100f), new float2(100f, 300f), new float2(0f, 300f),
            });
            var area = new PlayArea(new PlayAreaDefinition(new[] { u }, "u", Array.Empty<string>()));
            Assert.IsTrue(area.Contains(new float2(50f, 250f)), "west arm");
            Assert.IsTrue(area.Contains(new float2(250f, 250f)), "east arm");
            Assert.IsTrue(area.Contains(new float2(150f, 50f)), "base");
            Assert.IsFalse(area.Contains(new float2(150f, 200f)), "notch");
            Assert.That(area.ClosestPointInside(new float2(150f, 200f)), Is.EqualTo(new float2(150f, 100f)).Or.EqualTo(new float2(100f, 200f)).Or.EqualTo(new float2(200f, 200f)));
        }

        [Test]
        public void AClampSlidesAlongAStraightEdge_ForADiagonalMove()
        {
            var area = new PlayArea(Placeholder());
            // At the north edge of foot (z = 1,350), moving north-east: the clamp keeps the east part of the move.
            var focus = new float2(2000f, 1340f);
            for (var i = 0; i < 10; i++)
            {
                var proposed = focus + new float2(20f, 20f);
                var clamped = area.ClosestPointInside(proposed);
                Assert.That(clamped.y, Is.LessThanOrEqualTo(1350f + 1e-3f), "stops at the edge");
                Assert.That(clamped.x, Is.EqualTo(focus.x + 20f).Within(1e-3f), "slides along it");
                focus = clamped;
            }

            Assert.That(focus.x, Is.EqualTo(2200f).Within(1e-3f));
        }

        [Test]
        public void ANewGame_ReachesUphillToZ1350()
        {
            var area = new PlayArea(Placeholder());
            Assert.IsTrue(area.Contains(new float2(2000f, 1300f)), "below the new north edge");
            Assert.IsFalse(area.Contains(new float2(2000f, 1400f)), "beyond the new north edge");
        }

        [Test]
        public void RevealingLowerSlopes_AddsTheLandAboveZ1350()
        {
            var area = new PlayArea(Placeholder());
            area.Reveal("lower-slopes");
            Assert.IsTrue(area.Contains(new float2(2000f, 1400f)));
        }

        [Test]
        public void FootAndLowerSlopes_TouchAlongZ1350WithoutOverlapping()
        {
            var definition = Placeholder();
            var foot = definition.Get("foot");
            var lower = definition.Get("lower-slopes");
            Assert.That(foot.Outline.Max(p => p.y), Is.EqualTo(1350f));
            Assert.That(lower.Outline.Min(p => p.y), Is.EqualTo(1350f));
            Assert.IsTrue(foot.Contains(new float2(2000f, 1349f)) && !lower.Contains(new float2(2000f, 1349f)), "just below the line is only Foot");
            Assert.IsTrue(lower.Contains(new float2(2000f, 1351f)) && !foot.Contains(new float2(2000f, 1351f)), "just above the line is only Lower slopes");
        }

        [Test]
        public void BadDefinitionsAreRejected()
        {
            Assert.Throws<ArgumentException>(() => new AreaDefinition("a", "A", new[] { float2.zero, new float2(1f, 0f) }));
            Assert.Throws<ArgumentException>(() => new PlayAreaDefinition(new[] { Rect("a", 0, 1, 0, 1) }, "b", null));
            Assert.Throws<ArgumentException>(() => new PlayAreaDefinition(new[] { Rect("a", 0, 1, 0, 1) }, "a", new[] { "c" }));
            Assert.Throws<ArgumentException>(() => new PlayAreaDefinition(new[] { Rect("a", 0, 1, 0, 1), Rect("a", 0, 1, 0, 1) }, "a", null));
        }
    }
}
