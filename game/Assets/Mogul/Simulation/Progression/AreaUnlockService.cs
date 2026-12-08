using System;
using System.Collections.Generic;
using Mogul.Simulation.Session;
using Mogul.Simulation.Views;

namespace Mogul.Simulation.Progression
{
    /// <summary>
    /// Keeps the offered area's progress current and tells the player once when it is ready (game-play-area-unlocks
    /// design §6). The session refreshes it after builds, reveals and every simulation step (reputation, demolitions and
    /// the day's skier count); <see cref="ProgressChanged"/> is raised only when a value or the offered area changed.
    /// </summary>
    public sealed class AreaUnlockService : INotificationFeed
    {
        /// <summary>The first id unlock notifications use (visitors 2,000,000, research 3,000,000).</summary>
        public const long FirstNotificationId = 4_000_000;

        private readonly GameSession _session;
        private readonly List<string> _notified = new List<string>();
        private int[] _values = Array.Empty<int>();
        private string _area;

        public AreaUnlockService(GameSession session) => _session = session ?? throw new ArgumentNullException(nameof(session));

        /// <summary>Raised when the offered area or one of its requirement values changed.</summary>
        public event Action ProgressChanged;

        /// <summary>The "… is ready to buy" notifications.</summary>
        public event Action<Notification> Raised;

        /// <summary>The areas whose ready notification was raised (saved).</summary>
        public IReadOnlyList<string> NotifiedAreas => _notified;

        /// <summary>The next notification id (saved, so ids stay unique after loading).</summary>
        public long NextNotificationId { get; private set; } = FirstNotificationId;

        /// <summary>True while a save is restored: no notification and no progress notice.</summary>
        internal bool Suspended { get; set; }

        /// <summary>The first unrevealed area in the reveal order, or null when every area is revealed (or there is no play area).</summary>
        public string OfferedAreaId => _session.PlayArea?.NextToReveal;

        /// <summary>The offered area's offer, or null.</summary>
        public AreaOffer Offer => OfferedAreaId is string id ? _session.UnlockSettings.OfferFor(id) : null;

        /// <summary>The offered area's requirement progress (empty without an offer).</summary>
        public List<RequirementProgress> Progress() => RequirementEvaluator.EvaluateAll(_session, Offer);

        /// <summary>Whether every requirement of the offered area is met.</summary>
        public bool IsReady => RequirementEvaluator.AllMet(_session, Offer);

        public static string ReadyTitle(string areaName) => areaName + " is ready to buy";

        public static string ReadyMessage(string areaName) =>
            $"Every requirement for {areaName} is met. Open Land in the Resort menu to buy it.";

        /// <summary>Re-evaluates the offered area; raises <see cref="ProgressChanged"/> and the ready notification as needed.</summary>
        public void Refresh()
        {
            if (Suspended)
            {
                return;
            }

            var offer = Offer;
            var area = offer?.AreaId;
            var changed = area != _area;
            var count = offer?.Requirements.Count ?? 0;
            if (_values.Length != count)
            {
                _values = new int[count];
                changed = true;
            }

            var ready = offer != null;
            for (var i = 0; i < count; i++)
            {
                var r = offer.Requirements[i];
                var value = RequirementEvaluator.Current(_session, r);
                changed |= value != _values[i];
                _values[i] = value;
                ready &= value >= r.Target;
            }

            _area = area;
            if (changed)
            {
                ProgressChanged?.Invoke();
            }

            if (ready && !_notified.Contains(area))
            {
                _notified.Add(area);
                var name = _session.PlayArea.Definition.Get(area)?.Name ?? area;
                Raised?.Invoke(new Notification(NextNotificationId++, NotificationSeverity.Info, ReadyTitle(name), ReadyMessage(name),
                    _session.Calendar.GameSeconds));
            }
        }

        /// <summary>Puts back the saved notified areas and notification id.</summary>
        internal void Restore(IEnumerable<string> notified, long nextNotificationId)
        {
            _notified.Clear();
            if (notified != null)
            {
                _notified.AddRange(notified);
            }

            NextNotificationId = Math.Max(FirstNotificationId, nextNotificationId);
        }
    }
}
