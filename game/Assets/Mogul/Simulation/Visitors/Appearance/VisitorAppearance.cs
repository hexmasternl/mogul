using System;

namespace Mogul.Simulation.Visitors.Appearance
{
    /// <summary>
    /// A visitor's look (assets-visitor-characters design §1): the character, the clothing palette, one palette swatch
    /// index per <see cref="ColourRegion"/> and a uniform height scale. A small value the visitor record stores and saves.
    /// </summary>
    public readonly struct VisitorAppearance : IEquatable<VisitorAppearance>
    {
        public const float MinHeightScale = 0.94f;
        public const float MaxHeightScale = 1.06f;

        public VisitorAppearance(string characterId, ClothingPalette palette, byte jacket, byte trousers, byte headwear,
            byte accent, byte equipment, byte skin, byte hair, float heightScale)
        {
            CharacterId = characterId;
            Palette = palette;
            Jacket = jacket;
            Trousers = trousers;
            Headwear = headwear;
            Accent = accent;
            Equipment = equipment;
            Skin = skin;
            Hair = hair;
            HeightScale = heightScale;
        }

        /// <summary>A <see cref="VisitorCharacterCatalogue"/> id.</summary>
        public string CharacterId { get; }

        public ClothingPalette Palette { get; }

        public byte Jacket { get; }

        public byte Trousers { get; }

        public byte Headwear { get; }

        public byte Accent { get; }

        public byte Equipment { get; }

        public byte Skin { get; }

        public byte Hair { get; }

        /// <summary>Uniform scale of the character, <see cref="MinHeightScale"/>–<see cref="MaxHeightScale"/>.</summary>
        public float HeightScale { get; }

        /// <summary>The swatch index of a region.</summary>
        public byte this[ColourRegion region] => region switch
        {
            ColourRegion.Jacket => Jacket,
            ColourRegion.Trousers => Trousers,
            ColourRegion.Headwear => Headwear,
            ColourRegion.Accent => Accent,
            ColourRegion.Equipment => Equipment,
            ColourRegion.Skin => Skin,
            ColourRegion.Hair => Hair,
            _ => throw new ArgumentOutOfRangeException(nameof(region)),
        };

        /// <summary>The seven region swatches packed into one value (jacket in the lowest byte), e.g. to compare colour sets.</summary>
        public ulong PackedColours =>
            Jacket | ((ulong)Trousers << 8) | ((ulong)Headwear << 16) | ((ulong)Accent << 24) |
            ((ulong)Equipment << 32) | ((ulong)Skin << 40) | ((ulong)Hair << 48);

        public bool Equals(VisitorAppearance other) =>
            string.Equals(CharacterId, other.CharacterId, StringComparison.Ordinal) && Palette == other.Palette &&
            PackedColours == other.PackedColours && HeightScale.Equals(other.HeightScale);

        public override bool Equals(object obj) => obj is VisitorAppearance other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(CharacterId, Palette, PackedColours, HeightScale);

        public static bool operator ==(VisitorAppearance a, VisitorAppearance b) => a.Equals(b);

        public static bool operator !=(VisitorAppearance a, VisitorAppearance b) => !a.Equals(b);

        public override string ToString() =>
            $"{CharacterId} {Palette} {PackedColours:x14} ×{HeightScale:0.000}";
    }
}
