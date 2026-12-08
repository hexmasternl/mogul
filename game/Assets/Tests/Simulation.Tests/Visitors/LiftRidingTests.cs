using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Lifts;
using Mogul.Simulation.Lifts.Chair;
using Mogul.Simulation.Lifts.Tow;
using Mogul.Simulation.Session;
using Mogul.Simulation.Visitors;
using Mogul.Tests.Lifts;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// Boarding passing carriers and riding on them (game-play-real-time-motion 3.1 and 3.2, lift-riding spec). The
    /// visitor world's lift 1 is backed by a real tow lift or chairlift, stepped like the session does: the lift first,
    /// then the visitors, 0.1 motion seconds and 6 game seconds per step.
    /// </summary>
    public sealed class LiftRidingTests
    {
        private const float Dt = 0.1f;
        private const long StepGame = 6;
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour) => VisitorSystem.At(Day, hour);

        private sealed class Resort
        {
            public VisitorSystem System;
            public FixedVisitorWorld World;
            public TowLift Tow;
            public ChairLift Chair;
            public long Now;

            public List<int> Queue => System.Queues.TryGetValue(1, out var q) ? q : new List<int>();

            public ILiftCarriers Carriers => World.Carriers(1);

            public void Step(int steps = 1)
            {
                for (var i = 0; i < steps; i++)
                {
                    if (Tow != null)
                    {
                        TowLiftSystem.Step(Tow, Dt);
                    }

                    if (Chair != null)
                    {
                        ChairLiftSystem.Step(Chair, Dt);
                    }

                    System.Step(World, Now, Now + StepGame, Dt);
                    Now += StepGame;
                }
            }

            /// <summary>Puts <paramref name="count"/> new guests in the lift's queue, in id order.</summary>
            public List<Visitor> Queued(int count)
            {
                var list = new List<Visitor>();
                while (list.Count < count)
                {
                    var g = System.Spawn(World, VisitorKind.StayGuest, World.AccommodationList[0], math.min(4, count - list.Count), 3, Now);
                    foreach (var id in g.Members)
                    {
                        var v = System.Registry.Find(id);
                        v.Skill = VisitorSkill.Intermediate;
                        System.DropAt(World, id, World.Network.LiftBase(1), Now);
                        Assert.AreEqual(VisitorState.Queueing, v.State);
                        list.Add(v);
                    }
                }

                return list;
            }
        }

        private static Resort Build(bool chair = false, float towLength = 900f, double startHour = 10.0)
        {
            var (system, world) = VisitorSim.HotelWorld(200);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            var r = new Resort { System = system, World = world, Now = At(startHour) };
            if (chair)
            {
                r.Chair = ChairLiftTestLines.Lift(ChairLiftCatalogue.QuadId, 1000f);
                world.LiftCarriers[1] = SessionLiftCarriers.Of(r.Chair);
            }
            else
            {
                var plan = TowLineSolverTests.Solve(SyntheticTowTerrain.Slope(15f), TowLineSolverTests.TopFor(towLength, 15f), TowLiftCatalogue.TBar);
                Assert.IsTrue(plan.IsValid, string.Join(", ", plan.Issues));
                r.Tow = new LiftRegistry().Add(plan);
                world.LiftCarriers[1] = SessionLiftCarriers.Of(r.Tow);
            }

            // Up to line speed before anyone queues.
            for (var i = 0; i < 200; i++)
            {
                if (r.Tow != null)
                {
                    TowLiftSystem.Step(r.Tow, Dt);
                }
                else
                {
                    ChairLiftSystem.Step(r.Chair, Dt);
                }
            }

            return r;
        }

        private static int Riding(Resort r) => r.System.Registry.All.Count(v => v.State == VisitorState.Riding);

        // --- 3.1 boarding ---------------------------------------------------------------------------------------

        [Test]
        public void ATBar_TakesTwoFromAFiveVisitorQueue_PerCarrier()
        {
            var r = Build();
            var queued = r.Queued(5);
            while (Riding(r) == 0)
            {
                r.Step();
            }

            Assert.AreEqual(2, Riding(r), "two on the first carrier");
            Assert.AreEqual(3, r.Queue.Count, "three remain");
            Assert.AreEqual(VisitorState.Riding, queued[0].State, "the front of the queue boards first");
            Assert.AreEqual(VisitorState.Riding, queued[1].State);
            Assert.AreEqual(queued[0].Carrier, queued[1].Carrier, "on the same T-bar");
            Assert.AreEqual(2, r.Tow.RidersOn(queued[0].Carrier));
            Assert.IsTrue(r.Tow.IsRidden(queued[0].Carrier), "the carrier shows the ridden pose");
        }

        [Test]
        public void AQuad_TakesBothWhenTwoWait_AndKeepsTwoPlacesFree()
        {
            var r = Build(chair: true);
            var queued = r.Queued(2);
            while (Riding(r) == 0)
            {
                r.Step();
            }

            Assert.AreEqual(2, Riding(r));
            Assert.AreEqual(queued[0].Carrier, queued[1].Carrier, "both on one chair");
            Assert.AreEqual(2, r.Chair.RidersOn(queued[0].Carrier));
            Assert.AreEqual(2, r.Chair.FreePlaces(queued[0].Carrier));
        }

        [Test]
        public void NobodyBoardsAStoppedLift()
        {
            var r = Build();
            r.Tow.Stop();
            r.Step(100); // the cable slows to a stop
            r.Queued(4);
            r.Step(600);
            Assert.AreEqual(0, Riding(r));
            Assert.AreEqual(4, r.Queue.Count);
        }

        [Test]
        public void NobodyBoardsBefore0830_AndTheFirstCarrierAfterTakesTheFront()
        {
            var r = Build(startHour: 8.25);
            var queued = r.Queued(4);
            while (r.Now < At(8.5))
            {
                r.Step();
                Assert.AreEqual(0, Riding(r), "nobody boards before the lifts open");
            }

            r.Step(100); // a carrier passes within 7 s
            Assert.AreEqual(VisitorState.Riding, queued[0].State, "the front boards first after 08:30");
        }

        [Test]
        public void ATBarAt3ms_Boards18RidersIn60RealSeconds_AndNoCarrierIsOverfull()
        {
            var r = Build();
            Assert.AreEqual(3f, r.Tow.State.Speed, 1e-4f);
            r.Queued(60);
            var boarded = new HashSet<int>();
            for (var i = 0; i < 600; i++)
            {
                r.Step();
                foreach (var v in r.System.Registry.All)
                {
                    if (v.State == VisitorState.Riding)
                    {
                        boarded.Add(v.Id);
                    }
                }

                for (var c = 0; c < r.Tow.CarrierCount; c++)
                {
                    Assert.LessOrEqual(r.Tow.RidersOn(c), 2, "no carrier holds more than its places");
                }
            }

            Assert.That(boarded.Count, Is.InRange(16, 20), "3 m/s, 20 m apart, 2 per T-bar: 18 a minute, give or take one carrier");
        }

        // --- 3.2 riding ------------------------------------------------------------------------------------------

        [Test]
        public void A640mTBarAt3ms_DeliversARiderIn213RealSeconds()
        {
            var r = Build(towLength: 640f);
            var v = r.Queued(1)[0];
            var steps = 0;
            while (v.State != VisitorState.Riding)
            {
                r.Step();
            }

            var carrier = v.Carrier;
            while (v.State == VisitorState.Riding)
            {
                Assert.AreEqual(carrier, v.Carrier, "on the same carrier the whole way");
                var p = r.Tow.Path.Evaluate(r.Tow.CarrierArcLength(carrier)).Position;
                Assert.Less(math.distance(v.Position, new float2(p.x, p.z)), 1e-3f, "at the carrier's position");
                r.Step();
                steps++;
            }

            var seconds = steps * Dt;
            Assert.AreEqual(r.Tow.UnloadPoint / 3.0, seconds, 0.2, "the up side at line speed");
            Assert.AreEqual(213.0, seconds, 3.0, "about 213 real seconds for 640 m");
            Assert.AreEqual(0, r.Tow.RidersOn(carrier), "the carrier is empty after the unloading point");
            Assert.IsFalse(r.Tow.IsRidden(carrier));
            Assert.AreEqual(-1, v.Carrier);
            Assert.AreEqual(VisitorState.Walking, v.State, "they went on from the top into its zone");
        }

        [Test]
        public void ARider_StaysOnTheSameChairWhileTheLiftIsStopped()
        {
            var r = Build(chair: true);
            var v = r.Queued(1)[0];
            while (v.State != VisitorState.Riding)
            {
                r.Step();
            }

            r.Step(600); // well up the line
            var chair = v.Carrier;
            r.Chair.Stop();
            r.Step(100);
            Assert.AreEqual(0f, r.Chair.State.Speed);
            var held = v.Position;
            r.Step(300);
            Assert.AreEqual(chair, v.Carrier);
            Assert.AreEqual(held, v.Position, "stands still with the chair for 30 s");
            Assert.AreEqual(1, r.Chair.RidersOn(chair));
            r.Chair.Start();
            r.Step(100);
            Assert.AreEqual(chair, v.Carrier);
            Assert.Greater(math.distance(held, v.Position), 1f, "rides on with it");
        }

        [Test]
        public void TheChairBar_GoesDownAfterBoarding_AndUpBeforeUnloading()
        {
            var r = Build(chair: true);
            var v = r.Queued(3)[0];
            while (v.State != VisitorState.Riding)
            {
                r.Step();
            }

            var chair = v.Carrier;
            Assert.AreEqual(3, r.Chair.RidersOn(chair), "three visitors on one chair");
            var wentDown = false;
            var upAgainBeforeUnloading = false;
            while (v.State == VisitorState.Riding)
            {
                var down = r.Chair.IsBarDown(chair);
                wentDown |= down;
                if (wentDown && !down)
                {
                    upAgainBeforeUnloading = true;
                }

                r.Step();
            }

            Assert.IsTrue(wentDown, "the bar went down after the load line");
            Assert.IsTrue(upAgainBeforeUnloading, "and up before the unloading point");
            Assert.AreEqual(0, r.Chair.RidersOn(chair), "the riders got off");
        }

        [Test]
        public void RemovingALiftMidRide_SetsItsRidersDownAtItsTop()
        {
            var r = Build();
            var riders = r.Queued(2);
            while (riders[0].State != VisitorState.Riding)
            {
                r.Step();
            }

            r.Step(300);
            var top = r.World.Network.Nodes[r.World.Network.LiftExit(1)].Position;
            // The lift is gone: a network without it (the slope and zones stay).
            r.World.Network = ResortNetworkBuilder.Build(new NetworkLift[0], VisitorTestWorld.LoopZones().Slope(1, Mogul.Simulation.Economy.ResortValue.PisteColour.Blue, 1, 2),
                new[] { VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y) }, VisitorTestWorld.InValley);
            r.World.LiftCarriers.Remove(1);
            r.Step();
            foreach (var v in riders)
            {
                Assert.AreNotEqual(VisitorState.Riding, v.State);
                Assert.AreEqual(-1, v.Carrier);
                Assert.Less(math.distance(v.Position, top), 15f, "set down at the top station");
            }

            r.Step(100);
            Assert.IsTrue(riders.All(v => v.State == VisitorState.Skiing || v.State == VisitorState.Walking), "deciding their next move from the top");
        }
    }
}
