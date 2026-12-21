using System;
using Mogul.Simulation.Achievements;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Maintenance;
using Mogul.Simulation.Session;
using Mogul.Tests.Lifts;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Achievements
{
    /// <summary>The achievement metrics on a session (game-play-achievements task 1.2; design §2).</summary>
    public sealed class AchievementMetricTests
    {
        internal static GameSession SessionAt(DateTime start)
        {
            var terrain = SyntheticTowTerrain.Slope(15f);
            var session = new GameSession(terrain, terrain.RemovedTrees);
            session.Calendar.Set(InspectionSystem.ToGameSeconds(start));
            return session;
        }

        internal static void RunUntil(GameSession session, DateTime end)
        {
            while (session.Calendar.LocalDateTime < end)
            {
                session.Advance(60.0);
            }
        }

        private static long Measure(GameSession session, string id) =>
            AchievementMetrics.Measure(AchievementCatalogue.Find(id), session.AchievementContext);

        [Test]
        public void EveryCatalogueMetric_IsKnownToTheMeasure()
        {
            var session = MaintenanceTestWorld.Session();
            foreach (var a in AchievementCatalogue.All)
            {
                Assert.DoesNotThrow(() => AchievementMetrics.Measure(a, session.AchievementContext), a.Id);
                Assert.DoesNotThrow(() => AchievementMetrics.Measure(a, session.AchievementContext, new SeasonEndFacts(0, 0, 0, null)), a.Id);
            }
        }

        [Test]
        public void BuildingADetachable_RaisesDetachableLiftsToOne_AndOnlyThatKind()
        {
            var session = MaintenanceTestWorld.Session();
            Assert.AreEqual(0, Measure(session, AchievementCatalogue.FirstDetachableId));

            MaintenanceTestWorld.Detachable(session, new float2(800f, 400f));

            Assert.AreEqual(1, Measure(session, AchievementCatalogue.FirstDetachableId));
            Assert.AreEqual(1, Measure(session, AchievementCatalogue.FirstLiftId), "every lift");
            Assert.AreEqual(0, Measure(session, AchievementCatalogue.FirstChairliftId), "no fixed-grip chairlift");
            Assert.AreEqual(0, Measure(session, AchievementCatalogue.FirstGondolaId));
        }

        [Test]
        public void TowLifts_CountForLifts()
        {
            var session = MaintenanceTestWorld.Session();
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            Assert.AreEqual(1, session.AchievementContext.Lifts(AchievementLiftKind.TowLift));
            Assert.AreEqual(1, Measure(session, AchievementCatalogue.FirstLiftId));
        }

        [Test]
        public void SeasonVisitors_CountTheSeasonsArrivals_AndResetOnTheFirstOfNovember()
        {
            var session = SessionAt(new DateTime(2027, 10, 30, 12, 0, 0));
            for (var i = 0; i < 5; i++)
            {
                session.Statistics.RecordArrival(false, 0);
            }

            RunUntil(session, new DateTime(2027, 10, 31, 12, 0, 0)); // the 30th closes into the season year's days
            session.Statistics.RecordArrival(true, 1);
            Assert.AreEqual(6, Measure(session, AchievementCatalogue.Season10000Id), "closed days plus today");

            RunUntil(session, new DateTime(2027, 11, 1, 0, 10, 0));
            Assert.AreEqual(0, Measure(session, AchievementCatalogue.Season10000Id), "a new season year starts at 0");
            session.Statistics.RecordArrival(false, 0);
            Assert.AreEqual(1, Measure(session, AchievementCatalogue.Season10000Id));
        }

        [Test]
        public void ABreakdown_RaisesTheSeasonBreakdownCount()
        {
            var session = MaintenanceTestWorld.Session();
            var lift = MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            Assert.AreEqual(0, session.AchievementCounters.SeasonBreakdowns);

            Assert.IsTrue(session.Maintenance.BreakDown(lift.Id));

            Assert.AreEqual(1, session.AchievementCounters.SeasonBreakdowns);
        }

        [Test]
        public void Reputation_IsRoundedDown_AndBalanceIsTheLedgers()
        {
            var context = new AchievementContext { Reputation = () => 89.9, Balance = () => 10_000_000 };
            Assert.AreEqual(89, AchievementMetrics.Measure(AchievementCatalogue.Find(AchievementCatalogue.Reputation90Id), context));
            Assert.AreEqual(10_000_000, AchievementMetrics.Measure(AchievementCatalogue.Find(AchievementCatalogue.Balance10MId), context));

            var session = MaintenanceTestWorld.Session();
            session.Ledger.Set(123_456);
            Assert.AreEqual(123_456, Measure(session, AchievementCatalogue.Balance10MId));
        }

        [Test]
        public void SeasonEndChecks_MeasureZero_OutsideASeasonEnd()
        {
            var context = new AchievementContext();
            Assert.AreEqual(0, AchievementMetrics.Measure(AchievementCatalogue.Find(AchievementCatalogue.ProfitableSeasonId), context));
            Assert.AreEqual(0, AchievementMetrics.Measure(AchievementCatalogue.Find(AchievementCatalogue.NoBreakdownsId), context));
        }
    }
}
