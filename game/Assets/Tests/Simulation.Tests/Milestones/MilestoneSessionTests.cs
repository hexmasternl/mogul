using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Milestones;
using Mogul.Tests.Maintenance;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Milestones
{
    /// <summary>The milestones on a game session (game-play-milestones tasks 2.2–2.4).</summary>
    public sealed class MilestoneSessionTests
    {
        private static void StepOverMidnight(Mogul.Simulation.Session.GameSession session)
        {
            session.Calendar.Set((session.Calendar.GameSeconds / 86_400 + 1) * 86_400 - 1);
            session.Step();
        }

        [Test]
        public void BuildingAFirstTowLift_WhilePaused_CompletesFirstLiftAtOnce()
        {
            var session = MaintenanceTestWorld.Session();
            var calendar = session.Calendar.GameSeconds;
            Assert.AreEqual(MilestoneStatus.Active, session.Milestones.StatusOf(MilestoneCatalogue.FirstLiftId));

            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);

            Assert.AreEqual(calendar, session.Calendar.GameSeconds, "no game time passed");
            Assert.AreEqual(MilestoneStatus.Completed, session.Milestones.StatusOf(MilestoneCatalogue.FirstLiftId));
            Assert.AreEqual(calendar, session.Milestones.StateOf(MilestoneCatalogue.FirstLiftId).CompletedAt);
        }

        [Test]
        public void Visitors100_CompletesOnlyAtTheNightTick()
        {
            var session = MaintenanceTestWorld.Session();
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            for (var id = 1; id <= 150; id++)
            {
                session.Visitors.DailyVisitors.Record(id); // the count passes 100 during the day
            }

            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(800f, 400f), 400f); // another evaluation by day
            Assert.AreEqual(MilestoneStatus.Active, session.Milestones.StatusOf(MilestoneCatalogue.Visitors100Id));

            StepOverMidnight(session);
            Assert.AreEqual(MilestoneStatus.Completed, session.Milestones.StatusOf(MilestoneCatalogue.Visitors100Id));
        }

        // ---- 2.4 the completed-milestone query ----

        [Test]
        public void IsCompleted_ForCompleted_Claimed_NotCompleted_AndUnknownIds()
        {
            var session = MaintenanceTestWorld.Session();
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(800f, 400f), 400f);
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(1200f, 400f), 400f);
            var milestones = session.Milestones;
            Assert.AreEqual(MilestoneStatus.Completed, milestones.StatusOf(MilestoneCatalogue.Lifts3Id));
            Assert.IsTrue(milestones.IsCompleted(MilestoneCatalogue.Lifts3Id), "completed but not claimed");
            Assert.IsTrue(milestones.Claim(MilestoneCatalogue.FirstLiftId));
            Assert.IsTrue(milestones.IsCompleted(MilestoneCatalogue.FirstLiftId), "claimed counts as completed");
            Assert.IsFalse(milestones.IsCompleted(MilestoneCatalogue.FirstSlopeId));
            var error = Assert.Throws<System.ArgumentException>(() => milestones.IsCompleted("no-such-milestone"));
            StringAssert.Contains("no-such-milestone", error.Message);
        }

        // ---- 2.3 claiming ----

        [Test]
        public void ClaimATalerGrant_AddsItOnce()
        {
            var session = MaintenanceTestWorld.Session();
            MaintenanceTestWorld.Tow(session, TowLiftCatalogue.ButtonId, new float2(400f, 400f), 400f);
            session.Ledger.Set(400_000);

            Assert.IsTrue(session.Milestones.Claim(MilestoneCatalogue.FirstLiftId));
            Assert.AreEqual(425_000, session.Ledger.BalanceTaler);
            Assert.AreEqual(MilestoneStatus.Claimed, session.Milestones.StatusOf(MilestoneCatalogue.FirstLiftId));

            Assert.IsFalse(session.Milestones.Claim(MilestoneCatalogue.FirstLiftId), "a second claim");
            Assert.AreEqual(425_000, session.Ledger.BalanceTaler, "changes nothing");
        }

        [Test]
        public void ClaimingAnUncompletedMilestone_ReturnsFalse()
        {
            var session = MaintenanceTestWorld.Session();
            var balance = session.Ledger.BalanceTaler;
            Assert.IsFalse(session.Milestones.Claim(MilestoneCatalogue.FirstSlopeId));
            Assert.IsFalse(session.Milestones.Claim(MilestoneCatalogue.Lifts3Id));
            Assert.AreEqual(balance, session.Ledger.BalanceTaler);
            Assert.AreEqual(MilestoneStatus.Active, session.Milestones.StatusOf(MilestoneCatalogue.FirstSlopeId));
        }

        [Test]
        public void AReputationBoostOf5_At98_Gives100()
        {
            var session = MaintenanceTestWorld.Session();
            var reputation = session.ResortValue.Reputation;
            reputation.Restore(98.0, new double[0]);
            var system = new MilestoneSystem(new[]
            {
                new MilestoneDefinition("boost", "Boost", MilestoneMetric.Lifts, 1, new ReputationBoost(5)),
            }, new MilestoneContext(() => 1, null, null, null, null), () => 0L)
            {
                ApplyReward = r => reputation.Boost(((ReputationBoost)r).Points),
            };
            system.Evaluate();
            Assert.IsTrue(system.Claim("boost"));
            Assert.AreEqual(100.0, reputation.Value, 1e-9);
        }
    }
}
