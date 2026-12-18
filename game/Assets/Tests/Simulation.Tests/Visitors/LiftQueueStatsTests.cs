using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Economy.ResortValue;
using Mogul.Simulation.Views;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// Wait statistics and the long-queue warning (game-play-lift-queues 1.1 and 1.2, lift-queues spec). Lift 1 is a
    /// 600 p/h lift; its carriers are a stub that boards nobody, so the queue stays as the test puts it.
    /// </summary>
    public sealed class LiftQueueStatsTests
    {
        private static readonly long Day = VisitorSim.DayOf(2027, 1, 12);

        private static long At(double hour, long day = 0) => VisitorSystem.At(Day + day, hour);

        /// <summary>Carriers that never cross the loading point; <see cref="Boarding"/> false is a stopped lift.</summary>
        public sealed class StubCarriers : ILiftCarriers
        {
            private int _riders;

            /// <summary>Set to let one carrier with one free place cross the loading point in the next step.</summary>
            public bool CrossOnce;

            public int CarrierCount => 1;
            public bool Boarding { get; set; } = true;
            public double UpLength => 600.0;

            public void CrossedLoading(List<int> into)
            {
                if (CrossOnce)
                {
                    CrossOnce = false;
                    _riders = 0;
                    into.Add(0);
                }
            }

            public bool PassedUnloading(int carrier) => false;
            public int RidersOn(int carrier) => _riders;
            public int FreePlaces(int carrier) => 1 - _riders;

            public bool SetRiders(int carrier, int riders)
            {
                _riders = riders;
                return true;
            }

            public double UpDistance(int carrier) => -1.0;
            public float2 Position(int carrier) => float2.zero;
        }

        public sealed class Resort
        {
            public VisitorSystem System;
            public FixedVisitorWorld World;
            public StubCarriers Carriers;
            public long Now;
            public readonly List<Notification> Raised = new List<Notification>();

            public LiftQueueStats Stats => System.QueueStats;

            /// <summary>Sets lift <paramref name="liftId"/>'s queue to <paramref name="people"/> placeholder ids (only the count matters here).</summary>
            public void Queue(int people, int liftId = 1) => System.Queues[liftId] = Enumerable.Range(100_000, people).ToList();

            /// <summary>Steps to <paramref name="until"/> in steps of <paramref name="step"/> game seconds.</summary>
            public void RunTo(long until, long step = 60)
            {
                VisitorSim.Run(System, World, Now, until, step);
                Now = until;
            }
        }

        public static Resort Build(double hour = 10.0, float capacity = 600f, bool stub = true)
        {
            var network = ResortNetworkBuilder.Build(new[] { VisitorTestWorld.Lift(1, 1000f, 300f, 900f, capacity) },
                VisitorTestWorld.LoopZones().Slope(1, PisteColour.Blue, 1, 2),
                new[] { VisitorTestWorld.Hotel(1, VisitorSim.HotelAt.x, VisitorSim.HotelAt.y) }, VisitorTestWorld.InValley);
            var (system, world) = VisitorSim.HotelWorld(200, network);
            system.Tuning.ArrivalShare = 0f;
            system.Tuning.Catchment = 0f;
            var r = new Resort { System = system, World = world, Now = At(hour) };
            if (stub)
            {
                r.Carriers = new StubCarriers();
                world.LiftCarriers[1] = r.Carriers;
            }

            system.Raised += n => r.Raised.Add(n);
            return r;
        }

        // --- 1.1 wait now, peak, average ---------------------------------------------------------------------------

        [Test]
        public void HundredTwentyPeople_AtSixHundredPerHour_WaitTwelveMinutes()
        {
            var r = Build();
            r.Queue(120);
            r.RunTo(r.Now + 60);
            Assert.AreEqual(12, r.Stats.WaitOf(1));
            Assert.AreEqual(120, r.Stats.QueueOf(1));
            Assert.AreEqual("12 min", LiftQueueStats.Format(r.Stats.WaitOf(1)));
        }

        [Test]
        public void TheWait_IsRoundedUpToWholeMinutes()
        {
            Assert.AreEqual(1, LiftQueueStats.Estimate(1, 600.0));
            Assert.AreEqual(12, LiftQueueStats.Estimate(120, 600.0));
            Assert.AreEqual(13, LiftQueueStats.Estimate(121, 600.0));
        }

        [Test]
        public void AnEmptyQueue_WaitsZeroMinutes()
        {
            var r = Build();
            r.RunTo(r.Now + 60);
            Assert.AreEqual(0, r.Stats.WaitOf(1));
            Assert.IsFalse(LiftQueueStats.IsStopped(r.Stats.WaitOf(1)));
        }

        [Test]
        public void ABrokenDownLift_ReportsStopped()
        {
            var r = Build();
            r.Queue(30);
            r.RunTo(r.Now + 60);
            Assert.AreEqual(3, r.Stats.WaitOf(1));
            r.Carriers.Boarding = false; // broken down: the lift does not carry visitors
            r.RunTo(r.Now + 60);
            Assert.AreEqual(LiftQueueStats.Stopped, r.Stats.WaitOf(1));
            Assert.AreEqual("Stopped", LiftQueueStats.Format(r.Stats.WaitOf(1)));
        }

        [Test]
        public void BeforeTheLiftsOpen_TheWaitIsClosed()
        {
            var r = Build(hour: 8.0 + 10.0 / 60.0);
            r.Queue(15);
            r.RunTo(r.Now + 60);
            Assert.AreEqual(LiftQueueStats.Closed, r.Stats.WaitOf(1), "lift-queues \"Before opening\"");
            Assert.AreEqual("Closed", LiftQueueStats.Format(r.Stats.WaitOf(1)));
            Assert.IsFalse(LiftQueueStats.IsStopped(r.Stats.WaitOf(1)), "Closed is not Stopped");
        }

        [Test]
        public void EmptyingAfterClosing_TheWaitIsANumber()
        {
            var r = Build(hour: 17.5 + 5.0 / 60.0);
            r.Queue(60);
            r.RunTo(r.Now + 60);
            Assert.AreEqual(6, r.Stats.WaitOf(1), "lift-queues \"Emptying after closing\": 60 people at 600 p/h");
        }

        [Test]
        public void AFullClosedQueue_RaisesNoWarning_AndKeepsThePeakAtZero()
        {
            var r = Build(hour: 8.0);
            r.Queue(200);
            r.RunTo(At(8.5) - 60);
            Assert.AreEqual(LiftQueueStats.Closed, r.Stats.WaitOf(1), "Closed at 08:29");
            Assert.AreEqual(0, r.Stats.PeakOf(1), "the peak wait today is 0 min");
            Assert.AreEqual(0, Warnings(r).Count, "no long-queue warning");
        }

        [Test]
        public void AClosedLift_ShowsNoBadge()
        {
            Assert.AreEqual(0, Mogul.UI.Game.LiftWaitBadges.BandOf(LiftQueueStats.Closed), "lift-queues \"Closed lift\"");
            Assert.AreEqual(0, Mogul.UI.Game.LiftWaitBadges.BandOf(LiftQueueStats.Stopped));
            Assert.AreEqual(2, Mogul.UI.Game.LiftWaitBadges.BandOf(12));
        }

        [Test]
        public void ThePeak_IsKeptAfterTheQueueShrinks_AndResetsWhenTheLiftsOpen()
        {
            var r = Build(hour: 10.9);
            r.Queue(180); // 18 min
            r.RunTo(At(11.0));
            Assert.AreEqual(18, r.Stats.WaitOf(1));
            r.Queue(40); // 4 min
            r.RunTo(At(14.0), 600);
            // The opening week's first guests may join the placeholder queue, so the wait can be a minute more.
            Assert.That(r.Stats.WaitOf(1), Is.InRange(4, 5));
            Assert.AreEqual(18, r.Stats.PeakOf(1), "the peak today is still 18 min at 14:00");
            r.RunTo(At(8.6, 1), 1800);
            Assert.AreEqual(0, r.Stats.PeakOf(1), "the lifts opened the next morning");
        }

        [Test]
        public void TwoRidersWhoWaitedFourAndSixteenMinutes_AverageTen()
        {
            var stats = new LiftQueueStats();
            stats.RecordBoarding(4 * 60.0);
            stats.RecordBoarding(16 * 60.0);
            Assert.AreEqual(10.0, stats.AverageWaitToday, 1e-9);
            Assert.IsNull(stats.AverageWaitYesterday, "no complete day yet");
            stats.CloseDay();
            Assert.AreEqual(10.0, stats.AverageWaitYesterday.Value, 1e-9);
            Assert.AreEqual(0.0, stats.AverageWaitToday, "a day without boardings averages 0");
        }

        [Test]
        public void RidersBoardingAVirtualLift_RecordTheirMeasuredWaits()
        {
            var r = Build(stub: false);
            var g = r.System.Spawn(r.World, VisitorKind.StayGuest, r.World.AccommodationList[0], 2, 3, r.Now);
            var members = g.Members.Select(id => r.System.Registry.Find(id)).ToList();
            foreach (var v in members)
            {
                v.Skill = VisitorSkill.Intermediate;
                r.System.DropAt(r.World, v.Id, r.World.Network.LiftBase(1), r.Now);
                Assert.AreEqual(VisitorState.Queueing, v.State);
            }

            // As if they had joined 4 and 16 motion minutes ago.
            members[0].QueuedAt = r.System.MotionSeconds - 16 * 60.0;
            members[1].QueuedAt = r.System.MotionSeconds - 4 * 60.0;
            for (var i = 0; i < 2000 && members.Any(v => v.State == VisitorState.Queueing); i++)
            {
                r.System.Step(r.World, r.Now, r.Now + 6, 0.1);
                r.Now += 6;
            }

            Assert.AreEqual(2, r.Stats.TodayBoardings);
            Assert.AreEqual(10.0, r.Stats.AverageWaitToday, 0.25, "about 10 min: the carriers come every few seconds");
        }

        // --- 1.2 long-queue warning ------------------------------------------------------------------------------

        private static List<Notification> Warnings(Resort r) => r.Raised.Where(n => n.Severity == NotificationSeverity.Warning).ToList();

        [Test]
        public void TwentyFourMinutesFromTenToHalfPastTwelve_RaisesExactlyOneWarningAtEleven()
        {
            var r = Build(hour: 10.0);
            r.Queue(240); // 24 min
            r.RunTo(At(10.0 + 59.0 / 60.0));
            Assert.AreEqual(0, Warnings(r).Count, "not before an hour");
            r.RunTo(At(11.0) + 60);
            var warnings = Warnings(r);
            Assert.AreEqual(1, warnings.Count);
            Assert.AreEqual("Queue at Lift 1: 24 min", warnings[0].Title);
            Assert.AreEqual(At(11.0), warnings[0].RaisedAtGameTime, 60.0);
            Assert.IsTrue(warnings[0].WorldFocus.HasValue, "Show me");
            Assert.AreEqual(r.World.Network.Lifts[1].Entrance, warnings[0].WorldFocus.Value, "the base station");
            r.RunTo(At(12.5));
            Assert.AreEqual(1, Warnings(r).Count, "no other until 12:30");
        }

        [Test]
        public void FallingBelowTenMinutes_ReArmsTheWarning()
        {
            var r = Build(hour: 10.0);
            r.Queue(240);
            r.RunTo(At(11.5));
            Assert.AreEqual(1, Warnings(r).Count);
            r.Queue(150); // 15 min: not re-armed
            r.RunTo(At(11.75));
            Assert.AreEqual(15, r.Stats.WaitOf(1));
            r.Queue(220); // 22 min
            r.RunTo(At(13.0));
            Assert.That(r.Stats.WaitOf(1), Is.InRange(22, 23), "22 min, or 23 once the first guests joined the placeholder queue");
            Assert.AreEqual(1, Warnings(r).Count, "15 min does not re-arm");
            r.Queue(80); // 8 min
            r.RunTo(At(13.25));
            Assert.AreEqual(8, r.Stats.WaitOf(1));
            Assert.IsFalse(r.Stats.Lifts[1].Warned, "re-armed");
            r.Queue(220); // 22 min for an hour
            r.RunTo(At(14.3));
            Assert.AreEqual(2, Warnings(r).Count, "a second warning after falling to 8 min");
            // The opening week's first guests may join the placeholder queue, so the wait can be a minute more.
            Assert.That(Warnings(r)[1].Title, Is.EqualTo("Queue at Lift 1: 22 min").Or.EqualTo("Queue at Lift 1: 23 min"));
            Assert.AreEqual(14.25, VisitorSystem.HourOf((long)Warnings(r)[1].RaisedAtGameTime), 0.03, "an hour after the wait rose again");
        }

        [Test]
        public void AStoppedLift_RaisesNoWarning()
        {
            var r = Build(hour: 10.0);
            r.Queue(300);
            r.Carriers.Boarding = false;
            r.RunTo(At(13.0));
            Assert.AreEqual(0, Warnings(r).Count);
        }
    }
}
