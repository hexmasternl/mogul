using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Visitors
{
    /// <summary>One income category with its figures today and this season (whole Taler).</summary>
    public readonly struct IncomeCategory
    {
        public IncomeCategory(string name, long today, long season)
        {
            Name = name;
            Today = today;
            Season = season;
        }

        public string Name { get; }

        public long Today { get; }

        public long Season { get; }
    }

    /// <summary>
    /// A read-only view of the visitors' income by category (game-play-ski-rental-and-shop design §5): accommodation,
    /// lift passes, rental and shops, today and this season. The finance panel and details panels read figures here
    /// without touching visitor internals.
    /// </summary>
    public sealed class IncomeCategories
    {
        public const string Accommodation = "Accommodation";
        public const string LiftPasses = "Lift passes";
        public const string Rental = "Rental";
        public const string Shops = "Shops";

        private readonly VisitorIncome _income;

        public IncomeCategories(VisitorIncome income) => _income = income ?? throw new ArgumentNullException(nameof(income));

        /// <summary>The categories in order: Accommodation, Lift passes, Rental, Shops, Ski school, Lockers, Food &amp; drink. A new list per call.</summary>
        public IReadOnlyList<IncomeCategory> All() => new[]
        {
            new IncomeCategory(Accommodation, _income.AccommodationToday, _income.AccommodationSeason),
            new IncomeCategory(LiftPasses, _income.LiftPassToday, _income.LiftPassSeason),
            new IncomeCategory(Rental, _income.RentalToday, _income.RentalSeason),
            new IncomeCategory(Shops, _income.ShopToday, _income.ShopSeason),
            new IncomeCategory(SkiSchool, _income.SkiSchoolToday, _income.SkiSchoolSeason),
            new IncomeCategory(Lockers, _income.LockersToday, _income.LockersSeason),
            new IncomeCategory(FoodAndDrink, _income.FoodAndDrinkToday, _income.FoodAndDrinkSeason),
        };

        /// <summary>Paid venue visits (game-play-food-drink-catalogue-expansion design §4).</summary>
        public const string FoodAndDrink = "Food & drink";

        /// <summary>Locker rentals (game-play-guest-amenities design §6); booked under Other income in the ledger.</summary>
        public const string Lockers = "Lockers";

        /// <summary>Lesson payments (game-play-ski-school-lessons design §7).</summary>
        public const string SkiSchool = "Ski school";

        /// <summary>The category named <paramref name="name"/>.</summary>
        public IncomeCategory Get(string name)
        {
            foreach (var c in All())
            {
                if (c.Name == name)
                {
                    return c;
                }
            }

            throw new KeyNotFoundException($"No income category '{name}'.");
        }
    }
}
