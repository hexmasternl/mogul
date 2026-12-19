using System.Collections.Generic;
using UnityEngine;

namespace Mogul.Presentation.Lifts
{
    /// <summary>
    /// The sign cell of the palette (game-art-detail-tow-lifts design D4; art/blender/mogul_blender.py SIGN_CELL): the
    /// last 32 px palette cell holds 4 × 4 glyph cells of 8 px, counted left to right from the top: the digits 0–9,
    /// a drag-lift pictogram (10) and blanks (11-15). The models' number quads point their UV0 at the blank glyph 11
    /// (tens) and glyph 1 (ones), so they read "1"; <see cref="PointAt"/> moves them to a number once, when a lift is
    /// built, keeping the tens blank below 10 (no leading zero). No material per instance.
    /// </summary>
    public static class LiftSignGlyphs
    {
        public const int PaletteSize = 256;
        public const int PaletteCells = 8;
        public const int SignCell = 63;
        public const int Grid = 4;
        public const int GlyphPixels = 32 / Grid;
        public const int Pictogram = 10;

        /// <summary>An empty glyph: the tens of a number below 10.</summary>
        public const int Blank = 11;

        /// <summary>The glyph the model's tens digit quad is authored on (blank).</summary>
        public const int TensSlot = Blank;

        /// <summary>The glyph the model's ones digit quad is authored on.</summary>
        public const int OnesSlot = 1;

        private const float CellX = SignCell % PaletteCells * 32f;
        private const float CellTop = (SignCell / PaletteCells + 1) * 32f;

        /// <summary>The glyph (0–15) a UV0 lies in, or -1 outside the sign cell.</summary>
        public static int GlyphAt(Vector2 uv)
        {
            var x = uv.x * PaletteSize - CellX;
            var down = CellTop - uv.y * PaletteSize;
            if (x <= 0f || x >= 32f || down <= 0f || down >= 32f)
            {
                return -1;
            }

            return (int)(down / GlyphPixels) * Grid + (int)(x / GlyphPixels);
        }

        /// <summary>The UV0 offset that moves a point from glyph <paramref name="from"/> to glyph <paramref name="to"/>.</summary>
        public static Vector2 Offset(int from, int to) => new Vector2(
            (to % Grid - from % Grid) * GlyphPixels / (float)PaletteSize,
            -(to / Grid - from / Grid) * GlyphPixels / (float)PaletteSize);

        /// <summary>The two digits a number shows: the last two digits (00–99; 7 shows 07).</summary>
        public static (int Tens, int Ones) Digits(int number)
        {
            var n = Mathf.Abs(number) % 100;
            return (n / 10, n % 10);
        }

        /// <summary>
        /// Moves the UV0 of every vertex in [<paramref name="start"/>, <paramref name="start"/> + <paramref name="count"/>)
        /// that lies on the tens or ones slot glyph to the digits of <paramref name="number"/>. Returns the vertices moved.
        /// </summary>
        public static int PointAt(List<Vector2> uv, int start, int count, int number)
        {
            var (tens, ones) = Digits(number);
            var tensGlyph = Mathf.Abs(number) % 100 < 10 ? Blank : tens;
            var moved = 0;
            for (var i = start; i < start + count; i++)
            {
                var glyph = GlyphAt(uv[i]);
                if (glyph == TensSlot)
                {
                    uv[i] += Offset(TensSlot, tensGlyph);
                    moved++;
                }
                else if (glyph == OnesSlot)
                {
                    uv[i] += Offset(OnesSlot, ones);
                    moved++;
                }
            }

            return moved;
        }

        /// <summary>The digits a mesh's number quads show (tens, ones; a blank tens reads 0), (-1, -1) without any; for tests.</summary>
        public static (int Tens, int Ones) Read(IReadOnlyList<Vector2> uv, IReadOnlyList<Vector3> positions, int start, int count)
        {
            // Two quads side by side: the tens quad is the one further to -X in the mesh's frame.
            var glyphs = new List<(float X, int Glyph)>();
            for (var i = start; i < start + count; i++)
            {
                var g = GlyphAt(uv[i]);
                if (g >= 0 && g <= 9 || g == Blank)
                {
                    glyphs.Add((positions[i].x, g == Blank ? 0 : g));
                }
            }

            if (glyphs.Count == 0)
            {
                return (-1, -1);
            }

            glyphs.Sort((a, b) => a.X.CompareTo(b.X));
            return (glyphs[0].Glyph, glyphs[glyphs.Count - 1].Glyph);
        }
    }
}
