namespace Mogul.Simulation.Visitors.Appearance
{
    /// <summary>A visitor's sex; picks the body model (assets-visitor-characters design §1).</summary>
    public enum VisitorSex
    {
        Female,
        Male,
    }

    /// <summary>The sport a visitor character is dressed and animated for. The profile's "none" is out of scope here.</summary>
    public enum VisitorSport
    {
        Ski,
        Snowboard,
    }

    /// <summary>How a character's clothes are cut.</summary>
    public enum OutfitStyle
    {
        TwoPiece,
        OnePiece,
        Baggy,
    }

    /// <summary>What a character wears on the head; coloured by the <see cref="ColourRegion.Headwear"/> region.</summary>
    public enum VisitorHeadwear
    {
        Helmet,
        Beanie,
        Cap,
        Hood,
    }

    /// <summary>The four clothing palettes a look's clothing colours come from.</summary>
    public enum ClothingPalette
    {
        Classic,
        Bright,
        Earth,
        Rental,
    }

    /// <summary>
    /// The seven colour regions every character has. The value is the region number stored in the mesh's vertex colour
    /// (R channel); 7 marks fixed-colour parts (design §5).
    /// </summary>
    public enum ColourRegion
    {
        Jacket,
        Trousers,
        Headwear,
        Accent,
        Equipment,
        Skin,
        Hair,
    }
}
