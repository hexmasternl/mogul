using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Banking;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Economy.Banking
{
    /// <summary>The collateral value (bank-loans "Collateral value"; game-play-bank-loans task 2.3).</summary>
    public sealed class CollateralTests
    {
        [Test]
        public void BuildingRaisesCollateral()
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            var session = new GameSession(terrain, terrain.RemovedTrees);
            Assert.AreEqual(0, session.Bank.Collateral.TotalTaler);
            var start = session.BalanceTaler;
            var result = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, Base, TopFor(300f, 15f)).Execute(session);
            Assert.IsTrue(result.Built);
            var price = start - session.BalanceTaler;
            Assert.Greater(price, 0);
            Assert.AreEqual(price, session.Bank.Collateral.TotalTaler);
            Assert.AreEqual(price, session.Bank.Collateral.Of(new StructureRef(StructureKind.Lift, result.Lift.Id)));
        }

        /// <summary>No demolish command exists yet; the session's replacement path and a future demolition call <c>Remove</c>.</summary>
        [Test]
        public void DemolishingLowersCollateral()
        {
            var ledger = new Ledger(5_000_000);
            var register = new CollateralRegister(ledger);
            var button = new StructureRef(StructureKind.Lift, 2);
            ledger.Book(494_000, FinanceCategory.Construction, new StructureRef(StructureKind.Lift, 1));
            ledger.Book(131_000, FinanceCategory.Construction, button);
            Assert.AreEqual(625_000, register.TotalTaler);
            Assert.IsTrue(register.Remove(button));
            Assert.AreEqual(494_000, register.TotalTaler);
        }

        [Test]
        public void RefundAndAssignedBuildCost()
        {
            var ledger = new Ledger(5_000_000);
            var register = new CollateralRegister(ledger);
            var lift = new StructureRef(StructureKind.Lift, 1);
            ledger.Book(200_000, FinanceCategory.Construction, lift);
            ledger.Receive(50_000, FinanceCategory.Construction, lift);
            ledger.Book(80_000, FinanceCategory.Construction); // resort-wide until assigned
            Assert.AreEqual(150_000, register.TotalTaler);
            register.AssignBuildCost(new StructureRef(StructureKind.Apartment, 1), 80_000);
            Assert.AreEqual(230_000, register.TotalTaler);
            ledger.Book(10_000, FinanceCategory.RunningCosts, lift);
            Assert.AreEqual(230_000, register.TotalTaler);
        }

        [Test]
        public void LandCounts()
        {
            var ledger = new Ledger(5_000_000);
            var register = new CollateralRegister(ledger);
            ledger.Book(400_000, FinanceCategory.LandAndPermits);
            Assert.AreEqual(400_000, register.TotalTaler);
            Assert.AreEqual(400_000, register.LandTaler);
        }
    }
}
