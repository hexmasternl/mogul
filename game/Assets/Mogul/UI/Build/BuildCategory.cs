namespace Mogul.UI.Build
{
    /// <summary>The build menu's options, in the order the row shows them (spec build-menu).</summary>
    public enum BuildCategory
    {
        Slopes,
        Lifts,
        Accommodation,

        /// <summary>
        /// Service buildings (game-play-build-service-buildings design §7), shared with the ski garden and ski school
        /// of assets-ski-school: one category, one tool, one picker.
        /// </summary>
        Services,

        /// <summary>Restaurants, bars and clubs (game-play-food-drink-catalogue-expansion design §8), after Services.</summary>
        FoodAndDrink,
    }
}
