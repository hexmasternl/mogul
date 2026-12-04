namespace Mogul.Simulation.Accommodation.Options
{
    /// <summary>
    /// The simple star rule (accommodation-options spec "Star rating from options", design §4): the variant's lowest
    /// star (Regular 1, Luxurious 2) plus ⌊3 × enabled ÷ count⌋, and how many more options the next star needs (0 at
    /// the top). Computed on demand, never stored.
    /// </summary>
    public readonly struct StarRating
    {
        public StarRating(int stars, int optionsForNextStar, int maxStars)
        {
            Stars = stars;
            OptionsForNextStar = optionsForNextStar;
            MaxStars = maxStars;
        }

        public int Stars { get; }

        /// <summary>Further options the next star needs; 0 when <see cref="Stars"/> is the variant's top.</summary>
        public int OptionsForNextStar { get; }

        public int MaxStars { get; }

        public static int LowestStar(bool luxurious) => luxurious ? 2 : 1;

        public static StarRating For(bool luxurious, int enabled, int optionCount)
        {
            var lowest = LowestStar(luxurious);
            if (optionCount <= 0)
            {
                return new StarRating(lowest, 0, lowest);
            }

            enabled = System.Math.Max(0, System.Math.Min(enabled, optionCount));
            var stars = lowest + Step(enabled, optionCount);
            var next = 0;
            for (var more = 1; enabled + more <= optionCount; more++)
            {
                if (Step(enabled + more, optionCount) > stars - lowest)
                {
                    next = more;
                    break;
                }
            }

            return new StarRating(stars, next, lowest + 3);
        }

        private static int Step(int enabled, int count) => 3 * enabled / count;
    }

    /// <summary>
    /// What a guest is willing to pay per night at a star rating (accommodation-options spec "Stars set the nightly
    /// value"): the docs/accomodations.md §6 base values, the hotel double room ÷ 2 and the apartment for 4 ÷ 4.
    /// </summary>
    public static class NightlyValue
    {
        private static readonly long[] HotelDoubleRoom = { 50, 70, 95, 150, 260, 450 };
        private static readonly long[] ApartmentForFour = { 70, 90, 120, 170, 260, 400 };

        /// <summary>Taler per guest per night at <paramref name="stars"/> (0 = unrated .. 5).</summary>
        public static double PerGuest(bool hotel, int stars)
        {
            var i = System.Math.Max(0, System.Math.Min(5, stars));
            return hotel ? HotelDoubleRoom[i] / 2.0 : ApartmentForFour[i] / 4.0;
        }
    }
}
