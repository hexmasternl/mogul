using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Services;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>The read-only income categories view (game-play-ski-rental-and-shop task 7.1).</summary>
    public sealed class IncomeCategoriesTests
    {
        private static readonly StructureRef Rental = new StructureRef(StructureKind.Retail, 1);
        private static readonly StructureRef Shop = new StructureRef(StructureKind.Retail, 2);

        [Test]
        public void ADayWithPassesRentalAndShopSales_ListsThemPerCategory()
        {
            var income = new VisitorIncome();
            income.StartDay(3);
            income.LiftPass(900);
            income.Rental(Rental, 200);
            income.Shop(Shop, 15); // 25 % of Tl 60 in sales
            var view = new IncomeCategories(income);

            CollectionAssert.AreEqual(new[] { "Accommodation", "Lift passes", "Rental", "Shops", "Ski school", "Lockers", "Food & drink" }, view.All().Select(c => c.Name).ToArray());
            Assert.AreEqual(900, view.Get(IncomeCategories.LiftPasses).Today);
            Assert.AreEqual(200, view.Get(IncomeCategories.Rental).Today);
            Assert.AreEqual(15, view.Get(IncomeCategories.Shops).Today);
            Assert.AreEqual(0, view.Get(IncomeCategories.Accommodation).Today);
            Assert.AreEqual(200, income.ByRetailToday[Rental]);

            income.StartDay(4);
            Assert.AreEqual(0, view.Get(IncomeCategories.Rental).Today, "today resets with the day");
            Assert.AreEqual(200, view.Get(IncomeCategories.Rental).Season);
            Assert.AreEqual(15, view.Get(IncomeCategories.Shops).Season);
            Assert.AreEqual(15, income.ByRetailSeason[Shop]);
            Assert.IsFalse(income.ByRetailToday.ContainsKey(Shop));
        }

        [Test]
        public void RentalAndShopIncome_SurviveASave()
        {
            var session = BuildServiceBuildingCommandTests.Session();
            session.Visitors.Income.StartDay(0);
            session.Visitors.Income.Rental(Rental, 100);
            session.Visitors.Income.Shop(Shop, 10);
            var restored = BuildServiceBuildingCommandTests.Session();
            restored.RestoreFrom(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())));
            var income = restored.Visitors.Income;
            Assert.AreEqual(100, income.RentalToday);
            Assert.AreEqual(100, income.RentalSeason);
            Assert.AreEqual(10, income.ShopToday);
            Assert.AreEqual(10, income.ShopSeason);
            Assert.AreEqual(100, income.ByRetailToday[Rental]);
            Assert.AreEqual(10, income.ByRetailSeason[Shop]);
        }
    }
}
