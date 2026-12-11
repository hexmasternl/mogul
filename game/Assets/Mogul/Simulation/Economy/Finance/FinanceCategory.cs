using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Economy.Finance
{
    /// <summary>
    /// What a booking was for (game-play-finance-panel design §1): one list for all money. Later changes add their
    /// bookings here (Food &amp; drink and Rentals by game-play-guest-amenities, Ski school by game-play-ski-school-lessons).
    /// The numeric values are saved: never reorder, only append.
    /// </summary>
    public enum FinanceCategory
    {
        // Income
        LiftPasses = 0,
        Accommodation = 1,
        FoodAndDrink = 2,
        SkiSchool = 3,
        Rentals = 4,
        OtherIncome = 5,

        // Expenses
        Construction = 6,
        LandAndPermits = 7,
        RunningCosts = 8,
        Wages = 9,
        Research = 10,
        Snowmaking = 11,
        Loans = 12,
        OtherExpenses = 13,

        // Financing (game-play-bank-loans design §5): neither income nor expense.
        LoanReceived = 14,
        LoanRepaid = 15,

        // Income, appended so saved category indices do not shift (game-play-parking-lot-upgrade D7).
        Parking = 16,
    }

    /// <summary>Whether a category is income, an expense or a financing movement (loan principal in or out).</summary>
    public enum FinanceCategoryKind
    {
        Income,
        Expense,
        Financing,
    }

    /// <summary>Classification and display names of the finance categories.</summary>
    public static class FinanceCategories
    {
        /// <summary>The number of categories.</summary>
        public const int Count = 17;

        private static readonly string[] Names =
        {
            "Lift passes", "Accommodation", "Food & drink", "Ski school", "Rentals", "Other income",
            "Construction", "Land & permits", "Running costs", "Wages", "Research", "Snowmaking", "Loans", "Other expenses",
            "Loan received", "Loan repaid", "Parking",
        };

        /// <summary>Whether <paramref name="category"/> is an income category.</summary>
        public static bool IsIncome(FinanceCategory category) => category <= FinanceCategory.OtherIncome || category == FinanceCategory.Parking;

        /// <summary>Whether <paramref name="category"/> is a financing movement (Loan received, Loan repaid): never income or expense.</summary>
        public static bool IsFinancing(FinanceCategory category) => category == FinanceCategory.LoanReceived || category == FinanceCategory.LoanRepaid;

        /// <summary>Whether <paramref name="category"/> is an expense category.</summary>
        public static bool IsExpense(FinanceCategory category) => !IsIncome(category) && !IsFinancing(category);

        /// <summary>The kind of <paramref name="category"/>: exactly one of income, expense or financing.</summary>
        public static FinanceCategoryKind KindOf(FinanceCategory category) =>
            IsIncome(category) ? FinanceCategoryKind.Income : IsFinancing(category) ? FinanceCategoryKind.Financing : FinanceCategoryKind.Expense;

        /// <summary>The name shown to the player.</summary>
        public static string DisplayName(FinanceCategory category) => Names[(int)category];

        /// <summary>Every category in display order: income first, then expenses, then financing.</summary>
        public static FinanceCategory[] All { get; } = BuildAll();

        private static FinanceCategory[] BuildAll()
        {
            var all = new System.Collections.Generic.List<FinanceCategory>(Count);
            for (var i = 0; i <= (int)FinanceCategory.OtherIncome; i++)
            {
                if ((FinanceCategory)i == FinanceCategory.OtherIncome)
                {
                    all.Add(FinanceCategory.Parking); // Parking sits before Other income (finance-records "Finance categories")
                }

                all.Add((FinanceCategory)i);
            }

            for (var i = (int)FinanceCategory.OtherIncome + 1; i <= (int)FinanceCategory.LoanRepaid; i++)
            {
                all.Add((FinanceCategory)i);
            }

            return all.ToArray();
        }
    }

    /// <summary>
    /// One change of the balance with its category and structure. <see cref="Amount"/> is signed by its effect on the
    /// balance (income positive, expense negative); a refund is a positive amount in an expense category and so lowers
    /// that expense.
    /// </summary>
    public readonly struct FinanceBooking
    {
        public FinanceBooking(long amount, FinanceCategory category, StructureRef? structure = null)
        {
            Amount = amount;
            Category = category;
            Structure = structure;
        }

        /// <summary>The change of the balance in Taler (+ income, - expense).</summary>
        public long Amount { get; }

        public FinanceCategory Category { get; }

        /// <summary>The structure the booking belongs to; null for resort-wide bookings.</summary>
        public StructureRef? Structure { get; }

        /// <summary>
        /// The booking's contribution to its category total: income positive for income categories, spent amount for
        /// expense categories, the money received for Loan received and the principal paid for Loan repaid.
        /// </summary>
        public long CategoryAmount => FinanceCategories.IsIncome(Category) || Category == FinanceCategory.LoanReceived ? Amount : -Amount;

        /// <summary>An expense of <paramref name="expenseTaler"/> (the balance drops).</summary>
        public static FinanceBooking Expense(long expenseTaler, FinanceCategory category, StructureRef? structure = null) =>
            new FinanceBooking(-expenseTaler, category, structure);

        public override string ToString() => $"{Category} {Amount}" + (Structure.HasValue ? " " + Structure.Value : "");
    }
}
