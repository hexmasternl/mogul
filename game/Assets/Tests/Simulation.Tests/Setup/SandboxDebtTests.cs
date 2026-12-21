using System;
using Mogul.Simulation.Economy.Banking;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Milestones;
using Mogul.Simulation.Session;
using Mogul.Simulation.Setup;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using static Mogul.Tests.Lifts.TowLineSolverTests;

namespace Mogul.Tests.Setup
{
    /// <summary>
    /// No debt in Sandbox and the rest of the game unchanged (game-play-new-game-setup 5.3; spec sandbox-mode "No warnings",
    /// "Visitors still judge the resort", "Tutorial skipped"): the debt rules and loans are off, milestone Taler rewards
    /// are recorded as income without moving the balance, and the visitor simulation is set up as in a Career game.
    /// </summary>
    public sealed class SandboxDebtTests
    {
        private static readonly GameSetup Sandbox = new GameSetup(GameMode.Sandbox, DifficultyValues.Normal);

        private static GameSession Session(GameSetup setup)
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            return new GameSession(terrain, terrain.RemovedTrees, setup: setup);
        }

        [Test]
        public void NoWarnings_ASeasonBelowZero_BringsNoDebtRulesOrLoans()
        {
            var session = Session(Sandbox);
            session.BalanceTaler = -500_000; // even a save that somehow went below zero
            var changes = 0;
            session.Bank.Changed += () => changes++;
            var day = new DateTime(2026, 11, 1);
            for (var i = 0; i < 150; i++)
            {
                day = day.AddDays(1);
                session.Bank.OnDayChanged(day, session.BalanceTaler);
            }

            Assert.AreEqual(DebtStatus.Normal, session.Bank.Status, "no bankruptcy warning or administration");
            Assert.AreEqual(0, session.Bank.NegativeDays);
            Assert.IsEmpty(session.Bank.Loans, "no rescue loan");
            Assert.AreEqual(0, changes, "no bank change to notify");
            Assert.AreEqual(0, session.Finance.Today.Of(FinanceCategory.Loans), "no overdraft interest");
            Assert.AreEqual(-500_000, session.BalanceTaler);

            var borrow = session.Bank.CanBorrow();
            Assert.AreEqual(BankRefusal.Sandbox, borrow.Refusal, "no loans in Sandbox");
            Assert.AreEqual(Bank.SandboxReason, borrow.Reason);
            Assert.IsFalse(session.Bank.TakeLoan(session.Bank.Tuning.AmountStepTaler, 1).IsOk);
        }

        [Test]
        public void ACareerGame_StillRunsTheDebtRules()
        {
            var session = Session(GameSetup.CareerNormal);
            Assert.IsFalse(session.Bank.Disabled);
            session.BalanceTaler = -500_000;
            session.Bank.OnDayChanged(new DateTime(2026, 11, 2), session.BalanceTaler);
            Assert.Greater(session.Bank.NegativeDays, 0);
        }

        [Test]
        public void MilestoneTalerRewards_AreIncome_WithoutMovingTheBalance()
        {
            var session = Session(Sandbox);
            var start = session.BalanceTaler;
            var plan = session.PlanTowLine(TowLiftCatalogue.TBar, Base, TopFor(640f, 15f));
            var built = new BuildTowLiftCommand(TowLiftCatalogue.TBarId, Base, TopFor(640f, 15f), session.QuoteTowLine(plan)).Execute(session);
            Assert.IsTrue(built.Built);
            session.Milestones.Evaluate();

            Assert.IsTrue(session.Milestones.IsCompleted(MilestoneCatalogue.FirstLiftId), "milestones still track progress");
            Assert.IsTrue(session.Milestones.Claim(MilestoneCatalogue.FirstLiftId), "the reward is claimed");
            var reward = ((TalerGrant)MilestoneCatalogue.Find(MilestoneCatalogue.FirstLiftId).Reward).Taler;
            Assert.GreaterOrEqual(session.Finance.Today.Of(FinanceCategory.OtherIncome), reward, "the reward is recorded as income");
            Assert.AreEqual(start, session.BalanceTaler, "the balance does not move");
        }

        [Test]
        public void VisitorsStillJudgeTheResort_TheVisitorSimulationIsSetUpAsInACareerGame()
        {
            var sandbox = Session(Sandbox);
            var career = Session(GameSetup.CareerNormal);
            Assert.AreEqual(career.Visitors.DemandFactor, sandbox.Visitors.DemandFactor, "Normal demand");
            Assert.AreSame(career.Visitors.Money, sandbox.Visitors.Money, "the same visitor money numbers: prices are judged the same way");
            Assert.AreEqual(career.PassPrices.Get(Mogul.Simulation.Economy.PassPrices.OneDayId), sandbox.PassPrices.Get(Mogul.Simulation.Economy.PassPrices.OneDayId));
            Assert.AreEqual(career.Difficulty.BreakdownRate, sandbox.Difficulty.BreakdownRate, "Normal breakdowns");
            Assert.AreEqual(career.Weather.Harshness, sandbox.Weather.Harshness, "Normal weather");
        }

        [Test]
        public void TutorialSkipped_ThereIsNoTutorialInASandboxGame()
        {
            // The first-lift tutorial (game-play-first-lift-tutorial) is not in the code yet: nothing can start. When it
            // lands it must check GameSession.IsSandbox; this test then gains its real check.
            var session = Session(Sandbox);
            Assert.IsTrue(session.IsSandbox);
            Assert.IsNull(typeof(GameSession).Assembly.GetType("Mogul.Simulation.Tutorial.TutorialSystem"), "no tutorial system yet");
        }
    }
}
