namespace Mogul.Simulation.Economy.ResortValue
{
    /// <summary>
    /// The eight factors visitors value a resort by (resort-value.md §3), in the fixed order the reasons use to break
    /// ties.
    /// </summary>
    public enum ResortFactor
    {
        Terrain,
        LiftService,
        PisteQuality,
        SnowConditions,
        FoodAndDrink,
        Accommodation,
        Services,
        ValueForMoney,
    }

    /// <summary>A visitor segment's skill profile (resort-value.md §2): the five skill levels plus freeriders.</summary>
    public enum SkillProfile
    {
        Beginner,
        Novice,
        Intermediate,
        Advanced,
        Expert,
        Freerider,
    }

    /// <summary>A visitor segment's budget (visitors.md §2).</summary>
    public enum VisitorBudget
    {
        Economy,
        Standard,
        Premium,
        Luxury,
    }

    /// <summary>Counts and names of the enums above.</summary>
    public static class ResortFactors
    {
        public const int Count = 8;
        public const int SkillProfileCount = 6;
        public const int BudgetCount = 4;

        /// <summary>The player-readable name of a factor.</summary>
        public static string DisplayName(ResortFactor factor) => factor switch
        {
            ResortFactor.Terrain => "Terrain",
            ResortFactor.LiftService => "Lift service",
            ResortFactor.PisteQuality => "Piste quality",
            ResortFactor.SnowConditions => "Snow conditions",
            ResortFactor.FoodAndDrink => "Food & drink",
            ResortFactor.Accommodation => "Accommodation",
            ResortFactor.Services => "Services",
            _ => "Value for money",
        };

        /// <summary>Terrain and Lift service: the essentials whose lowest score caps a segment's appeal.</summary>
        public static bool IsEssential(ResortFactor factor) => factor == ResortFactor.Terrain || factor == ResortFactor.LiftService;

        /// <summary>The plural name of a skill profile for reason texts ("beginners").</summary>
        public static string Plural(SkillProfile skill) => skill switch
        {
            SkillProfile.Beginner => "beginners",
            SkillProfile.Novice => "novices",
            SkillProfile.Intermediate => "intermediates",
            SkillProfile.Advanced => "advanced skiers",
            SkillProfile.Expert => "experts",
            _ => "freeriders",
        };

        /// <summary>The lower-case name of a budget for reason texts ("economy").</summary>
        public static string Name(VisitorBudget budget) => budget switch
        {
            VisitorBudget.Economy => "economy",
            VisitorBudget.Standard => "standard",
            VisitorBudget.Premium => "premium",
            _ => "luxury",
        };
    }
}
