using System;
using Mogul.Simulation.Achievements;
using Mogul.Simulation.Economy.Finance;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Achievements
{
    /// <summary>The season-end checks No breakdowns, Profitable season and Comeback (game-play-achievements task 1.3; design §2).</summary>
    public sealed class AchievementSeasonEndTests
    {
        private static readonly DateTime LastDay = new DateTime(2027, 10, 31, 23, 0, 0); // late, so no breakdown roll can hit the new lifts
        private static readonly DateTime NextSeason = new DateTime(2027, 11, 1, 0, 10, 0);

        private static long Check(GameSession session, string id) =>
            AchievementMetrics.Measure(AchievementCatalogue.Find(id), session.AchievementContext, session.LastSeasonEnd);

        /// <summary>A session on the last day of season year 2026 with <paramref name="lifts"/> tow lifts that ran today.</summary>
        private static (GameSession Session, TowLift[] Lifts) WithRunningLifts(int lifts)
        {
            var session = MaintenanceTestWorld.Session();
            session.Calendar.Set(InspectionSystem.ToGameSeconds(LastDay));
            var built = new TowLift[lifts];
            for (var i = 0; i < lifts; i++)
            {
                built[i] = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f + 400f * i, 400f), 400f);
                session.Statistics.CountLiftMinutes(built[i].Id, 60, true);
            }

            return (session, built);
        }

        [Test]
        public void ThreeLiftsRan_NoneBrokeDown_NoBreakdownsHolds()
        {
            var (session, _) = WithRunningLifts(3);
            Assert.IsNull(session.LastSeasonEnd);

            AchievementMetricTests.RunUntil(session, NextSeason);

            Assert.IsTrue(session.LastSeasonEnd.HasValue, "the season end was stepped over");
            Assert.AreEqual(3, session.LastSeasonEnd.Value.LiftsOperated);
            Assert.AreEqual(0, session.LastSeasonEnd.Value.Breakdowns);
            Assert.AreEqual(1, Check(session, AchievementCatalogue.NoBreakdownsId));
        }

        [Test]
        public void ABreakdown_SpoilsTheSeason_AndTheNextSeasonStartsClean()
        {
            var (session, lifts) = WithRunningLifts(3);
            Assert.IsTrue(session.Maintenance.BreakDown(lifts[1].Id));

            AchievementMetricTests.RunUntil(session, NextSeason);

            Assert.AreEqual(1, session.LastSeasonEnd.Value.Breakdowns);
            Assert.AreEqual(0, Check(session, AchievementCatalogue.NoBreakdownsId));
            Assert.AreEqual(0, session.AchievementCounters.SeasonBreakdowns, "the new season's count starts at 0");
        }

        [Test]
        public void FewerThanThreeLiftsOperated_DoesNotUnlockNoBreakdowns()
        {
            var (session, _) = WithRunningLifts(2);

            AchievementMetricTests.RunUntil(session, NextSeason);

            Assert.AreEqual(2, session.LastSeasonEnd.Value.LiftsOperated);
            Assert.AreEqual(0, session.LastSeasonEnd.Value.Breakdowns);
            Assert.AreEqual(0, Check(session, AchievementCatalogue.NoBreakdownsId));
        }

        [Test]
        public void ASeasonWithProfit_IsProfitable_ButNoComebackWithoutAnEarlierLoss()
        {
            var session = AchievementMetricTests.SessionAt(LastDay);
            session.Ledger.Receive(50_000, FinanceCategory.OtherIncome);

            AchievementMetricTests.RunUntil(session, NextSeason);

            Assert.Greater(session.LastSeasonEnd.Value.Profit, 0);
            Assert.IsNull(session.LastSeasonEnd.Value.PreviousProfit, "the game's first season");
            Assert.AreEqual(1, Check(session, AchievementCatalogue.ProfitableSeasonId));
            Assert.AreEqual(0, Check(session, AchievementCatalogue.ComebackId));
        }

        [Test]
        public void ALoss_ThenAProfit_IsAComeback()
        {
            var session = AchievementMetricTests.SessionAt(LastDay);
            session.Ledger.Book(20_000, FinanceCategory.OtherExpenses);
            AchievementMetricTests.RunUntil(session, NextSeason);
            Assert.Less(session.LastSeasonEnd.Value.Profit, 0);
            Assert.AreEqual(0, Check(session, AchievementCatalogue.ProfitableSeasonId), "a loss is not profitable");
            Assert.AreEqual(0, Check(session, AchievementCatalogue.ComebackId));

            session.Calendar.Set(InspectionSystem.ToGameSeconds(new DateTime(2028, 10, 31, 23, 0, 0)));
            session.Ledger.Receive(80_000, FinanceCategory.OtherIncome);
            AchievementMetricTests.RunUntil(session, new DateTime(2028, 11, 1, 0, 10, 0));

            Assert.Greater(session.LastSeasonEnd.Value.Profit, 0);
            Assert.Less(session.LastSeasonEnd.Value.PreviousProfit.Value, 0);
            Assert.AreEqual(1, Check(session, AchievementCatalogue.ProfitableSeasonId));
            Assert.AreEqual(1, Check(session, AchievementCatalogue.ComebackId));
        }

        [Test]
        public void SeasonEndFacts_DecideTheChecks()
        {
            var noBreakdowns = AchievementCatalogue.Find(AchievementCatalogue.NoBreakdownsId);
            var comeback = AchievementCatalogue.Find(AchievementCatalogue.ComebackId);
            var context = new AchievementContext();
            Assert.AreEqual(1, AchievementMetrics.Measure(noBreakdowns, context, new SeasonEndFacts(3, 0, 0, null)));
            Assert.AreEqual(0, AchievementMetrics.Measure(noBreakdowns, context, new SeasonEndFacts(2, 0, 0, null)));
            Assert.AreEqual(0, AchievementMetrics.Measure(noBreakdowns, context, new SeasonEndFacts(5, 1, 0, null)));
            Assert.AreEqual(1, AchievementMetrics.Measure(comeback, context, new SeasonEndFacts(0, 0, 1, -1)));
            Assert.AreEqual(0, AchievementMetrics.Measure(comeback, context, new SeasonEndFacts(0, 0, 1, 0)), "break-even is no loss");
            Assert.AreEqual(0, AchievementMetrics.Measure(comeback, context, new SeasonEndFacts(0, 0, 0, -1)), "no profit");
        }
    }
}
