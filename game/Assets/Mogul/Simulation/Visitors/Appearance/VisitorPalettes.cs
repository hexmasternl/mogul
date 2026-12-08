using System.Collections.Generic;

namespace Mogul.Simulation.Visitors.Appearance
{
    /// <summary>
    /// Swatch indices (cells of <c>MogulPalette.png</c>, row * 8 + col, as in <c>art/blender/mogul_blender.py</c>
    /// SWATCHES) for visitor colours (assets-visitor-characters design §1, §7). Swatches already in the palette are
    /// reused where they fit (snow white, signal red, rescue orange, rubber black, concrete grey, copper rust, bark
    /// brown, slate, the instructors' skin tone and timber and hay tones for hair); only the missing colours were added
    /// in cells 48–60.
    /// </summary>
    public static class VisitorPalettes
    {
        /// <summary>Cells in the 8 × 8 palette.</summary>
        public const int SwatchCount = 64;

        /// <summary>The first unused cell (magenta), after the visitor swatches and the gondola cabin colours cabin-green (61) and graphite (62).</summary>
        public const int FirstUnusedSwatch = 63;

        // Existing swatches reused by visitors.
        public const byte Snow = 0;
        public const byte Bark = 4;
        public const byte Timber = 8;
        public const byte TimberDark = 9;
        public const byte Slate = 10;
        public const byte Hay = 12;
        public const byte BarkRed = 17;
        public const byte Concrete = 26;
        public const byte Rubber = 27;
        public const byte Copper = 28;
        public const byte Tyre = 35;
        public const byte SignalRed = 37;
        public const byte RescueOrange = 38;
        public const byte Skin = 42;

        // Swatches added for visitors (task 1.2).
        public const byte Navy = 48;
        public const byte Lemon = 49;
        public const byte Turquoise = 50;
        public const byte Pink = 51;
        public const byte Lime = 52;
        public const byte Olive = 53;
        public const byte Sand = 54;
        public const byte RentalBlue = 55;
        public const byte SkinPale = 56;
        public const byte SkinTan = 57;
        public const byte SkinOlive = 58;
        public const byte SkinBrown = 59;
        public const byte SkinDark = 60;

        /// <summary>Classic: navy, black, red, white, grey.</summary>
        public static readonly byte[] Classic = { Navy, Rubber, SignalRed, Snow, Concrete };

        /// <summary>Bright: lemon yellow, turquoise, pink, orange, lime.</summary>
        public static readonly byte[] Bright = { Lemon, Turquoise, Pink, RescueOrange, Lime };

        /// <summary>Earth: olive, sand, rust, brown, black.</summary>
        public static readonly byte[] Earth = { Olive, Sand, Copper, Bark, Rubber };

        /// <summary>Rental: the resort's rental jacket blue and dark slate trousers.</summary>
        public static readonly byte[] Rental = { RentalBlue, Slate };

        /// <summary>Classic neutrals headwear and accent may use instead of the palette: black, grey, white.</summary>
        public static readonly byte[] Neutrals = { Rubber, Concrete, Snow };

        /// <summary>Six skin tones, light to dark.</summary>
        public static readonly byte[] SkinTones = { SkinPale, Skin, SkinTan, SkinOlive, SkinBrown, SkinDark };

        /// <summary>Six hair colours: black, dark brown, brown, blond, auburn, grey.</summary>
        public static readonly byte[] HairColours = { Tyre, TimberDark, Timber, Hay, BarkRed, Concrete };

        /// <summary>Equipment (skis or board): Bright plus Classic.</summary>
        public static readonly byte[] Equipment = Concat(Bright, Classic);

        private static readonly byte[] ClassicJackets = { Navy, SignalRed, Rubber };
        private static readonly byte[] EarthJackets = { Olive, Copper, Bark };
        private static readonly byte[] RentalJackets = { RentalBlue };

        /// <summary>The clothing colours of a palette.</summary>
        public static IReadOnlyList<byte> Clothing(ClothingPalette palette) => palette switch
        {
            ClothingPalette.Classic => Classic,
            ClothingPalette.Bright => Bright,
            ClothingPalette.Earth => Earth,
            _ => Rental,
        };

        /// <summary>
        /// The colours of a palette a jacket may have: bright or strong, never white or pale, so a visitor is easy to
        /// follow on snow. Always a subset of <see cref="Clothing"/>.
        /// </summary>
        public static IReadOnlyList<byte> Jackets(ClothingPalette palette) => palette switch
        {
            ClothingPalette.Classic => ClassicJackets,
            ClothingPalette.Bright => Bright,
            ClothingPalette.Earth => EarthJackets,
            _ => RentalJackets,
        };

        private static byte[] Concat(byte[] a, byte[] b)
        {
            var result = new byte[a.Length + b.Length];
            a.CopyTo(result, 0);
            b.CopyTo(result, a.Length);
            return result;
        }
    }
}
