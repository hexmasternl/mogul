using System.Collections.Generic;
using System.Diagnostics;
using Mogul.Simulation.Viewing;
using Mogul.Simulation.Visitors;
using NUnit.Framework;
using Unity.Mathematics;

namespace Mogul.Tests.Visitors
{
    /// <summary>
    /// game-play-visitor-inspect 6.1: the cost of a tap pick among 500 drawn visitors and of a What visitors say refresh
    /// with 500 visitors' thoughts. Both run at most a few times a second, so a generous bound of 1 ms each keeps them far
    /// below a frame at 60 fps. The measured numbers are printed for the task notes.
    /// </summary>
    public sealed class VisitorInspectPerformanceTests
    {
        private const int Visitors = 500;
        private const int Runs = 200;

        [Test]
        public void ATapPick_Among500Visitors_TakesUnderAMillisecond()
        {
            var random = new Random(7u);
            var candidates = new List<PickCandidate>(Visitors);
            for (var id = 1; id <= Visitors; id++)
            {
                candidates.Add(new PickCandidate(id, random.NextFloat2(new float2(0f, 0f), new float2(1920f, 1080f)), random.NextFloat(20f, 600f)));
            }

            VisitorPicking.Pick(candidates, new float2(960f, 540f), VisitorPicking.HalfTargetPx); // warm up
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < Runs; i++)
            {
                VisitorPicking.Pick(candidates, new float2(9.6f * (i % 200), 540f), VisitorPicking.HalfTargetPx);
            }

            var ms = watch.Elapsed.TotalMilliseconds / Runs;
            TestContext.WriteLine($"Tap pick among {Visitors} visitors: {ms:0.0000} ms");
            Assert.Less(ms, 1.0);
        }

        [Test]
        public void AFeedRefresh_With500VisitorsThoughts_TakesUnderAMillisecond()
        {
            const long hour = 3600;
            var feed = new ThoughtFeed();
            var random = new Random(11u);
            for (var id = 1; id <= Visitors; id++)
            {
                for (var k = 0; k < 5; k++) // a full ring of thoughts each
                {
                    var time = 9 * hour + random.NextInt(0, 7 * (int)hour);
                    var lift = random.NextInt(1, 11);
                    feed.Record(id, random.NextBool()
                        ? new Thought(time, ThoughtKind.LongWait, ThoughtSubjectKind.Lift, lift, random.NextInt(6, 30), false)
                        : new Thought(time, ThoughtKind.ShortWait, ThoughtSubjectKind.Lift, lift, 0, true));
                }
            }

            feed.Top(16 * hour, false); // warm up
            var watch = Stopwatch.StartNew();
            for (var i = 0; i < Runs; i++)
            {
                feed.Top(16 * hour, false);
                feed.Top(16 * hour, true);
            }

            var ms = watch.Elapsed.TotalMilliseconds / Runs;
            TestContext.WriteLine($"Feed refresh (both lists) with {Visitors} visitors: {ms:0.0000} ms");
            Assert.Less(ms, 1.0);
        }
    }
}
