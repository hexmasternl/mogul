using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Tests.Lifts;
using NUnit.Framework;

namespace Mogul.Tests.Saving
{
    /// <summary>Saving the finance records (game-play-finance-panel task 4.1, format 24).</summary>
    public sealed class FinanceSaveTests
    {
        private static GameSession Reload(GameSession session, System.Action<SaveSnapshot> edit = null)
        {
            var snapshot = SaveFormat.FromJson(SaveFormat.ToJson(session.Capture()));
            edit?.Invoke(snapshot);
            return GameSession.Restore(snapshot, SaveTestWorld.BaseField(), SaveTestWorld.Cover());
        }

        [Test]
        public void RoundTrip_KeepsTotalsBalancesAndHistory()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            var session = new GameSession(terrain, terrain.RemovedTrees);
            var lift = new StructureRef(StructureKind.Lift, 4);
            session.Calendar.Set(Mogul.Simulation.Maintenance.InspectionSystem.ToGameSeconds(new System.DateTime(2027, 1, 20)));
            session.Ledger.Receive(12_000, FinanceCategory.LiftPasses, lift);
            session.Ledger.Book(3_400, FinanceCategory.RunningCosts, lift);
            session.Finance.RecordRide(4);
            session.Finance.ClosingBalances[10] = 1_234;
            session.Finance.MonthIncome[2] = 99;
            session.Finance.History.Add(new SeasonHistory { StartYear = 2025 });
            session.Finance.History[0].Expenses[4] = 7;

            var restored = Reload(session);

            var f = restored.Finance;
            Assert.AreEqual(12_000, f.Today.Of(FinanceCategory.LiftPasses));
            Assert.AreEqual(3_400, f.Season.Of(FinanceCategory.RunningCosts));
            Assert.AreEqual(8_600, f.ThisMonth.Structures[lift].Profit);
            Assert.AreEqual(1, f.RidesToday[4]);
            Assert.AreEqual(1_234, f.ClosingBalances[10]);
            Assert.AreEqual(99, f.MonthIncome[2]);
            Assert.AreEqual(7, f.History[0].Expenses[4]);
            Assert.AreEqual(session.Finance.Date, f.Date);
        }

        [Test]
        public void ARunningCostRemainder_SurvivesAMidHourSave()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            var session = new GameSession(terrain, terrain.RemovedTrees);
            var lift = new StructureRef(StructureKind.Lift, 1);
            var rates = new[] { new RunningCostRate(lift, FinanceCategory.RunningCosts, 100.5) };
            session.RunningCosts.Accrue(1_800, rates, session.Ledger);

            var restored = Reload(session);

            Assert.AreEqual(session.RunningCosts.AccruedTaler, restored.RunningCosts.AccruedTaler, 1e-9);
            Assert.AreEqual(1_800, restored.RunningCosts.SecondsIntoHour);
            restored.RunningCosts.Accrue(1_800, rates, restored.Ledger);
            session.RunningCosts.Accrue(1_800, rates, session.Ledger);
            Assert.AreEqual(session.BalanceTaler, restored.BalanceTaler);
        }

        [Test]
        public void AnOlderSave_LoadsWithEmptyRecords_AndTheBalanceUnchanged()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            var session = new GameSession(terrain, terrain.RemovedTrees);
            session.Ledger.Receive(5_000, FinanceCategory.LiftPasses);

            var restored = Reload(session, s => s.Finance = null);

            Assert.AreEqual(0, restored.Finance.Today.Income);
            Assert.AreEqual(0, restored.Finance.Season.Income);
            Assert.AreEqual(session.BalanceTaler, restored.BalanceTaler);
            restored.Ledger.Receive(10, FinanceCategory.LiftPasses);
            Assert.AreEqual(10, restored.Finance.Today.Income, "the next booking is recorded normally");
        }
    }
}
