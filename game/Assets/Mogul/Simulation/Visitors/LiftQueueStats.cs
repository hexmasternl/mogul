using System;
using System.Collections.Generic;
using System.Globalization;
using Mogul.Simulation.Views;
using Unity.Mathematics;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// The wait statistics of every lift (game-play-lift-queues design §1, lift-queues spec): the wait now (or Stopped),
    /// the peak wait today, the long-queue spell and warning, and the day's measured waits of all boardings.
    /// <para>
    /// Waits are in <b>motion minutes</b> (real minutes at Play, game-play-real-time-motion): a lift's capacity is
    /// people per motion hour, so 120 people at 600 p/h wait 12 min. The long-queue spell and the day boundaries are
    /// game (calendar) times like every other schedule: the spell needs one game hour, peaks reset when the lifts open,
    /// and the day's waits close at the 21:00 night sweep so the nightly resort value reads the day just played.
    /// </para>
    /// </summary>
    public sealed class LiftQueueStats
    {
        /// <summary>The wait reported for a lift that is not carrying visitors.</summary>
        public const int Stopped = -1;

        /// <summary>
        /// The wait reported for a lift that is able to run but stopped by the lift hours: before opening, or after closing
        /// once it has emptied (lift-queues "Closed wait", game-play-lift-opening-hours design D5).
        /// </summary>
        public const int Closed = -2;

        /// <summary>One lift's figures.</summary>
        public sealed class Lift
        {
            /// <summary>People in the queue at the last update.</summary>
            public int Queue;

            /// <summary>Wait now in whole motion minutes, or <see cref="Stopped"/>.</summary>
            public int Wait;

            /// <summary>Highest wait today (motion minutes); 0 after the lifts open.</summary>
            public int PeakToday;

            /// <summary>Game time the current spell at the long-queue wait or more began; NaN outside a spell.</summary>
            public double SpellStart = double.NaN;

            /// <summary>The long-queue warning was raised and is not re-armed yet.</summary>
            public bool Warned;
        }

        private readonly SortedDictionary<int, Lift> _lifts = new SortedDictionary<int, Lift>();

        /// <summary>Lifts by id.</summary>
        public IReadOnlyDictionary<int, Lift> Lifts => _lifts;

        /// <summary>Motion seconds waited by today's riders, summed.</summary>
        public double TodayWaitSeconds { get; internal set; }

        /// <summary>Boardings today.</summary>
        public int TodayBoardings { get; internal set; }

        /// <summary>Motion seconds waited by the riders of the previous complete day.</summary>
        public double YesterdayWaitSeconds { get; internal set; }

        /// <summary>Boardings of the previous complete day.</summary>
        public int YesterdayBoardings { get; internal set; }

        /// <summary>Whether a complete day has been recorded (the resort value's queue multiplier is 1.0 before).</summary>
        public bool HasYesterday { get; internal set; }

        /// <summary>Today's average wait in motion minutes; 0 without boardings.</summary>
        public double AverageWaitToday => TodayBoardings > 0 ? TodayWaitSeconds / TodayBoardings / 60.0 : 0.0;

        /// <summary>The previous complete day's average wait in motion minutes; null before the first complete day.</summary>
        public double? AverageWaitYesterday => HasYesterday ? YesterdayBoardings > 0 ? YesterdayWaitSeconds / YesterdayBoardings / 60.0 : 0.0 : (double?)null;

        /// <summary>The wait now of <paramref name="liftId"/> in motion minutes, or <see cref="Stopped"/>; 0 for a lift not seen yet.</summary>
        public int WaitOf(int liftId) => _lifts.TryGetValue(liftId, out var l) ? l.Wait : 0;

        public int PeakOf(int liftId) => _lifts.TryGetValue(liftId, out var l) ? l.PeakToday : 0;

        public int QueueOf(int liftId) => _lifts.TryGetValue(liftId, out var l) ? l.Queue : 0;

        public static bool IsStopped(int wait) => wait == Stopped;

        /// <summary>Whether the wait is <see cref="Closed"/>: stopped only by the lift hours.</summary>
        public static bool IsClosed(int wait) => wait == Closed;

        /// <summary>Whether the wait is a number of minutes (the lift carries visitors), not Stopped or Closed.</summary>
        public static bool IsNumber(int wait) => wait >= 0;

        /// <summary>"12 min", "Stopped" or "Closed".</summary>
        public static string Format(int wait) => wait == Stopped ? "Stopped" : wait == Closed ? "Closed" :wait.ToString(CultureInfo.InvariantCulture) + " min";

        /// <summary>Wait in whole motion minutes, rounded up: people ÷ people per hour × 60.</summary>
        public static int Estimate(int people, double capacityPerHour)
        {
            if (people <= 0)
            {
                return 0;
            }

            if (capacityPerHour <= 0.0)
            {
                return Stopped;
            }

            return (int)Math.Ceiling(people * 60.0 / capacityPerHour - 1e-9);
        }

        public static string WarningTitle(string lift, int wait) => "Queue at " + lift + ": " + wait.ToString(CultureInfo.InvariantCulture) + " min";

        public static string WarningMessage(string lift, int wait) =>
            "Visitors have waited " + wait.ToString(CultureInfo.InvariantCulture) + " min or more at " + lift
            + " for an hour. Build a second lift nearby or raise this lift's speed to shorten the queue.";

        /// <summary>
        /// Updates one lift after boarding (design §1, §5): the wait from its queue and capacity, the peak, and the
        /// long-queue spell. Returns a Warning to raise when the spell reached one game hour, else null. A lift that does
        /// not run reads Closed when <paramref name="closedForHours"/> (only the lift hours stop it), else Stopped; neither
        /// counts towards the peak or the long-queue spell.
        /// </summary>
        public Notification Update(int liftId, string name, float2 location, int queue, double capacityPerHour, bool running, double gameTime,
            VisitorTuning tuning, Func<long> nextId, bool closedForHours = false)
        {
            if (!_lifts.TryGetValue(liftId, out var l))
            {
                _lifts[liftId] = l = new Lift();
            }

            l.Queue = queue;
            l.Wait = running ? Estimate(queue, capacityPerHour) : closedForHours ? Closed : Stopped;
            if (!IsNumber(l.Wait) || l.Wait < tuning.LongQueueMinutes)
            {
                l.SpellStart = double.NaN;
            }

            if (!IsNumber(l.Wait))
            {
                return null;
            }

            l.PeakToday = math.max(l.PeakToday, l.Wait);
            if (l.Wait < tuning.QueueRearmMinutes)
            {
                l.Warned = false;
            }

            if (l.Wait < tuning.LongQueueMinutes)
            {
                return null;
            }

            if (double.IsNaN(l.SpellStart))
            {
                l.SpellStart = gameTime;
            }

            if (l.Warned || gameTime - l.SpellStart < tuning.LongQueueHoldHours * 3600.0)
            {
                return null;
            }

            l.Warned = true;
            return new Notification(nextId(), NotificationSeverity.Warning, WarningTitle(name, l.Wait), WarningMessage(name, l.Wait), gameTime, location);
        }

        /// <summary>A rider boarded after waiting <paramref name="waitedSeconds"/> motion seconds.</summary>
        public void RecordBoarding(double waitedSeconds)
        {
            TodayWaitSeconds += math.max(0.0, waitedSeconds);
            TodayBoardings++;
        }

        /// <summary>The lifts open: every peak resets to 0.</summary>
        public void OpenLifts()
        {
            foreach (var l in _lifts.Values)
            {
                l.PeakToday = 0;
            }
        }

        /// <summary>The skiing day ends (21:00 night sweep): today's waits become the previous complete day.</summary>
        public void CloseDay()
        {
            YesterdayWaitSeconds = TodayWaitSeconds;
            YesterdayBoardings = TodayBoardings;
            HasYesterday = true;
            TodayWaitSeconds = 0.0;
            TodayBoardings = 0;
        }

        /// <summary>Drops lifts that no longer exist.</summary>
        internal void Keep(Func<int, bool> exists)
        {
            List<int> gone = null;
            foreach (var id in _lifts.Keys)
            {
                if (!exists(id))
                {
                    (gone ??= new List<int>()).Add(id);
                }
            }

            if (gone != null)
            {
                foreach (var id in gone)
                {
                    _lifts.Remove(id);
                }
            }
        }

        internal void Restore(int liftId, Lift lift) => _lifts[liftId] = lift;

        internal void Clear()
        {
            _lifts.Clear();
            TodayWaitSeconds = YesterdayWaitSeconds = 0.0;
            TodayBoardings = YesterdayBoardings = 0;
            HasYesterday = false;
        }
    }
}
