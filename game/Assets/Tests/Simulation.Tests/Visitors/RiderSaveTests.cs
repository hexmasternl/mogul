using System.Linq;
using Mogul.Simulation.Saving;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Saving;
using Mogul.Tests.Slopes;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>Riders saved on their carrier, and older saves' riders put on one (game-play-real-time-motion 3.3).</summary>
    public sealed class RiderSaveTests
    {
        /// <summary>The rich world at 10:00 with its T-bar loop open and four guests queued at the T-bar.</summary>
        private static GameSession QueuedAtTheTBar(out Mogul.Simulation.Terrain.HeightField baseField, out Mogul.Simulation.Terrain.Generation.MapCover cover)
        {
            var session = SaveTestWorld.Rich(out baseField, out cover);
            session.SetOpenToPublic(true);
            SlopeSaveTests.AddTwoSlopes(session);
            var day = VisitorSim.DayOf(2027, 1, 12);
            session.Calendar.Set(VisitorSystem.At(day, 10.0));
            var group = VisitorSaveTests.AddVisitors(session);
            var world = session.VisitorWorld;
            var more = session.Visitors.Spawn(world, VisitorKind.StayGuest, world.Accommodations.First(h => h.Kind == VisitorHomeKind.Hotel), 2, 7,
                session.Calendar.GameSeconds);
            var tow = session.Lifts.TowLifts[0];
            foreach (var id in group.Members.Concat(more.Members))
            {
                session.Visitors.Registry.Find(id).Skill = VisitorSkill.Intermediate;
                session.Visitors.Registry.Find(id).PassUntilDay = day; // no detour to the pass office (slow in motion time at 15x)
                session.Visitors.DropAt(world, id, world.Network.LiftBase(tow.Id), session.Calendar.GameSeconds);
            }

            return session;
        }

        [Test]
        public void TwoRidersOnOneTBar_AreOnThatCarrierAfterARoundTrip()
        {
            var session = QueuedAtTheTBar(out var baseField, out var cover);
            var tow = session.Lifts.TowLifts[0];
            Visitor[] pair = null;
            for (var i = 0; i < 3000 && pair == null; i++)
            {
                session.Step();
                pair = session.Visitors.Registry.All.Where(v => v.State == VisitorState.Riding).GroupBy(v => v.Carrier)
                    .FirstOrDefault(g => g.Count() == 2)?.ToArray();
            }

            Assert.IsNotNull(pair, "two guests boarded one T-bar");
            for (var i = 0; i < 50; i++)
            {
                session.Step();
            }

            var carrier = pair[0].Carrier;
            Assert.AreEqual(2, tow.RidersOn(carrier));

            var restored = GameSession.Restore(SaveFormat.FromJson(SaveFormat.ToJson(session.Capture())), baseField, cover);
            var rtow = restored.Lifts.TowLifts[0];
            foreach (var v in pair)
            {
                var back = restored.Visitors.Registry.Find(v.Id);
                Assert.AreEqual(VisitorState.Riding, back.State);
                Assert.AreEqual(tow.Id, back.LiftId);
                Assert.AreEqual(carrier, back.Carrier, "the same carrier");
                Assert.AreEqual(v.Position, back.Position, "at the same place");
            }

            Assert.AreEqual(session.Visitors.MotionSeconds, restored.Visitors.MotionSeconds);
            restored.Step();
            Assert.AreEqual(2, rtow.RidersOn(carrier), "the carrier's rider count is rebuilt from the riders");
            Assert.IsTrue(rtow.IsRidden(carrier));
            foreach (var v in pair)
            {
                Assert.AreEqual(carrier, restored.Visitors.Registry.Find(v.Id).Carrier);
            }
        }

        [Test]
        public void AnOlderSave_WithAChairRider_LoadsOntoAChairOrTheTop()
        {
            var session = SaveTestWorld.Rich(out var baseField, out var cover);
            SlopeSaveTests.AddTwoSlopes(session);
            var group = VisitorSaveTests.AddVisitors(session);
            var chair = session.Lifts.ChairLifts[0];
            var network = session.VisitorWorld.Network;
            var ride = network.Edges.First(e => e.Kind == NetworkEdgeKind.Ride && e.RefId == chair.Id);
            var rider = session.Visitors.Registry.Find(group.Members[0]);
            rider.State = VisitorState.Riding;
            rider.Edge = ride.Index;
            rider.Node = ride.To;
            rider.Along = ride.Length * 0.5f;

            // A format-12 body: no carrier fields, a boarding credit on a queue.
            var body = JObject.Parse(SaveFormat.ToJson(session.Capture()));
            foreach (JObject v in (JArray)body["Visitors"]["Visitors"])
            {
                v.Remove("LiftId");
                v.Remove("Carrier");
            }

            ((JObject)body["Visitors"]).Remove("MotionSeconds");
            var queue = JObject.FromObject(new LiftQueueSnapshot { LiftId = chair.Id }, Newtonsoft.Json.JsonSerializer.Create(SaveFormat.Settings));
            queue["BoardingCredit"] = 0.4;
            ((JArray)body["Visitors"]["Queues"]).Add(queue);
            body = Migrations.Run(body, 12);
            Assert.IsNull(body["Visitors"]["Queues"].Last["BoardingCredit"], "the boarding credit is dropped");

            var restored = GameSession.Restore(SaveFormat.FromJson(body.ToString()), baseField, cover);
            var back = restored.Visitors.Registry.Find(rider.Id);
            Assert.AreEqual(-1, back.Carrier, "not on a carrier until the first step");
            restored.Step();
            back = restored.Visitors.Registry.Find(rider.Id);
            var rchair = restored.Lifts.ChairLifts[0];
            if (back.State == VisitorState.Riding)
            {
                Assert.AreEqual(chair.Id, back.LiftId);
                Assert.GreaterOrEqual(back.Carrier, 0);
                Assert.AreEqual(1, rchair.RidersOn(back.Carrier), "sits on a chair of that lift");
                Assert.IsTrue(rchair.IsLoadedStretch(rchair.ChairArcLength(back.Carrier)), "on the up side");
            }
            else
            {
                Assert.AreEqual(restored.VisitorWorld.Network.LiftExit(chair.Id), back.Node, "or stands at its top station");
            }
        }

        [Test]
        public void TheSaveFormat_IsVersion13OrLater()
        {
            Assert.GreaterOrEqual(SaveFormat.Current, 13);
            Assert.AreEqual(SaveFormat.Current - 1, Migrations.Count);
        }
    }
}
