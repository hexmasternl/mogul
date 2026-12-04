namespace Mogul.Simulation.Visitors.Appearance
{
    /// <summary>One of the 20 base visitor characters (assets-visitor-characters design §1).</summary>
    public readonly struct VisitorCharacter
    {
        public VisitorCharacter(string id, VisitorSex sex, VisitorSport sport, OutfitStyle style, VisitorHeadwear headwear)
        {
            Id = id;
            Sex = sex;
            Sport = sport;
            Style = style;
            Headwear = headwear;
        }

        /// <summary>Fixed id <c>visitor.{sex}.{sport}.{nn}</c>; saved, so it never changes between versions.</summary>
        public string Id { get; }

        public VisitorSex Sex { get; }

        public VisitorSport Sport { get; }

        public OutfitStyle Style { get; }

        public VisitorHeadwear Headwear { get; }

        public override string ToString() => Id;
    }
}
