using Mogul.Simulation.Demolition;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Session;
using Mogul.Simulation.Structures;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Maintenance;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using Mogul.Tests.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Demolition
{
    /// <summary>Lifts empty before they go (game-play-demolish-move-structures task 5.1).</summary>
    public sealed class LiftDemolitionTests
    {
        /// <summary>The rich save world, open, at 10:00 on a January day, with 32 visitors dropped at lift <paramref name="liftId"/>'s base.</summary>
        public static GameSession Busy(int? liftId = null)
        {
            var session = SaveTestWorld.Rich(out _, out _);
            session.SetOpenToPublic(true);
            SlopeSaveTests.AddTwoSlopes(session);
            session.Calendar.Set(VisitorSystem.At(VisitorSim.DayOf(2027, 1, 12), 10.0));
            session.Maintenance.BreakdownScale = 0.0;
            if (liftId.HasValue)
            {
                DemolitionTestWorld.BuildSlopeBeside(session, liftId.Value); // only the T-bar has slopes in the rich world; skiers ride a lift with a way down
            }

            VisitorSaveTests.AddVisitors(session);
            var world = session.VisitorWorld;
            var id = liftId ?? session.Lifts.TowLifts[0].Id;
            for (var g = 0; g < 8; g++)
            {
                var group = session.Visitors.Spawn(world, VisitorKind.DayVisitor, world.ParkingLots[0], 4, 1, session.Calendar.GameSeconds);
                foreach (var m in group.Members)
                {
                    session.Visitors.Registry.Find(m).SetSkillPoints(VisitorSkills.BandOf(VisitorSkill.Intermediate).Min); // points and level in step, so a load keeps them
                    session.Visitors.Registry.Find(m).PassUntilDay = VisitorSystem.DayOf(session.Calendar.GameSeconds);
                    session.Visitors.DropAt(world, m, world.Network.LiftBase(id), session.Calendar.GameSeconds);
                }
            }

            for (var i = 0; i < 6000 && (session.RidersOn(id) < 4 || Queued(session, id) < 4); i++)
            {
                session.Step();
            }

            return session;
        }

        public static int Queued(GameSession session, int liftId) => session.Visitors.Queues.TryGetValue(liftId, out var q) ? q.Count : 0;

        private static void RidersFinish(int liftId, GameSession session)
        {
            Assert.GreaterOrEqual(session.RidersOn(liftId), 1, "riders on the line");
            var r = new StructureRef(StructureKind.Lift, liftId);

            Assert.AreEqual(DemolitionOutcome.Emptying, session.Demolish(r));

            Assert.AreEqual(0, Queued(session, liftId), "the queue empties at once");
            Assert.IsTrue(session.IsLiftDemolishing(liftId));
            Assert.IsFalse(session.QuoteDemolition(r).Exists, "it cannot be demolished twice");
            Assert.AreEqual(0.0, session.RunningCostPerHourTaler(r), "no running cost while emptying");
            var riders = session.RidersOn(liftId);
            var steps = 0;
            while (session.Lifts.TypeIdOf(liftId) != null && steps++ < 20000)
            {
                Assert.LessOrEqual(session.RidersOn(liftId), riders, "nobody boards");
                riders = session.RidersOn(liftId);
                session.Step();
            }

            Assert.IsNull(session.Lifts.TypeIdOf(liftId), "the lift is gone once its riders are off");
            Assert.AreEqual(0, session.RidersOn(liftId));
            Assert.IsFalse(session.LiftWorks.HasWorks(liftId));
        }

        [Test]
        public void RidersFinish_OnATBar_ThenItIsGone()
        {
            var session = Busy();
            RidersFinish(session.Lifts.TowLifts[0].Id, session);
        }

        [Test]
        public void RidersFinish_OnAChairlift_ThenItIsGone()
        {
            var probe = SaveTestWorld.Rich(out _, out _, steps: 1);
            var session = Busy(probe.Lifts.DetachableLifts[0].Id);
            RidersFinish(session.Lifts.DetachableLifts[0].Id, session);
        }

        private static void BrokenDownGoesAtOnce(GameSession session, int liftId)
        {
            Assert.IsTrue(session.Maintenance.BreakDown(liftId));

            Assert.AreEqual(DemolitionOutcome.Removed, session.Demolish(new StructureRef(StructureKind.Lift, liftId)));

            Assert.IsNull(session.Lifts.TypeIdOf(liftId), "a broken-down lift goes at once");
            session.Step();
            Assert.AreEqual(0, session.RidersOn(liftId), "its riders were set down at their station");
        }

        [Test]
        public void BrokenDown_TBar_GoesAtOnce_WithItsRidersSetDown()
        {
            var session = Busy();
            BrokenDownGoesAtOnce(session, session.Lifts.TowLifts[0].Id);
        }

        [Test]
        public void BrokenDown_Chairlift_GoesAtOnce()
        {
            var probe = SaveTestWorld.Rich(out _, out _, steps: 1);
            var session = Busy(probe.Lifts.DetachableLifts[0].Id);
            BrokenDownGoesAtOnce(session, session.Lifts.DetachableLifts[0].Id);
        }

        [Test]
        public void BrokenDown_Gondola_GoesAtOnce()
        {
            var session = Mogul.Tests.Lifts.GondolaTestWorld.Session();
            var gondola = GondolaMaintenanceTests.Gondola(session, new float2(1000f, 200f));
            session.Step();
            BrokenDownGoesAtOnce(session, gondola.Id);
            Assert.AreEqual(0, session.Lifts.GondolaLifts.Count);
        }
    }
}
