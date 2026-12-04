using System.Collections.Generic;

namespace Mogul.Simulation.Visitors.Appearance
{
    /// <summary>
    /// Turns a visitor's sex, sport, rental flag and a seed into a look (assets-visitor-characters design §2). Uses its
    /// own SplitMix64 generator, so the same inputs give the same look on every platform and version.
    /// </summary>
    public static class VisitorAppearanceGenerator
    {
        // Palette weights (percent) without rental clothing. Order: Classic, Bright, Earth.
        public const int SnowboardClassicWeight = 20;
        public const int SnowboardBrightWeight = 35;
        public const int SnowboardEarthWeight = 45;
        public const int SkiClassicWeight = 45;
        public const int SkiBrightWeight = 40;
        public const int SkiEarthWeight = 15;

        /// <summary>Chance (percent) that headwear or accent takes a Classic neutral (black, grey, white) instead of the palette.</summary>
        public const int NeutralChance = 50;

        public static VisitorAppearance Create(VisitorSex sex, VisitorSport sport, bool rental, ulong seed)
        {
            var rng = new SplitMix64(seed);

            var characters = VisitorCharacterCatalogue.For(sex, sport);
            var character = characters[rng.Next(characters.Count)];

            var palette = rental ? ClothingPalette.Rental : PickPalette(sport, rng.Next(100));
            var clothing = VisitorPalettes.Clothing(palette);

            var jacket = Pick(VisitorPalettes.Jackets(palette), ref rng);
            var trousers = PickExcept(clothing, jacket, ref rng);
            var headwear = rng.Next(100) < NeutralChance ? Pick(VisitorPalettes.Neutrals, ref rng) : Pick(clothing, ref rng);
            var accent = rng.Next(100) < NeutralChance ? Pick(VisitorPalettes.Neutrals, ref rng) : Pick(clothing, ref rng);
            var equipment = Pick(VisitorPalettes.Equipment, ref rng);
            var skin = Pick(VisitorPalettes.SkinTones, ref rng);
            var hair = Pick(VisitorPalettes.HairColours, ref rng);
            var height = VisitorAppearance.MinHeightScale +
                         (float)(rng.NextDouble() * (VisitorAppearance.MaxHeightScale - VisitorAppearance.MinHeightScale));

            return new VisitorAppearance(character.Id, palette, jacket, trousers, headwear, accent, equipment, skin, hair,
                height);
        }

        /// <summary>The palette for a roll in 0–99 without rental clothing.</summary>
        public static ClothingPalette PickPalette(VisitorSport sport, int roll)
        {
            var (classic, bright) = sport == VisitorSport.Snowboard
                ? (SnowboardClassicWeight, SnowboardBrightWeight)
                : (SkiClassicWeight, SkiBrightWeight);
            if (roll < classic)
            {
                return ClothingPalette.Classic;
            }

            return roll < classic + bright ? ClothingPalette.Bright : ClothingPalette.Earth;
        }

        private static byte Pick(IReadOnlyList<byte> list, ref SplitMix64 rng) => list[rng.Next(list.Count)];

        private static byte PickExcept(IReadOnlyList<byte> list, byte excluded, ref SplitMix64 rng)
        {
            var count = 0;
            foreach (var swatch in list)
            {
                if (swatch != excluded)
                {
                    count++;
                }
            }

            var pick = rng.Next(count);
            foreach (var swatch in list)
            {
                if (swatch != excluded && pick-- == 0)
                {
                    return swatch;
                }
            }

            return excluded;
        }

        /// <summary>SplitMix64 (Steele, Lea, Flood 2014): a tiny, fully specified 64-bit generator.</summary>
        public struct SplitMix64
        {
            private ulong state;

            public SplitMix64(ulong seed)
            {
                state = seed;
            }

            public ulong NextULong()
            {
                unchecked
                {
                    state += 0x9E3779B97F4A7C15UL;
                    var z = state;
                    z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                    z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                    return z ^ (z >> 31);
                }
            }

            /// <summary>Uniform in [0, <paramref name="count"/>).</summary>
            public int Next(int count) => (int)((NextULong() >> 33) * (ulong)count >> 31);

            /// <summary>Uniform in [0, 1).</summary>
            public double NextDouble() => (NextULong() >> 11) * (1.0 / (1UL << 53));
        }
    }
}
