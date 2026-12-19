using System.Collections.Generic;
using Mogul.Presentation.Lifts;
using NUnit.Framework;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The palette's sign cell (game-art-detail-tow-lifts task 1.3, design D4): white digits on the navy plate where
    /// <see cref="LiftSignGlyphs"/> expects them, and number quads re-pointed at a number.
    /// </summary>
    public sealed class LiftSignGlyphsTests
    {
        private const string PalettePath = "Assets/Mogul/Content/Textures/MogulPalette.png";

        // The 5 x 7 font of art/blender/mogul_blender.py GLYPHS (top row first, bit 4 = leftmost column).
        private static readonly byte[][] Font =
        {
            new byte[] { 0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E },
            new byte[] { 0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E },
            new byte[] { 0x0E, 0x11, 0x01, 0x02, 0x04, 0x08, 0x1F },
            new byte[] { 0x1F, 0x02, 0x04, 0x02, 0x01, 0x11, 0x0E },
            new byte[] { 0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02 },
            new byte[] { 0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E },
            new byte[] { 0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E },
            new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08 },
            new byte[] { 0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E },
            new byte[] { 0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C },
            new byte[] { 0x0F, 0x03, 0x05, 0x09, 0x10, 0x00, 0x00 },
        };

        /// <summary>The UV0 of a glyph cell's corner as Blender writes it (mogul_blender.glyph_uv, 0.05 px inset).</summary>
        private static Vector2 Corner(int glyph, bool right, bool top)
        {
            const float size = LiftSignGlyphs.PaletteSize;
            var x0 = 224f + glyph % 4 * 8f;
            var y1 = 256f - glyph / 4 * 8f;
            return new Vector2((right ? x0 + 7.95f : x0 + 0.05f) / size, (top ? y1 - 0.05f : y1 - 7.95f) / size);
        }

        [Test]
        public void SignCell_HoldsTheDigitsAndThePictogram_WhiteOnNavy()
        {
            var texture = new Texture2D(2, 2);
            texture.LoadImage(System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.dataPath, "..", PalettePath)));
            try
            {
                for (var g = 0; g < Font.Length; g++)
                {
                    for (var r = 0; r < 7; r++)
                    {
                        for (var c = 0; c < 5; c++)
                        {
                            var x = 224 + g % 4 * 8 + 1 + c;
                            var y = 255 - g / 4 * 8 - r;
                            var pixel = (Color32)texture.GetPixel(x, y);
                            var ink = (Font[g][r] & (0x10 >> c)) != 0;
                            Assert.AreEqual(ink ? "ffffff" : "1f2f55", $"{pixel.r:x2}{pixel.g:x2}{pixel.b:x2}", $"glyph {g} row {r} col {c}");
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void GlyphAt_FindsEveryCornerOfEveryGlyph_AndNothingOutside()
        {
            for (var g = 0; g < 16; g++)
            {
                foreach (var right in new[] { false, true })
                {
                    foreach (var top in new[] { false, true })
                    {
                        Assert.AreEqual(g, LiftSignGlyphs.GlyphAt(Corner(g, right, top)), $"glyph {g}");
                    }
                }
            }

            Assert.AreEqual(-1, LiftSignGlyphs.GlyphAt(new Vector2(0.5f / 8f, 0.5f / 8f)));
        }

        [TestCase(1, 0, 1)]
        [TestCase(7, 0, 7)]
        [TestCase(42, 4, 2)]
        [TestCase(123, 2, 3)]
        public void PointAt_MovesTheSlotQuadsToTheDigits(int number, int tens, int ones)
        {
            var uv = new List<Vector2>();
            var positions = new List<Vector3>();
            foreach (var (slot, x) in new[] { (LiftSignGlyphs.TensSlot, -0.1f), (LiftSignGlyphs.OnesSlot, 0.1f) })
            {
                foreach (var right in new[] { false, true })
                {
                    foreach (var top in new[] { false, true })
                    {
                        uv.Add(Corner(slot, right, top));
                        positions.Add(new Vector3(x + (right ? 0.05f : 0f), top ? 0.1f : 0f, 0f));
                    }
                }
            }

            uv.Add(new Vector2(0.1f, 0.1f)); // a palette face: untouched
            positions.Add(Vector3.zero);
            Assert.AreEqual(8, LiftSignGlyphs.PointAt(uv, 0, uv.Count, number));
            Assert.AreEqual(new Vector2(0.1f, 0.1f), uv[8]);
            Assert.AreEqual((tens, ones), LiftSignGlyphs.Read(uv, positions, 0, 8));
            for (var i = 0; i < 4; i++)
            {
                Assert.AreEqual(number % 100 < 10 ? LiftSignGlyphs.Blank : tens, LiftSignGlyphs.GlyphAt(uv[i]), "no leading zero");
                Assert.AreEqual(ones, LiftSignGlyphs.GlyphAt(uv[4 + i]));
            }
        }
    }
}
