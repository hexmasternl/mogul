using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Setup;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Setup
{
    /// <summary>
    /// Sandbox money (game-play-new-game-setup 5.1; spec sandbox-mode "Money is never charged", "Money pill reads
    /// Unlimited"): the ledger records every booking but never moves the balance, and every purchase is allowed. The HUD
    /// pill runs in play mode (SandboxModeTests).
    /// </summary>
    public sealed class SandboxMoneyTests
    {
        private static readonly GameSetup Sandbox = new GameSetup(GameMode.Sandbox, DifficultyValues.Normal);

        private static GameSession Session(GameSetup setup)
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            return new GameSession(terrain, terrain.RemovedTrees, setup: setup);
        }

        [Test]
        public void ExpensiveBuild_IsBuilt_TheBalanceStays_AndTheCostIsRecorded()
        {
            var session = Session(Sandbox);
            Assert.IsTrue(session.IsSandbox);
            Assert.IsTrue(session.Ledger.Unlimited);
            session.BalanceTaler = 1_000; // far below any lift's price
            var plan = session.PlanTowLine(TowLiftCatalogue.TBar, Base, TopFor(640f, 15f));
            var quote = session.QuoteTowLine(plan);
            Assert.Greater(quote.TotalTaler, 1_000);
            Assert.IsTrue(session.CanAfford(quote).IsOk, "every purchase is allowed");

            var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, Base, TopFor(640f, 15f), quote).Execute(session);

            Assert.IsTrue(result.Built, result.Affordability.ToString());
            Assert.AreEqual(1_000, session.BalanceTaler, "the balance does not change");
            Assert.AreEqual(quote.TotalTaler, session.Finance.Today.Of(FinanceCategory.Construction), "the cost is a construction expense in the records");
        }

        [Test]
        public void RunningCostsAndIncome_AreRecorded_WithoutMovingTheBalance()
        {
            var session = Session(Sandbox);
            var start = session.BalanceTaler;
            var changes = 0;
            session.Ledger.BalanceChanged += _ => changes++;
            session.Ledger.Book(5_000, FinanceCategory.Wages);
            session.Ledger.Receive(2_000, FinanceCategory.OtherIncome);
            session.Ledger.BookMany(new[] { FinanceBooking.Expense(300, FinanceCategory.Wages), FinanceBooking.Expense(700, FinanceCategory.Wages) });
            Assert.AreEqual(start, session.BalanceTaler);
            Assert.AreEqual(0, changes);
            Assert.AreEqual(6_000, session.Finance.Today.Of(FinanceCategory.Wages));
            Assert.AreEqual(2_000, session.Finance.Today.Of(FinanceCategory.OtherIncome));
            Assert.AreEqual(long.MaxValue, session.SpendableTaler);
        }

        [Test]
        public void ACareerGame_StillPays()
        {
            var session = Session(GameSetup.CareerNormal);
            Assert.IsFalse(session.Ledger.Unlimited);
            session.BalanceTaler = 1_000;
            var quote = session.QuoteTowLine(session.PlanTowLine(TowLiftCatalogue.TBar, Base, TopFor(640f, 15f)));
            Assert.AreEqual(AffordabilityKind.TooExpensive, session.CanAfford(quote).Kind);
            Assert.AreEqual(1_000, session.SpendableTaler);
        }

        [Test]
        public void ASandboxGame_EarnsNoAchievements()
        {
            Assert.IsFalse(Session(Sandbox).AchievementsEnabled);
            Assert.IsTrue(Session(GameSetup.CareerNormal).AchievementsEnabled);
        }

        [Test]
        public void TheStatusReportsUnlimited_AndTheHudFormatsIt()
        {
            Assert.IsTrue(new Mogul.Simulation.Views.ResortStatus(Mogul.Simulation.Views.ResortStatus.UnlimitedBalance, 0f, 0f, 0f, 0, 0).IsUnlimited);
            Assert.AreEqual("Unlimited", Mogul.UI.Hud.MoneyPillController.UnlimitedText);
        }
    }
}
