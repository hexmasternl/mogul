using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>Queued visitors stand in lanes (game-play-lift-queues 2.1, lift-queues spec "Queued visitors stand in line").</summary>
    public sealed class QueuePlacesTests
    {
        private static List<Visitor> Queued(LiftQueueStatsTests.Resort r, int count)
        {
            var list = new List<Visitor>();
            while (list.Count < count)
            {
                var g = r.System.Spawn(r.World, VisitorKind.StayGuest, r.World.AccommodationList[0], math.min(4, count - list.Count), 3, r.Now);
                foreach (var id in g.Members)
                {
                    var v = r.System.Registry.Find(id);
                    v.Skill = VisitorSkill.Intermediate;
                    r.System.DropAt(r.World, id, r.World.Network.LiftBase(1), r.Now);
                    Assert.AreEqual(VisitorState.Queueing, v.State);
                    list.Add(v);
                }
            }

            return list;
        }

        private static void StepMotion(LiftQueueStatsTests.Resort r, int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                r.System.Step(r.World, r.Now, r.Now + 6, 0.1);
                r.Now += 6;
            }
        }

        [Test]
        public void TenQueuedVisitors_StandOnTenDistinctPlaces_TheFirstNearestTheLoadingPoint()
        {
            var r = LiftQueueStatsTests.Build();
            var queued = Queued(r, 10);
            StepMotion(r, 300); // 30 s to walk to their places
            var lift = r.World.Network.Lifts[1];
            for (var i = 0; i < queued.Count; i++)
            {
                Assert.AreEqual(QueuePlaces.Position(lift, i, r.System.Tuning), queued[i].Position, $"visitor {i} on place {i}");
            }

            Assert.AreEqual(10, queued.Select(v => v.Position).Distinct().Count(), "ten distinct places");
            var distances = queued.Select(v => math.distance(v.Position, lift.Entrance)).ToList();
            Assert.AreEqual(0, distances.IndexOf(distances.Min()), "the front of the queue is nearest the loading point");
        }

        [Test]
        public void AfterOneBoarding_EveryoneMovesUpOnePlace()
        {
            var r = LiftQueueStatsTests.Build();
            var queued = Queued(r, 10);
            StepMotion(r, 300);
            var before = queued.Select(v => v.Position).ToList();
            r.Carriers.CrossOnce = true;
            StepMotion(r, 1);
            Assert.AreEqual(VisitorState.Riding, queued[0].State, "the front boarded");
            Assert.AreEqual(9, r.System.Queues[1].Count);
            StepMotion(r, 30); // 3 s: more than a place's walk
            for (var i = 1; i < queued.Count; i++)
            {
                Assert.AreEqual(before[i - 1], queued[i].Position, $"visitor {i} on the place of visitor {i - 1}");
            }
        }

        [Test]
        public void TheQueue_ShufflesForwardAtWalkingSpeed_NotInOneJump()
        {
            var r = LiftQueueStatsTests.Build();
            var queued = Queued(r, 3);
            StepMotion(r, 300);
            var from = queued[1].Position;
            r.Carriers.CrossOnce = true;
            StepMotion(r, 2);
            var moved = math.distance(from, queued[1].Position);
            Assert.Greater(moved, 0f);
            Assert.LessOrEqual(moved, r.System.Tuning.WalkSpeed * 0.2f + 1e-4f, "at most a walking step per step");
        }

        [Test]
        public void FiftyAtATowLift_GiveFortyInTheAreaAndTenBehindItsEntrance()
        {
            var tuning = VisitorTuning.CreateDefault();
            var lift = VisitorTestWorld.Lift(1, 1000f, 300f, 900f);
            Assert.AreEqual(NetworkLiftKind.Tow, lift.Kind);
            var places = Enumerable.Range(0, 50).Select(i => QueuePlaces.Position(lift, i, tuning)).ToList();
            Assert.AreEqual(50, places.Distinct().Count(), "every place distinct");
            Assert.AreEqual(40, Enumerable.Range(0, 50).Count(i => QueuePlaces.InArea(lift, i, tuning)), "40 in the area");

            var up = math.normalize(lift.Exit - lift.Entrance);
            float Back(float2 p) => -math.dot(p - lift.Entrance, up);
            var areaBack = places.Take(40).Max(Back);
            for (var i = 40; i < 50; i++)
            {
                Assert.Greater(Back(places[i]), areaBack, $"place {i} is behind the area");
                Assert.AreEqual(1.2f, math.distance(places[i], places[i - 1]), 1e-3f, "one behind the other");
            }

            Assert.Greater(Back(places[0]), 0f, "the queue stands in front of the loading point, away from the line");
        }

        [Test]
        public void ChairAndDetachableLifts_HaveSixtyAndEightyPlaces()
        {
            var tuning = VisitorTuning.CreateDefault();
            Assert.AreEqual(40, tuning.QueueAreaPlaces(NetworkLiftKind.Tow));
            Assert.AreEqual(60, tuning.QueueAreaPlaces(NetworkLiftKind.Chair));
            Assert.AreEqual(80, tuning.QueueAreaPlaces(NetworkLiftKind.Detachable));
        }
    }
}
