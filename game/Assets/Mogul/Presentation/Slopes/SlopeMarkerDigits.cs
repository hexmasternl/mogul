using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Slopes
{
    /// <summary>
    /// The digit atlas for slope number markers (game-play-slope-snow-markers design §5): the digits 0–9 side by side
    /// in one row of <see cref="Cells"/> cells, drawn in code from a 5×7 pixel font (white glyphs in alpha), and the
    /// layout Mogul/SlopeMarker uses to show up to three digits on a disc. <see cref="CellAt"/> mirrors the shader.
    /// </summary>
    public static class SlopeMarkerDigits
    {
        /// <summary>Atlas cells, one per digit 0–9, left to right.</summary>
        public const int Cells = 10;

        /// <summary>The marker material (Mogul/SlopeMarker) under a Resources folder.</summary>
        public const string MaterialResource = "MogulSlopeMarker";

        /// <summary>Most digits a marker shows; larger numbers show their last three digits.</summary>
        public const int MaxDigits = 3;

        public const int CellWidth = 24;
        public const int CellHeight = 32;
        private const int GlyphPixel = 4; // one font pixel is 4×4 texels: 5×7 → 20×28 in a 24×32 cell

        public static readonly int AtlasId = Shader.PropertyToID("_DigitAtlas");
        public static readonly int NumberId = Shader.PropertyToID("_Number");
        public static readonly int ColourId = Shader.PropertyToID("_Colour");

        // 5×7 glyphs, top row first, bit 4 = leftmost column.
        private static readonly byte[][] Glyphs =
        {
            new byte[] { 0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E }, // 0
            new byte[] { 0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E }, // 1
            new byte[] { 0x0E, 0x11, 0x01, 0x02, 0x04, 0x08, 0x1F }, // 2
            new byte[] { 0x1F, 0x02, 0x04, 0x02, 0x01, 0x11, 0x0E }, // 3
            new byte[] { 0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02 }, // 4
            new byte[] { 0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E }, // 5
            new byte[] { 0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E }, // 6
            new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08 }, // 7
            new byte[] { 0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E }, // 8
            new byte[] { 0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C }, // 9
        };

        private static Texture2D _atlas;

        /// <summary>The atlas texture, made on first use.</summary>
        public static Texture2D Atlas => _atlas != null ? _atlas : _atlas = MakeAtlas();

        /// <summary>The number a marker shows: 1–999 (larger numbers show their last three digits, 0 shows 0).</summary>
        public static int Shown(int number) => math.max(0, number) % 1000;

        /// <summary>How many digits a number shows.</summary>
        public static int DigitCount(int number)
        {
            var n = Shown(number);
            return n >= 100 ? 3 : n >= 10 ? 2 : 1;
        }

        /// <summary>The atlas cells of a number's digits, left to right (the cell of a digit is the digit itself).</summary>
        public static int[] CellsOf(int number)
        {
            var n = Shown(number);
            var count = DigitCount(n);
            var cells = new int[count];
            for (var i = count - 1; i >= 0; i--)
            {
                cells[i] = n % 10;
                n /= 10;
            }

            return cells;
        }

        /// <summary>The height of the digit box on the disc face (0–1 of the disc's diameter) for a digit count.</summary>
        public static float BoxHeight(int count) => count >= 3 ? 0.34f : count == 2 ? 0.44f : 0.5f;

        /// <summary>Width of one digit for a box height: the cell's aspect.</summary>
        public static float DigitWidth(float boxHeight) => boxHeight * CellWidth / CellHeight;

        /// <summary>
        /// The atlas cell drawn at a point of the disc face (uv 0–1 across the face, as read by the viewer), or −1
        /// outside the digits. Mirrors MarkerFace in SlopeMarker.shader.
        /// </summary>
        public static int CellAt(int number, float2 uv)
        {
            var n = Shown(number);
            var count = DigitCount(n);
            var h = BoxHeight(count);
            var box = new float2(DigitWidth(h) * count, h);
            var local = (uv - 0.5f + box * 0.5f) / box;
            if (math.any(local < 0f) || math.any(local >= 1f))
            {
                return -1;
            }

            var slot = (int)math.floor(local.x * count);
            return CellsOf(n)[slot];
        }

        private static Texture2D MakeAtlas()
        {
            var width = CellWidth * Cells;
            var tex = new Texture2D(width, CellHeight, TextureFormat.RGBA32, false)
            {
                name = "Slope marker digits",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var clear = new Color(1f, 1f, 1f, 0f);
            var pixels = new Color[width * CellHeight];
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = clear;
            }

            var left = (CellWidth - 5 * GlyphPixel) / 2;
            var bottom = (CellHeight - 7 * GlyphPixel) / 2;
            for (var d = 0; d < Cells; d++)
            {
                for (var row = 0; row < 7; row++)
                {
                    for (var col = 0; col < 5; col++)
                    {
                        if ((Glyphs[d][row] & (1 << (4 - col))) == 0)
                        {
                            continue;
                        }

                        for (var py = 0; py < GlyphPixel; py++)
                        {
                            for (var px = 0; px < GlyphPixel; px++)
                            {
                                var x = d * CellWidth + left + col * GlyphPixel + px;
                                var y = bottom + (6 - row) * GlyphPixel + py; // texture rows run bottom-up
                                pixels[y * width + x] = Color.white;
                            }
                        }
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
