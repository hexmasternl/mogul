using System;
using Mogul.Simulation.Economy;
using Mogul.Simulation.Economy.Banking;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Tests.Lifts;
using NUnit.Framework;

namespace Mogul.Tests.Economy.Banking
{
    /// <summary>The bank inside a running session: build blocks and game-speed independence (game-play-bank-loans tasks 4.5, 4.6).</summary>
    public sealed class BankSessionTests
    {
        private static GameSession NewSession(DateTime start)
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            var session = new GameSession(terrain, terrain.RemovedTrees);
            session.Calendar.Set(InspectionSystem.ToGameSeconds(start));
            return session;
        }

        private static void RunUntil(GameSession session, DateTime end, double frameSeconds)
        {
            while (session.Calendar.LocalDateTime < end)
            {
                session.Advance(frameSeconds);
            }
        }

        [Test]
        public void BuildingOnTheFirstNegativeDay()
        {
            var session = NewSession(new DateTime(2027, 1, 25, 23, 50, 0));
            session.BalanceTaler = -1_500;
            RunUntil(session, new DateTime(2027, 1, 26, 0, 5, 0), 1.0);
            Assert.AreEqual(1, session.Bank.NegativeDays);
            Assert.Less(session.BalanceTaler, 0);
            var check = session.CanAfford(new Quote(new[] { new QuotePart(QuotePartKind.Line, 1_000) }, 0, 0));
            Assert.AreEqual(AffordabilityKind.NegativeBalance, check.Kind);
        }

        /// <summary>The same run at normal speed (one step per frame) and at the highest speed (many steps per frame).</summary>
        private static string Run(double frameSeconds, Action<GameSession> setUp, DateTime start, DateTime end)
        {
            var session = NewSession(start);
            setUp(session);
            RunUntil(session, end, frameSeconds);
            var bank = session.Bank;
            var loans = string.Join(";", System.Linq.Enumerable.Select(bank.Loans, l => l.ToString()));
            return $"{session.BalanceTaler}|{bank.OwedTaler}|{bank.Status}|{bank.NegativeDays}|{bank.WarningDaysLeft}|" +
                   $"{session.Finance.Season.Of(FinanceCategory.Loans)}|{session.Finance.Season.Of(FinanceCategory.LoanRepaid)}|{loans}";
        }

        [Test]
        public void FastForwardThroughAMonthChange()
        {
            void SetUp(GameSession s)
            {
                s.BalanceTaler = 600_000;
                Assert.IsTrue(s.Bank.TakeLoan(300_000, 1).IsOk);
            }

            var start = new DateTime(2027, 1, 25, 8, 0, 0);
            var end = new DateTime(2027, 2, 5, 8, 0, 0);
            var normal = Run(0.1, SetUp, start, end);
            var fast = Run(4.0, SetUp, start, end);
            Assert.AreEqual(normal, fast);
            StringAssert.Contains("11/12", normal, "one payment on 1 February");
        }

        [Test]
        public void FastForwardThrough31DaysBelowZero()
        {
            void SetUp(GameSession s) => s.BalanceTaler = -250_000;
            var start = new DateTime(2027, 2, 2, 8, 0, 0);
            var end = start.AddDays(31);
            var normal = Run(0.1, SetUp, start, end);
            var fast = Run(4.0, SetUp, start, end);
            Assert.AreEqual(normal, fast);
            StringAssert.Contains("Rescue", normal, "the bank forced a rescue loan on day 30");
        }
    }
}
