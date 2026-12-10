using Mogul.Simulation.Views;
using Mogul.UI.Hud;
using NUnit.Framework;

namespace Mogul.Tests
{
    /// <summary>The notification pill's rules without rendering (spec player-notifications, game-ui-notification-pill 1.1).</summary>
    public sealed class NotificationHistoryTests
    {
        private double _now;
        private long _id;
        private NotificationHistory _history;
        private int _changes;

        [SetUp]
        public void CreateHistory()
        {
            _now = 100;
            _id = 0;
            _history = new NotificationHistory(() => _now);
            _changes = 0;
            _history.Changed += () => _changes++;
        }

        private Notification Raise(NotificationSeverity severity, string title)
        {
            var n = new Notification(++_id, severity, title, title + " in full.", 3600);
            _history.Add(n);
            return n;
        }

        [Test]
        public void QuietStart_ShowsNothing()
        {
            Assert.IsFalse(_history.HasAppeared, "no pill before the first notification");
            Assert.IsNull(_history.Latest);
            Assert.IsNull(_history.Takeover);
            Assert.AreEqual(0, _history.UnreadCount);
            Assert.IsFalse(_history.Open(), "nothing to open");
        }

        [Test]
        public void FirstNotification_MakesThePillAppear_AndTakesOver()
        {
            var n = Raise(NotificationSeverity.Warning, "Queue at Dorfbahn: 16 min");
            Assert.IsTrue(_history.HasAppeared);
            Assert.AreSame(n, _history.Takeover);
            Assert.AreSame(n, _history.Latest);
            Assert.AreEqual(1, _history.UnreadCount);
            Assert.AreEqual(1, _changes);
        }

        [Test]
        public void EverythingRead_KeepsThePill_WithNoUnread()
        {
            Raise(NotificationSeverity.Info, "Dorfbahn reopened");
            Raise(NotificationSeverity.Info, "Game saved");
            Assert.IsTrue(_history.MarkAllRead());
            _history.EndTakeover();
            Assert.IsTrue(_history.HasAppeared, "the pill stays");
            Assert.AreEqual(0, _history.UnreadCount);
            Assert.IsNull(_history.Takeover);
            Assert.AreEqual(2, _history.Entries.Count);
        }

        [Test]
        public void TwoUnread_CountsBoth_NewestFirst()
        {
            var a = Raise(NotificationSeverity.Info, "Dorfbahn reopened");
            var b = Raise(NotificationSeverity.Warning, "Queue at Dorfbahn: 16 min");
            Assert.AreEqual(2, _history.UnreadCount);
            Assert.AreSame(b, _history.Entries[0].Notification);
            Assert.AreSame(a, _history.Entries[1].Notification);
        }

        [Test]
        public void Ok_MarksTheTakeoverRead_AndEndsIt()
        {
            var a = Raise(NotificationSeverity.Info, "Dorfbahn reopened");
            var b = Raise(NotificationSeverity.Warning, "Queue at Dorfbahn: 16 min");
            Assert.IsTrue(_history.Acknowledge());
            Assert.IsNull(_history.Takeover);
            Assert.IsTrue(_history.IsRead(b));
            Assert.IsFalse(_history.IsRead(a), "only the takeover is read");
            Assert.AreEqual(1, _history.UnreadCount);
            Assert.IsFalse(_history.Acknowledge(), "no takeover left");
        }

        [Test]
        public void Timeout_EndsTheTakeover_AfterTenSeconds_LeavingItUnread()
        {
            var n = Raise(NotificationSeverity.Info, "Dorfbahn reopened");
            _now += 9.9;
            _history.Tick();
            Assert.AreSame(n, _history.Takeover, "still taking over before 10 s");
            _now += 0.2;
            _history.Tick();
            Assert.IsNull(_history.Takeover, "back to normal after 10 s");
            Assert.IsFalse(_history.IsRead(n), "a timeout is not reading");
            Assert.AreEqual(1, _history.UnreadCount);
        }

        [Test]
        public void PausedGame_TheTimerUsesRealTime()
        {
            // The clock is real time: game speed and pause never reach the history, so 10 real seconds end the takeover
            // whatever the game does.
            Raise(NotificationSeverity.Info, "Dorfbahn reopened");
            _now += NotificationHistory.TakeoverSeconds;
            _history.Tick();
            Assert.IsNull(_history.Takeover);
        }

        [Test]
        public void BurstOfTwo_LatestWins_AndTheTimerRestarts()
        {
            Raise(NotificationSeverity.Urgent, "Skier injured");
            _now += 6;
            var b = Raise(NotificationSeverity.Info, "Dorfbahn reopened");
            Assert.AreSame(b, _history.Takeover, "the latest wins, whatever its severity");
            _now += 6;
            _history.Tick();
            Assert.AreSame(b, _history.Takeover, "the timer restarted with the second");
            _now += 4;
            _history.Tick();
            Assert.IsNull(_history.Takeover);
            Assert.AreEqual(2, _history.UnreadCount);
        }

        [Test]
        public void TwentySixthNotification_DropsTheOldest()
        {
            var first = Raise(NotificationSeverity.Info, "Notification 1");
            for (var i = 2; i <= 25; i++)
            {
                Raise(NotificationSeverity.Info, "Notification " + i);
            }

            Assert.AreEqual(NotificationHistory.MaxEntries, _history.Entries.Count);
            var last = Raise(NotificationSeverity.Info, "Notification 26");
            Assert.AreEqual(NotificationHistory.MaxEntries, _history.Entries.Count);
            Assert.AreSame(last, _history.Entries[0].Notification);
            Assert.IsFalse(_history.Entries[_history.Entries.Count - 1].Notification == first, "the oldest is dropped");
            Assert.AreEqual(25, _history.UnreadCount);
        }

        [Test]
        public void MarkAllRead_ReadsEveryEntry_AndSaysWhetherAnythingChanged()
        {
            Raise(NotificationSeverity.Info, "a");
            Raise(NotificationSeverity.Warning, "b");
            Raise(NotificationSeverity.Urgent, "c");
            Assert.IsTrue(_history.MarkAllRead());
            Assert.AreEqual(0, _history.UnreadCount);
            Assert.IsFalse(_history.MarkAllRead(), "nothing left to read");
        }

        [Test]
        public void OpenDrawer_EndsTheTakeover_AndNewNotificationsOnlyTopTheList()
        {
            Raise(NotificationSeverity.Info, "a");
            Assert.IsTrue(_history.Open());
            Assert.IsNull(_history.Takeover, "opening ends the takeover");
            var b = Raise(NotificationSeverity.Warning, "b");
            Assert.IsNull(_history.Takeover, "no takeover while the drawer is open");
            Assert.AreSame(b, _history.Latest);
            Assert.IsTrue(_history.Close());
            Assert.IsFalse(_history.Close());
        }

        [Test]
        public void MarkRead_ReadsOne()
        {
            var a = Raise(NotificationSeverity.Info, "a");
            Raise(NotificationSeverity.Info, "b");
            Assert.IsTrue(_history.MarkRead(a.Id));
            Assert.IsFalse(_history.MarkRead(a.Id), "already read");
            Assert.AreEqual(1, _history.UnreadCount);
        }

        [Test]
        public void SameIdAgain_MovesToTheTop_Unread()
        {
            var a = Raise(NotificationSeverity.Info, "a");
            Raise(NotificationSeverity.Info, "b");
            _history.MarkAllRead();
            _history.Add(a);
            Assert.AreEqual(2, _history.Entries.Count);
            Assert.AreSame(a, _history.Latest);
            Assert.IsFalse(_history.IsRead(a));
            Assert.AreSame(a, _history.Takeover);
        }
    }
}
