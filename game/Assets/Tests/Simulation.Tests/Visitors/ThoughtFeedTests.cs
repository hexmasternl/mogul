using Mogul.Simulation.Visitors;
using NUnit.Framework;

namespace Mogul.Tests.Visitors
{
    /// <summary>visitor-feed "Thoughts grouped by kind and place" (game-play-visitor-inspect 2.4).</summary>
    public sealed class ThoughtFeedTests
    {
        private const long Hour = 3600;

        private static Thought Wait(long time, int minutes, int lift = 1) => new Thought(time, ThoughtKind.LongWait, ThoughtSubjectKind.Lift, lift, minutes, false);

        [Test]
        public void ThirtyFourWaits_AveragingSeventeen_GiveOneEntry()
        {
            var feed = new ThoughtFeed();
            for (var id = 1; id <= 34; id++)
            {
                feed.Record(id, Wait(10 * Hour + id, id % 2 == 0 ? 16 : 18));
            }

            var top = feed.Top(12 * Hour, false);
            Assert.AreEqual(1, top.Count);
            Assert.AreEqual(34, top[0].Visitors);
            Assert.AreEqual(17f, top[0].AverageValue, 1e-3f);
            Assert.IsEmpty(feed.Top(12 * Hour, true));
        }

        [Test]
        public void OldThoughts_DropOut_After24Hours()
        {
            var feed = new ThoughtFeed();
            feed.Record(1, Wait(10 * Hour, 15));
            Assert.AreEqual(1, feed.Top(10 * Hour + 23 * Hour, false).Count, "23 hours later");
            Assert.AreEqual(0, feed.Top(10 * Hour + 25 * Hour, false).Count, "25 hours later");
            Assert.AreEqual(0, feed.GroupCount, "dropped for good");
        }

        [Test]
        public void ADepartedVisitor_IsNotCounted()
        {
            var feed = new ThoughtFeed();
            feed.Record(1, Wait(10 * Hour, 15));
            feed.Record(2, Wait(10 * Hour, 15));
            feed.Forget(1);
            Assert.AreEqual(1, feed.Top(11 * Hour, false)[0].Visitors);
            feed.Forget(2);
            Assert.IsEmpty(feed.Top(11 * Hour, false));
        }

        [Test]
        public void TopEight_MostVisitorsFirst_TiesByKindThenSubject()
        {
            var feed = new ThoughtFeed();
            for (var lift = 1; lift <= 10; lift++)
            {
                for (var v = 0; v < lift; v++)
                {
                    feed.Record(v + 1, Wait(10 * Hour, 12, lift));
                }
            }

            feed.Record(1, new Thought(10 * Hour, ThoughtKind.LiftStoppedQueueing, ThoughtSubjectKind.Lift, 1, 0, false));
            var top = feed.Top(11 * Hour, false);
            Assert.AreEqual(8, top.Count);
            Assert.AreEqual(10, top[0].SubjectId);
            Assert.AreEqual(3, top[7].SubjectId, "lifts 10 … 3");

            var tie = new ThoughtFeed();
            tie.Record(1, Wait(10 * Hour, 12, 5));
            tie.Record(2, Wait(10 * Hour, 12, 2));
            var order = tie.Top(11 * Hour, false);
            Assert.AreEqual(2, order[0].SubjectId);
        }

        [Test]
        public void ALapper_CountsOnce_AndTheirLatestValueCounts()
        {
            var feed = new ThoughtFeed();
            feed.Record(1, Wait(10 * Hour, 10));
            feed.Record(1, Wait(12 * Hour, 20));
            var top = feed.Top(13 * Hour, false);
            Assert.AreEqual(1, top[0].Visitors);
            Assert.AreEqual(20f, top[0].AverageValue);
        }
    }
}
