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
    }
}
