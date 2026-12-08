using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Mogul.Presentation.Session;
using Mogul.Presentation.Visitors;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Simulation.Visitors.Appearance;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mogul.Tests
{
    /// <summary>
    /// Queued visitors drawn in lanes (game-play-lift-queues 2.2, visitor-movement "Visitors are drawn where they are"):
    /// 500 guests stand in the queue of a T-bar on their lane places, drawn in the standing pose, and shuffle forward
    /// smoothly as riders board. The frame times are written to the test output; in batch mode they are not the
    /// player's frame rate (no real rendering), so they only show the simulation and drawing cost stays small.
    /// </summary>
    public sealed class QueueLanesDrawnTests : HudFixture
    {
        [TearDown]
        public void Cleanup() => Time.captureDeltaTime = 0f;

        [UnityTest]
        public IEnumerator FiveHundredQueuedVisitors_StandInLanes_InTheStandingPose_AndShuffleForwardSmoothly()
        {
            yield return NewGame();
            var session = SimulationRunner.Current.Session;
            var source = SimulationRunner.Current.GetComponent<VisitorRenderSource>();
            var tow = RidersOnCarriersTests.BuildTow(session, TowLiftCatalogue.TBarId, 400f);
            session.Calendar.Set(VisitorSystem.At(VisitorSystem.DayOf(session.Calendar.GameSeconds), 10.0));
            var guests = RidersOnCarriersTests.Guests(session, 500);
            session.Step(); // the visitor system sees the network with the new lift
            var network = session.Visitors.Network;
            var lift = network.Lifts[tow.Id];
            var tuning = session.Visitors.Tuning;
            var queue = new List<int>();
            for (var i = 0; i < guests.Count; i++)
            {
                var v = guests[i];
                v.State = VisitorState.Queueing;
                v.Node = network.LiftBase(tow.Id);
                v.Edge = -1;
                v.NoWaySince = double.NaN;
                v.QueuedAt = session.Visitors.MotionSeconds;
                v.Position = v.PreviousPosition = QueuePlaces.Position(lift, i, tuning);
                queue.Add(v.Id);
            }

            session.Visitors.Queues[tow.Id] = queue;
            session.Speed.Select(GameSpeed.Play);
            Time.captureDeltaTime = 1f / 60f;

            var bones = VisitorRenderAssets.Load()?.CharacterSet?.Bones;
            Assume.That(bones, Is.Not.Null, "the visitor character assets are imported");
            var standSki = bones.IndexOf("Stand_Hold_Ski", VisitorSex.Male);
            var standBoard = bones.IndexOf("Stand_Hold_Board", VisitorSex.Male);

            var drawnBefore = new Dictionary<int, Vector3>();
            var frameMs = new List<double>();
            var watch = new Stopwatch();
            var boarded = 0;
            for (var f = 0; f < 600; f++)
            {
                watch.Restart();
                yield return null;
                watch.Stop();
                frameMs.Add(watch.Elapsed.TotalMilliseconds);
                var instances = source.Instances.ToArray().ToDictionary(x => x.Id);
                var current = session.Visitors.Queues[tow.Id];
                for (var i = 0; i < current.Count; i++)
                {
                    var v = session.Visitors.Registry.Find(current[i]);
                    Assert.IsTrue(instances.TryGetValue(v.Id, out var drawn), $"frame {f}: queued visitor {v.Id} is drawn");
                    var stand = v.Sport == VisitorSport.Snowboard ? standBoard : standSki;
                    if (stand >= 0)
                    {
                        Assert.AreEqual(stand, drawn.Clip, $"frame {f}: queued visitor {v.Id} stands");
                    }

                    if (drawnBefore.TryGetValue(v.Id, out var before))
                    {
                        var step = Vector2.Distance(new Vector2(before.x, before.z), new Vector2(drawn.Position.x, drawn.Position.z));
                        Assert.LessOrEqual(step, tuning.WalkSpeed * Time.captureDeltaTime * 2f + 0.01f, $"frame {f}: visitor {v.Id} moves smoothly");
                    }

                    drawnBefore[v.Id] = drawn.Position;
                }

                boarded = guests.Count - current.Count;
            }

            Assert.Greater(boarded, 0, "riders boarded meanwhile");
            var final = session.Visitors.Queues[tow.Id];
            var places = new HashSet<float2>();
            for (var i = 0; i < final.Count; i++)
            {
                var v = session.Visitors.Registry.Find(final[i]);
                Assert.IsTrue(places.Add(v.Position), $"queue place {i} is not shared");
                // a T-bar boards two at a time, so the line steps forward two places at once
                Assert.Less(math.distance(v.Position, QueuePlaces.Position(lift, i, tuning)), 2f * math.max(tuning.QueuePlaceSpacing, tuning.QueueLaneSpacing) + 0.01f,
                    $"visitor {i} is on (or walking up to) place {i}");
            }

            var sorted = frameMs.OrderBy(x => x).ToList();
            TestContext.WriteLine($"500 visitors queued at a T-bar, {boarded} boarded: frame time mean {frameMs.Average():0.00} ms, "
                                  + $"median {sorted[sorted.Count / 2]:0.00} ms, 95th percentile {sorted[(int)(sorted.Count * 0.95)]:0.00} ms, max {sorted.Last():0.00} ms (batch mode)");
        }
    }
}
