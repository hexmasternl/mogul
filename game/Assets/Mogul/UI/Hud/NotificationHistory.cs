using System;
using System.Collections.Generic;
using Mogul.Simulation.Views;

namespace Mogul.UI.Hud
{
    /// <summary>
    /// The notification pill's rules (game-ui-notification-pill design §1, §2; spec player-notifications), free of
    /// rendering: the 25 latest notifications of the session, newest first, with their read state; the unread count;
    /// whether the pill has appeared; the takeover (the latest notification, for 10 seconds of real time or until OK);
    /// and whether the drawer is open. Time is real seconds from an injected clock; call <see cref="Tick"/> each frame.
    /// Session-only: nothing here is saved.
    /// </summary>
    public sealed class NotificationHistory
    {
        /// <summary>How many notifications the history keeps.</summary>
        public const int MaxEntries = 25;

        /// <summary>How long a new notification takes over the pill without OK (real seconds).</summary>
        public const double TakeoverSeconds = 10.0;

        private readonly Func<double> _clock;
        private readonly List<Entry> _entries = new List<Entry>();
        private double _takeoverSince;

        public NotificationHistory(Func<double> clock) => _clock = clock ?? throw new ArgumentNullException(nameof(clock));

        /// <summary>Raised whenever the entries, read states, takeover, appearance or open state may have changed.</summary>
        public event Action Changed;

        /// <summary>The history, newest first, at most <see cref="MaxEntries"/>.</summary>
        public IReadOnlyList<Entry> Entries => _entries;

        /// <summary>The newest notification, or null.</summary>
        public Notification Latest => _entries.Count > 0 ? _entries[0].Notification : null;

        public int UnreadCount
        {
            get
            {
                var n = 0;
                foreach (var e in _entries)
                {
                    n += e.IsRead ? 0 : 1;
                }

                return n;
            }
        }

        /// <summary>True from the first notification of the session on: the pill stays shown from then.</summary>
        public bool HasAppeared { get; private set; }

        /// <summary>The notification taking over the pill, or null in the normal state.</summary>
        public Notification Takeover { get; private set; }

        /// <summary>True while the drawer is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Connects the history to a feed; returns an action that disconnects it.</summary>
        public Action Listen(INotificationFeed feed)
        {
            feed.Raised += Add;
            return () => feed.Raised -= Add;
        }

        /// <summary>
        /// Adds a notification at the top, unread, dropping the oldest beyond <see cref="MaxEntries"/>. It takes over the
        /// pill (latest wins, the timer restarts) unless the drawer is open, where it simply tops the list. A notification
        /// added again (same id) moves to the top as unread.
        /// </summary>
        public void Add(Notification notification)
        {
            if (notification == null)
            {
                return;
            }

            var existing = _entries.FindIndex(e => e.Notification.Id == notification.Id);
            if (existing >= 0)
            {
                Forget(_entries[existing]);
                _entries.RemoveAt(existing);
            }

            _entries.Insert(0, new Entry(notification));
            notification.Changed += OnRetext;
            while (_entries.Count > MaxEntries)
            {
                Forget(_entries[_entries.Count - 1]);
                _entries.RemoveAt(_entries.Count - 1);
            }

            HasAppeared = true;
            if (!IsOpen)
            {
                Takeover = notification;
                _takeoverSince = _clock();
            }

            Changed?.Invoke();
        }

        /// <summary>Whether <paramref name="notification"/> is in the history and read.</summary>
        public bool IsRead(Notification notification) => Find(notification?.Id ?? -1)?.IsRead ?? false;

        /// <summary>OK on the pill: the takeover notification is read and the pill returns to the normal state.</summary>
        public bool Acknowledge()
        {
            var takeover = Takeover;
            if (takeover == null)
            {
                return false;
            }

            Takeover = null;
            SetRead(takeover.Id);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Marks one notification read (opened from the drawer, or its Show me or action ran).</summary>
        public bool MarkRead(long id)
        {
            if (!SetRead(id))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Marks every notification read.</summary>
        public bool MarkAllRead()
        {
            var changed = false;
            foreach (var e in _entries)
            {
                changed |= !e.IsRead;
                e.IsRead = true;
            }

            if (changed)
            {
                Changed?.Invoke();
            }

            return changed;
        }

        /// <summary>Returns the pill to the normal state; the notification stays as it is (unread unless read).</summary>
        public bool EndTakeover()
        {
            if (Takeover == null)
            {
                return false;
            }

            Takeover = null;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Opens the drawer (ends the takeover). False when it was open already or nothing has appeared.</summary>
        public bool Open()
        {
            if (IsOpen || !HasAppeared)
            {
                return false;
            }

            IsOpen = true;
            Takeover = null;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Closes the drawer. False when it was closed.</summary>
        public bool Close()
        {
            if (!IsOpen)
            {
                return false;
            }

            IsOpen = false;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Ends a takeover that has been on the pill for <see cref="TakeoverSeconds"/> of real time.</summary>
        public void Tick()
        {
            if (Takeover != null && _clock() - _takeoverSince >= TakeoverSeconds)
            {
                Takeover = null;
                Changed?.Invoke();
            }
        }

        private Entry Find(long id) => _entries.Find(e => e.Notification.Id == id);

        private bool SetRead(long id)
        {
            var entry = Find(id);
            if (entry == null || entry.IsRead)
            {
                return false;
            }

            entry.IsRead = true;
            return true;
        }

        private void Forget(Entry entry) => entry.Notification.Changed -= OnRetext;

        private void OnRetext(Notification notification) => Changed?.Invoke();

        /// <summary>One notification of the history and whether it was read.</summary>
        public sealed class Entry
        {
            internal Entry(Notification notification) => Notification = notification;

            public Notification Notification { get; }

            public bool IsRead { get; internal set; }
        }
    }
}
