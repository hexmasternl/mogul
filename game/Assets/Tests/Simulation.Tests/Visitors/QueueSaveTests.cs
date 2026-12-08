using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>The lifts' wait statistics in the save (game-play-lift-queues 1.3, design §7).</summary>
    public sealed class QueueSaveTests
    {
        private static long _id;

        private static long NextId() => ++_id;

        [Test]
        public void ARoundTrip_KeepsAnEighteenMinutePeak_AndTheRaisedWarning()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            var tow = session.Lifts.TowLifts[0].Id;
            var stats = session.Visitors.QueueStats;
            var tuning = session.Visitors.Tuning;
            var t = VisitorSystem.At(VisitorSim.DayOf(2027, 1, 12), 10.0);

            // A 24 min spell for an hour raises the warning; the next morning the queue is 18 min.
            Assert.IsNull(stats.Update(tow, "T-bar", float2.zero, 240, 600.0, true, t, tuning, NextId));
            Assert.IsNotNull(stats.Update(tow, "T-bar", float2.zero, 240, 600.0, true, t + 3600, tuning, NextId));
            stats.OpenLifts();
            Assert.IsNull(stats.Update(tow, "T-bar", float2.zero, 180, 600.0, true, t + 86_400, tuning, NextId));
            stats.RecordBoarding(4 * 60.0);
            stats.RecordBoarding(16 * 60.0);
            Assert.AreEqual(18, stats.PeakOf(tow));

            var restored = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);
            var back = restored.Visitors.QueueStats;
            Assert.AreEqual(18, back.PeakOf(tow), "the peak wait today");
            Assert.IsTrue(back.Lifts[tow].Warned, "the warning stays raised");
            Assert.AreEqual(2, back.TodayBoardings);
            Assert.AreEqual(10.0, back.AverageWaitToday, 1e-9);

            // Not raised again while the wait stays at 10 min or more.
            Assert.IsNull(back.Update(tow, "T-bar", float2.zero, 240, 600.0, true, t + 90_000, tuning, NextId));
            Assert.IsNull(back.Update(tow, "T-bar", float2.zero, 240, 600.0, true, t + 90_000 + 7200, tuning, NextId));
        }

        [Test]
        public void AFormat13Save_LoadsWithEmptyStatistics_AndQueuedVisitorsJoinedAtTheLoad()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            session.SetOpenToPublic(true);
            SlopeSaveTests.AddTwoSlopes(session);
            session.Calendar.Set(VisitorSystem.At(VisitorSim.DayOf(2027, 1, 12), 10.0));
            var group = VisitorSaveTests.AddVisitors(session);
            var world = session.VisitorWorld;
            var tow = session.Lifts.TowLifts[0];
            foreach (var id in group.Members)
            {
                session.Visitors.Registry.Find(id).Skill = VisitorSkill.Intermediate;
                session.Visitors.DropAt(world, id, world.Network.LiftBase(tow.Id), session.Calendar.GameSeconds);
            }

            for (var i = 0; i < 20; i++)
            {
                session.Step();
            }

            Assert.Greater(session.Visitors.QueueStats.Lifts.Count, 0);
            var body = JObject.Parse(SaveFormat.ToJson(session.Capture()));
            ((JObject)body["Visitors"]).Remove("QueueStats");
            foreach (JObject v in (JArray)body["Visitors"]["Visitors"])
            {
                v.Remove("QueuedAt");
            }

            body = Migrations.Run(body, 13);
            var restored = GameSession.Restore(SaveFormat.FromJson(body.ToString()), baseField, cover);
            var stats = restored.Visitors.QueueStats;
            Assert.AreEqual(0, stats.Lifts.Count, "no lift statistics");
            Assert.AreEqual(0, stats.TodayBoardings);
            Assert.IsFalse(stats.HasYesterday);
            Assert.IsNull(stats.AverageWaitYesterday);
            foreach (var v in restored.Visitors.Registry.All.Where(v => v.State == VisitorState.Queueing))
            {
                Assert.AreEqual(restored.Visitors.MotionSeconds, v.QueuedAt, "joined at the load");
            }
        }
    }
}
