using System;
using System.Collections.Generic;
using Mogul.Simulation.Views;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The notification drawer's rules (game-player-hud design §5, spec player-notifications), free of rendering:
    /// unread notifications ordered by severity (Urgent first) and then age, the one shown, how many more wait, Info
    /// fading after <see cref="InfoSeconds"/> of being shown unopened, Dismiss for Info and Warning only, and read on
    /// Close. Time is real seconds from an injected clock; call <see cref="Tick"/> to apply the fade.
    /// </summary>
    public sealed class NotificationQueue
    {
        /// <summary>How long an unopened Info notification stays shown (real seconds).</summary>
        public const double InfoSeconds = 8.0;

        private readonly Func<double> _clock;
        private readonly List<Entry> _unread = new List<Entry>();
        private long _sequence;
        private Entry _shown;
        private double _shownSince;

        public NotificationQueue(Func<double> clock) => _clock = clock ?? throw new ArgumentNullException(nameof(clock));

        /// <summary>Raised whenever <see cref="Shown"/>, <see cref="MoreCount"/> or <see cref="IsOpen"/> may have changed.</summary>
        public event Action Changed;

        /// <summary>The notification in the collapsed line (or the open drawer); null when there is none.</summary>
        public Notification Shown => _shown?.Notification;

        /// <summary>How many unread notifications there are, the shown one included.</summary>
        public int UnreadCount => _unread.Count;

        /// <summary>How many other unread notifications wait behind the shown one (the "+N" chip).</summary>
        public int MoreCount => Math.Max(0, _unread.Count - 1);

        /// <summary>True while the drawer shows the full message of <see cref="Shown"/>.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Whether the collapsed line offers Dismiss: Info and Warning, never Urgent, and not while open.</summary>
        public bool CanDismiss => _shown != null && !IsOpen && _shown.Notification.Severity != NotificationSeverity.Urgent;

        /// <summary>Connects the queue to a feed; returns an action that disconnects it.</summary>
        public Action Listen(INotificationFeed feed)
        {
            feed.Raised += Add;
            return () => feed.Raised -= Add;
        }

        public void Add(Notification notification)
        {
            if (notification == null)
            {
                return;
            }

            _unread.Add(new Entry(notification, _sequence++));
            _unread.Sort(Order);
            UpdateShown();
            Changed?.Invoke();
        }

        /// <summary>Opens the drawer on the shown notification. It does not fade while open.</summary>
        public bool Open()
        {
            if (_shown == null || IsOpen)
            {
                return false;
            }

            IsOpen = true;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Closes the open drawer: the notification is read and leaves; the next one is shown.</summary>
        public bool Close()
        {
            if (!IsOpen)
            {
                return false;
            }

            IsOpen = false;
            Remove(_shown);
            return true;
        }

        /// <summary>Removes the shown notification unread-but-handled, if it may be dismissed.</summary>
        public bool Dismiss()
        {
            if (!CanDismiss)
            {
                return false;
            }

            Remove(_shown);
            return true;
        }

        /// <summary>Lets an unopened Info notification fade once it has been shown long enough.</summary>
        public void Tick()
        {
            if (_shown != null && !IsOpen && _shown.Notification.Severity == NotificationSeverity.Info
                && _clock() - _shownSince >= InfoSeconds)
            {
                Remove(_shown);
            }
        }

        private void Remove(Entry entry)
        {
            _unread.Remove(entry);
            UpdateShown();
            Changed?.Invoke();
        }

        /// <summary>The first in order is shown, except that an open notification stays until it is closed.</summary>
        private void UpdateShown()
        {
            if (IsOpen && _shown != null && _unread.Contains(_shown))
            {
                return;
            }

            var next = _unread.Count > 0 ? _unread[0] : null;
            if (next != _shown)
            {
                _shown = next;
                _shownSince = _clock();
            }
        }

        private static int Order(Entry a, Entry b)
        {
            var bySeverity = ((int)b.Notification.Severity).CompareTo((int)a.Notification.Severity);
            return bySeverity != 0 ? bySeverity : a.Sequence.CompareTo(b.Sequence);
        }

        private sealed class Entry
        {
            public Entry(Notification notification, long sequence)
            {
                Notification = notification;
                Sequence = sequence;
            }

            public Notification Notification { get; }

            public long Sequence { get; }
        }
    }
}
