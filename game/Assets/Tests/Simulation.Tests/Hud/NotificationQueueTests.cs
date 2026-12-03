using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using NUnit.Framework;

namespace Mogul.Tests
{
    /// <summary>The drawer's rules without rendering (spec player-notifications, game-player-hud task 4.1).</summary>
    public sealed class NotificationQueueTests
    {
        private double _now;
        private long _id;
        private NotificationQueue _queue;
        private int _changes;

        [SetUp]
        public void CreateQueue()
        {
            _now = 100;
            _id = 0;
            _queue = new NotificationQueue(() => _now);
            _changes = 0;
            _queue.Changed += () => _changes++;
        }

        private Notification Raise(NotificationSeverity severity, string title)
        {
            var n = new Notification(++_id, severity, title, title + " in full.", 3600);
            _queue.Add(n);
            return n;
        }

        [Test]
        public void QuietStart_ShowsNothing()
        {
            Assert.IsNull(_queue.Shown);
            Assert.AreEqual(0, _queue.UnreadCount);
            Assert.AreEqual(0, _queue.MoreCount);
            Assert.IsFalse(_queue.CanDismiss);
            Assert.IsFalse(_queue.Open());
        }

        [Test]
        public void NewNotification_IsShown_AndRaisesChanged()
        {
            var n = Raise(NotificationSeverity.Warning, "Queue at Dorfbahn: 16 min");
            Assert.AreSame(n, _queue.Shown);
            Assert.AreEqual(0, _queue.MoreCount);
            Assert.AreEqual(1, _changes);
        }

        [Test]
        public void ThreeUnread_ShowsUrgent_With2More()
        {
            Raise(NotificationSeverity.Info, "Dorfbahn reopened");
            Raise(NotificationSeverity.Warning, "Queue at Dorfbahn: 16 min");
            var urgent = Raise(NotificationSeverity.Urgent, "Skier injured on Talabfahrt");
            Assert.AreSame(urgent, _queue.Shown);
            Assert.AreEqual(2, _queue.MoreCount);
            Assert.AreEqual(3, _queue.UnreadCount);
        }

        [Test]
        public void WorkingThroughTheQueue_OpenAndCloseUrgent_ShowsWarningWith1More()
        {
            Raise(NotificationSeverity.Info, "Dorfbahn reopened");
            var warning = Raise(NotificationSeverity.Warning, "Queue at Dorfbahn: 16 min");
            Raise(NotificationSeverity.Urgent, "Skier injured on Talabfahrt");

            Assert.IsTrue(_queue.Open());
            Assert.IsTrue(_queue.IsOpen);
            Assert.IsTrue(_queue.Close());
            Assert.IsFalse(_queue.IsOpen);
            Assert.AreSame(warning, _queue.Shown);
            Assert.AreEqual(1, _queue.MoreCount);
            Assert.AreEqual(2, _queue.UnreadCount, "the Urgent one is read");
        }

        [Test]
        public void EqualSeverity_ShowsTheOldestFirst()
        {
            var first = Raise(NotificationSeverity.Warning, "First");
            Raise(NotificationSeverity.Warning, "Second");
            Assert.AreSame(first, _queue.Shown);
        }

        [Test]
        public void ClosingTheLast_HidesTheDrawer()
        {
            Raise(NotificationSeverity.Warning, "Only");
            _queue.Open();
            _queue.Close();
            Assert.IsNull(_queue.Shown);
            Assert.AreEqual(0, _queue.UnreadCount);
        }

        [Test]
        public void OpenNotification_StaysWhileAMoreUrgentOneArrives()
        {
            var warning = Raise(NotificationSeverity.Warning, "Queue");
            _queue.Open();
            var urgent = Raise(NotificationSeverity.Urgent, "Injury");
            Assert.AreSame(warning, _queue.Shown, "the open message is not swapped under the reader");
            Assert.AreEqual(1, _queue.MoreCount);
            _queue.Close();
            Assert.AreSame(urgent, _queue.Shown);
        }

        [Test]
        public void InfoFades_After8Seconds_AndIsNoLongerUnread()
        {
            Raise(NotificationSeverity.Info, "Dorfbahn reopened");
            _now += 7.9;
            _queue.Tick();
            Assert.IsNotNull(_queue.Shown, "still shown at 7.9 s");
            _now += 0.1;
            _queue.Tick();
            Assert.IsNull(_queue.Shown);
            Assert.AreEqual(0, _queue.UnreadCount);
        }

        [Test]
        public void OpenedInfo_DoesNotFade()
        {
            var info = Raise(NotificationSeverity.Info, "Dorfbahn reopened");
            _queue.Open();
            _now += 60;
            _queue.Tick();
            Assert.AreSame(info, _queue.Shown);
            Assert.IsTrue(_queue.IsOpen);
        }

        [Test]
        public void InfoBehindAnUrgent_GetsItsOwn8SecondsOnceShown()
        {
            var info = Raise(NotificationSeverity.Info, "Dorfbahn reopened");
            Raise(NotificationSeverity.Urgent, "Injury");
            _now += 30;
            _queue.Tick();
            Assert.AreEqual(2, _queue.UnreadCount, "a queued Info does not fade unseen");
            _queue.Open();
            _queue.Close();
            Assert.AreSame(info, _queue.Shown);
            _now += 7;
            _queue.Tick();
            Assert.AreSame(info, _queue.Shown);
            _now += 1;
            _queue.Tick();
            Assert.IsNull(_queue.Shown);
        }

        [Test]
        public void UrgentStays_ForMinutes()
        {
            var urgent = Raise(NotificationSeverity.Urgent, "Injury");
            _now += 600;
            _queue.Tick();
            Assert.AreSame(urgent, _queue.Shown);
        }

        [Test]
        public void WarningStays_UntilOpenedOrDismissed()
        {
            var warning = Raise(NotificationSeverity.Warning, "Queue");
            _now += 600;
            _queue.Tick();
            Assert.AreSame(warning, _queue.Shown);
        }

        [Test]
        public void DismissWarning_ShowsTheNext_OrHidesWhenNone()
        {
            Raise(NotificationSeverity.Warning, "Queue");
            var info = Raise(NotificationSeverity.Info, "Reopened");
            Assert.IsTrue(_queue.CanDismiss);
            Assert.IsTrue(_queue.Dismiss());
            Assert.AreSame(info, _queue.Shown);
            Assert.IsTrue(_queue.Dismiss(), "Info can be dismissed too");
            Assert.IsNull(_queue.Shown);
        }

        [Test]
        public void Urgent_CannotBeDismissedUnread()
        {
            var urgent = Raise(NotificationSeverity.Urgent, "Injury");
            Assert.IsFalse(_queue.CanDismiss);
            Assert.IsFalse(_queue.Dismiss());
            Assert.AreSame(urgent, _queue.Shown);
        }

        [Test]
        public void NothingIsDismissedWhileOpen()
        {
            Raise(NotificationSeverity.Warning, "Queue");
            _queue.Open();
            Assert.IsFalse(_queue.CanDismiss);
            Assert.IsFalse(_queue.Dismiss());
        }

        [Test]
        public void Listen_TakesNotificationsFromAFeed_UntilDisconnected()
        {
            var feed = new PlaceholderNotificationFeed();
            var stop = _queue.Listen(feed);
            feed.Raise(NotificationSeverity.Warning, "Queue", "Long queue.");
            Assert.AreEqual(1, _queue.UnreadCount);
            stop();
            feed.Raise(NotificationSeverity.Warning, "Another", "More.");
            Assert.AreEqual(1, _queue.UnreadCount);
        }
    }
}
