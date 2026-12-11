namespace Mogul.Simulation.Accommodation.Options
{
    /// <summary>
    /// The simple star rule (accommodation-options spec "Star rating from options", design §4): the building's lowest
    /// star plus ⌊(top − lowest) × enabled ÷ count⌋, and how many more options the next star needs (0 at the top). A
    /// Regular apartment or hotel ranges 1–4, a Luxurious one 2–5, a chalet 2–5, a guesthouse 1–4 and a hostel 1–3.
    /// Computed on demand, never stored.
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

        /// <summary>Further options the next star needs; 0 when <see cref="Stars"/> is the building's top.</summary>
        public int OptionsForNextStar { get; }

        public int MaxStars { get; }

        public static int LowestStar(bool luxurious) => luxurious ? 2 : 1;

        /// <summary>The top star of a Regular (4) or Luxurious (5) apartment or hotel.</summary>
        public static int TopStar(bool luxurious) => luxurious ? 5 : 4;

        /// <summary>The lowest star of a lodging type: chalet 2, guesthouse and hostel 1 (lodging-guests "Star range by type").</summary>
        public static int LowestStar(Mogul.Simulation.Accommodation.Lodging.LodgingType type) =>
            type == Mogul.Simulation.Accommodation.Lodging.LodgingType.Chalet ? 2 : 1;

        /// <summary>The top star of a lodging type: chalet 5, guesthouse 4, hostel 3.</summary>
        public static int TopStar(Mogul.Simulation.Accommodation.Lodging.LodgingType type) => type switch
        {
            Mogul.Simulation.Accommodation.Lodging.LodgingType.Chalet => 5,
            Mogul.Simulation.Accommodation.Lodging.LodgingType.Guesthouse => 4,
            _ => 3,
        };

        /// <summary>The Regular (1–4) / Luxurious (2–5) rule of apartments and hotels.</summary>
        public static StarRating For(bool luxurious, int enabled, int optionCount) =>
            For(LowestStar(luxurious), TopStar(luxurious), enabled, optionCount);

        /// <summary>The stars of a lodging building of <paramref name="type"/>.</summary>
        public static StarRating For(Mogul.Simulation.Accommodation.Lodging.LodgingType type, int enabled, int optionCount) =>
            For(LowestStar(type), TopStar(type), enabled, optionCount);

        /// <summary>The stars of a building ranging from <paramref name="lowest"/> to <paramref name="top"/>.</summary>
        public static StarRating For(int lowest, int top, int enabled, int optionCount)
        {
            if (optionCount <= 0)
            {
                return new StarRating(lowest, 0, lowest);
            }

            var steps = System.Math.Max(0, top - lowest);
            enabled = System.Math.Max(0, System.Math.Min(enabled, optionCount));
            var stars = lowest + Step(steps, enabled, optionCount);
            var next = 0;
            for (var more = 1; enabled + more <= optionCount; more++)
            {
                if (Step(steps, enabled + more, optionCount) > stars - lowest)
                {
                    next = more;
                    break;
                }
            }

            return new StarRating(stars, next, lowest + steps);
        }

        private static int Step(int steps, int enabled, int count) => steps * enabled / count;
    }

    /// <summary>
    /// What a guest is willing to pay per night at a star rating (accommodation-options spec "Stars set the nightly
    /// value", lodging-guests "Nightly value per type"): a lookup in the balance file's nightly value tables by
    /// accommodation type, chalet size and stars (game-economy-accommodation-income design D3). A star the table lacks
    /// takes the nearest star present.
    /// </summary>
    public static class NightlyValue
    {
        /// <summary>Taler per guest per night of a hotel (true) or apartment (false) at <paramref name="stars"/>, from the shipped balance.</summary>
        public static double PerGuest(bool hotel, int stars) => PerGuest(Economy.BalanceCatalogue.Shipped, hotel, stars);

        /// <summary>Taler per guest per night of a hotel (true) or apartment (false) at <paramref name="stars"/>.</summary>
        public static double PerGuest(Economy.BalanceParameters balance, bool hotel, int stars) =>
            Of(balance).PerGuest(Economy.NightlyValueTables.KeyOf(hotel), stars);

        /// <summary>Taler per guest per night of a lodging building of <paramref name="type"/> and <paramref name="size"/>, from the shipped balance.</summary>
        public static double PerGuest(Lodging.LodgingType type, Lodging.LodgingSize size, int stars) =>
            PerGuest(Economy.BalanceCatalogue.Shipped, type, size, stars);

        /// <summary>Taler per guest per night of a lodging building: chalets by size, guesthouses and hostels by type.</summary>
        public static double PerGuest(Economy.BalanceParameters balance, Lodging.LodgingType type, Lodging.LodgingSize size, int stars) =>
            Of(balance).PerGuest(Economy.NightlyValueTables.KeyOf(type, size), stars);

        private static Economy.NightlyValueTables Of(Economy.BalanceParameters balance) =>
            (balance ?? Economy.BalanceCatalogue.Shipped).NightlyValues;
    }
}
