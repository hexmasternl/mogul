using System;
using System.Collections.Generic;
using System.Linq;
using Mogul.UI.MainMenu;
using NUnit.Framework;

namespace Mogul.Tests
{
    /// <summary>Spec main-menu-background: depth motion limits and full coverage of every window shape.</summary>
    public sealed class ParallaxMotionTests
    {
        private const float Width = 1920f;

        /// <summary>A full ambient cycle: both periods repeat together after 47 × 31 s.</summary>
        private static IEnumerable<float> Cycle(float step)
        {
            for (var t = 0f; t <= ParallaxMotion.PeriodX * ParallaxMotion.PeriodY; t += step)
            {
                yield return t;
            }
        }

        [Test]
        public void LayersRunBackToFrontWithIncreasingDepth()
        {
            var layers = ParallaxMotion.Layers;
            Assert.GreaterOrEqual(layers.Count, 6);
            Assert.AreEqual(0f, layers[0].Depth, "the sky does not move");
            Assert.AreEqual(1f, layers[layers.Count - 1].Depth, "the foreground moves most");
            for (var i = 1; i < layers.Count; i++)
            {
                Assert.Greater(layers[i].Depth, layers[i - 1].Depth, layers[i].Name);
                Assert.Less(string.CompareOrdinal(layers[i - 1].Name, layers[i].Name), 0, "file names sort in depth order");
            }
        }

        [Test]
        public void LayersMoveWithNoInput()
        {
            var motion = new ParallaxMotion();
            var a = motion.Foreground(0f, Width);
            var b = motion.Foreground(5f, Width);
            Assert.Greater(Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y), 1f);
        }

        [Test]
        public void NearerLayersMoveAtLeastAsMuch()
        {
            var motion = new ParallaxMotion();
            foreach (var t in Cycle(7.3f))
            {
                var lengths = ParallaxMotion.Layers.Select(l => motion.Offset(l.Depth, t, Width).Length).ToArray();
                for (var i = 1; i < lengths.Length; i++)
                {
                    Assert.GreaterOrEqual(lengths[i], lengths[i - 1] - 1e-4f, $"t={t}");
                }
            }
        }

        [Test]
        public void DriftStaysWithin38PixelsAt1080p()
        {
            var motion = new ParallaxMotion();
            var max = Cycle(0.25f).Max(t => motion.Foreground(t, Width).Length);
            Assert.LessOrEqual(max, 38f);
            Assert.Greater(max, 10f, "the drift is visible");
        }

        [Test]
        public void DriftIsSlowerThan12PixelsPerSecond()
        {
            var motion = new ParallaxMotion();
            const float dt = 0.05f;
            var previous = motion.Foreground(0f, Width);
            foreach (var t in Cycle(dt).Skip(1))
            {
                var now = motion.Foreground(t, Width);
                var speed = MathF.Sqrt((now.X - previous.X) * (now.X - previous.X) + (now.Y - previous.Y) * (now.Y - previous.Y)) / dt;
                Assert.LessOrEqual(speed, 12f, $"t={t}");
                previous = now;
            }
        }

        [Test]
        public void MotionCycleTakesAtLeast20Seconds()
        {
            Assert.GreaterOrEqual(ParallaxMotion.PeriodX, 20f);
            Assert.GreaterOrEqual(ParallaxMotion.PeriodY, 20f);
        }

        [TestCase(1f, 1f)]
        [TestCase(-1f, -1f)]
        [TestCase(1f, -1f)]
        [TestCase(0f, 1f)]
        public void PointerAndDriftTogetherStayWithin2PercentOfWidth(float px, float py)
        {
            var motion = new ParallaxMotion();
            motion.SetPointerTarget(px, py);
            motion.Advance(5f);
            var max = Cycle(0.25f).Max(t => motion.Foreground(t, Width).Length);
            Assert.LessOrEqual(max, ParallaxMotion.MaxDisplacement * Width + 1e-3f);
        }

        [Test]
        public void MouseOnTheRightShiftsLayersLeftNearerMore()
        {
            var still = new ParallaxMotion();
            var motion = new ParallaxMotion();
            motion.SetPointerTarget(1f, 0f);
            Step(motion, 0.5f);

            Assert.GreaterOrEqual(motion.PointerX, 0.98f, "settles within half a second");
            var previousShift = 0f;
            foreach (var layer in ParallaxMotion.Layers.Skip(1))
            {
                var shift = motion.Offset(layer.Depth, 3f, Width).X - still.Offset(layer.Depth, 3f, Width).X;
                Assert.Less(shift, 0f, $"{layer.Name} moves left");
                Assert.LessOrEqual(shift, previousShift, $"{layer.Name} moves at least as far as the layer behind");
                previousShift = shift;
            }
        }

        [Test]
        public void ClearedPointerEasesBackToZero()
        {
            var motion = new ParallaxMotion();
            motion.SetPointerTarget(1f, -1f);
            Step(motion, 1f);
            motion.ClearPointerTarget();
            Step(motion, 0.5f);
            Assert.LessOrEqual(Math.Abs(motion.PointerX), 0.02f);
            Assert.LessOrEqual(Math.Abs(motion.PointerY), 0.02f);
        }

        [Test]
        public void PointerTargetIsClamped()
        {
            var motion = new ParallaxMotion();
            motion.SetPointerTarget(5f, float.NaN);
            Step(motion, 2f);
            Assert.AreEqual(1f, motion.PointerX, 1e-3f);
            Assert.AreEqual(0f, motion.PointerY, 1e-3f);
        }

        private static void Step(ParallaxMotion motion, float seconds)
        {
            const float frame = 1f / 60f;
            for (var t = 0f; t < seconds - 1e-4f; t += frame)
            {
                motion.Advance(frame);
            }
        }
    }

    public sealed class CoverFitTests
    {
        private static readonly (float w, float h)[] Screens =
        {
            (1280, 720), (1920, 1080), (3840, 2160), (1024, 768), (3440, 1440), (2560, 1080), (1280, 1024),
        };

        /// <summary>Offsets at the largest displacement in eight directions, plus none.</summary>
        private static IEnumerable<LayerOffset> Extremes(float width)
        {
            yield return new LayerOffset(0, 0);
            var m = ParallaxMotion.MaxDisplacement * width;
            for (var i = 0; i < 8; i++)
            {
                var a = i * MathF.PI / 4f;
                yield return new LayerOffset(m * MathF.Cos(a), m * MathF.Sin(a));
            }
        }

        [Test]
        public void LayerCoversTheScreenAtEveryExtreme()
        {
            foreach (var (w, h) in Screens)
            {
                var fit = CoverFit.For(w, h);
                var screen = new Box(0, 0, w, h);
                foreach (var offset in Extremes(w))
                {
                    Assert.IsTrue(fit.LayerOnScreen(offset).Contains(screen),
                        $"{w}×{h} offset ({offset.X:0.#}, {offset.Y:0.#}): layer {fit.LayerOnScreen(offset)}");
                }
            }
        }

        [Test]
        public void CompositionSafeBoxStaysVisibleAtEveryExtreme()
        {
            // The spec's range is 4:3 to 21:9; narrower screens (5:4) still get full coverage, tested above.
            foreach (var (w, h) in Screens.Where(s => s.w / s.h >= 4f / 3f - 1e-3f))
            {
                var fit = CoverFit.For(w, h);
                foreach (var offset in Extremes(w))
                {
                    var visible = fit.VisibleArtboard(offset);
                    Assert.IsTrue(visible.Contains(CoverFit.CompositionSafeBox),
                        $"{w}×{h} offset ({offset.X:0.#}, {offset.Y:0.#}): visible {visible}");
                }
            }
        }

        [Test]
        public void LayerIsCentred()
        {
            var fit = CoverFit.For(1920, 1080);
            Assert.AreEqual(1920f / 2f, fit.X + fit.Width / 2f, 0.01f);
            Assert.AreEqual(1080f / 2f, fit.Y + fit.Height / 2f, 0.01f);
        }

        [Test]
        public void ZeroSizedScreenGivesNoFit()
        {
            Assert.IsFalse(CoverFit.For(0, 1080).IsValid);
            Assert.IsFalse(CoverFit.For(float.NaN, 1080).IsValid);
        }
    }

    public sealed class VersionTextTests
    {
        [TestCase("0.3.1", "v0.3.1")]
        [TestCase("v0.3.1", "v0.3.1")]
        [TestCase("V1.0.0", "v1.0.0")]
        [TestCase("0.0.0-dev", "v0.0.0-dev")]
        [TestCase("", "v0.0.0-dev")]
        [TestCase(null, "v0.0.0-dev")]
        [TestCase(" 0.4.0 ", "v0.4.0")]
        public void Formats(string version, string expected) => Assert.AreEqual(expected, VersionText.Format(version));
    }
}

namespace Mogul.Tests
{
    /// <summary>Pointer parallax follows the mouse only: never touch, an unfocused window or a pointer outside it.</summary>
    public sealed class MousePointerRulesTests
    {
        [Test]
        public void MouseInsideTheWindowIsNormalised()
        {
            Assert.IsTrue(Mogul.UI.MainMenu.MousePointerRules.TryNormalise(true, true, 1920, 0, 1920, 1080, out var x, out var y));
            Assert.AreEqual(1f, x, 1e-4f, "right edge");
            Assert.AreEqual(1f, y, 1e-4f, "bottom edge (screen y is up)");
            Mogul.UI.MainMenu.MousePointerRules.TryNormalise(true, true, 960, 540, 1920, 1080, out x, out y);
            Assert.AreEqual(0f, x, 1e-4f);
            Assert.AreEqual(0f, y, 1e-4f);
        }

        [TestCase(false, true, 500f, 500f, TestName = "Touch was used last")]
        [TestCase(true, false, 500f, 500f, TestName = "Window has no focus")]
        [TestCase(true, true, -5f, 500f, TestName = "Pointer left of the window")]
        [TestCase(true, true, 500f, 1200f, TestName = "Pointer above the window")]
        public void NoMouseToFollow(bool mouseIsCurrent, bool focused, float px, float py) =>
            Assert.IsFalse(Mogul.UI.MainMenu.MousePointerRules.TryNormalise(mouseIsCurrent, focused, px, py, 1920, 1080, out _, out _));
    }
}
