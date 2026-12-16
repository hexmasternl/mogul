using Mogul.Simulation.Statistics;
using Mogul.Simulation.Time;

namespace Mogul.Simulation.Session
{
    /// <summary>
    /// The resort's statistics history (game-play-statistics-panel): one entry per game day, closed at the nightly
    /// update after the reputation update, and the recording hooks into the visitor simulation and lift operation.
    /// </summary>
    public sealed partial class GameSession
    {
        private ResortStatistics _statistics;

        /// <summary>Daily, weekly and per-season figures of visitors, satisfaction, lifts and slopes.</summary>
        public ResortStatistics Statistics => _statistics ??= new ResortStatistics(Calendar.LocalDateTime.Date) { Exists = StatPlaceExists };

        /// <summary>Whether a lift or slope still stands (removed ones drop out of the tables and the season totals).</summary>
        public bool StatPlaceExists(StatPlace place) => place.Kind == StatPlaceKind.Lift
            ? Lifts.TypeIdOf(place.Id) != null
            : SlopeNetwork.FindSlope(place.Id) != null;

        /// <summary>
        /// The nightly work (design §2): closes one day entry per night crossed, with the reputation and resort value
        /// after that night's update. Runs after <c>ResortValue.Step</c>.
        /// </summary>
        private void StepStatistics(long before, long now)
        {
            var nights = GameCalendar.DayIndexAt(now) - GameCalendar.DayIndexAt(before);
            if (nights <= 0)
            {
                return;
            }

            var first = GameCalendar.LocalDateTimeAt(before).Date;
            var value = ResortValue.Result.Value;
            var reputation = ResortValue.Reputation.Value;
            for (var i = 0; i < nights; i++)
            {
                Statistics.OnNight(first.AddDays(i), reputation, value);
            }
        }

        /// <summary>
        /// Records the arrivals of a group that just arrived (design §1): a stay guest or day visitor per member, by
        /// skill level. Wired to <c>Visitors.GroupArrived</c>.
        /// </summary>
        public void RecordArrivals(Mogul.Simulation.Visitors.VisitorGroup group)
        {
            if (group == null)
            {
                return;
            }

            var stay = group.Kind == Mogul.Simulation.Visitors.VisitorKind.StayGuest;
            foreach (var id in group.Members)
            {
                var v = Visitors.Registry.Find(id);
                Statistics.RecordArrival(stay, v != null ? (int)v.Skill : -1);
            }
        }

        /// <summary>
        /// The per-step sampling after the visitors moved (design §1, §4): on every game minute crossed, the visitors
        /// present for today's peak. Counters only; allocates nothing.
        /// </summary>
        private void SampleStatistics(long before, long now)
        {
            var minutes = (int)(FloorDiv(now, 60) - FloorDiv(before, 60));
            if (minutes <= 0)
            {
                return;
            }

            Statistics.SamplePresent(Visitors.Registry.CountPresent());
            if (!LiftsOpenAt(now))
            {
                return;
            }

            var lifts = Visitors.LiftIds;
            for (var i = 0; i < lifts.Count; i++)
            {
                var id = lifts[i];
                var carrying = Mogul.Simulation.Visitors.LiftQueueStats.IsNumber(Visitors.QueueStats.WaitOf(id));
                Statistics.CountLiftMinutes(id, minutes, carrying);
            }
        }

        /// <summary>
        /// Whether the lifts are open (design §4): the resort open to the public, a season day (November to April) and
        /// within the lift hours (opening to closing, 08:30 to 17:30; emptying after closing is not operating time).
        /// </summary>
        private bool LiftsOpenAt(long now)
        {
            if (!Visitors.OpenToPublic)
            {
                return false;
            }

            var hour = Mogul.Simulation.Visitors.VisitorSystem.HourOf(now);
            return hour >= VisitorTuning.LiftHours.OpenHour && hour < VisitorTuning.LiftHours.CloseHour
                && Mogul.Simulation.Visitors.VisitorSystem.IsSeasonDay(Mogul.Simulation.Visitors.VisitorSystem.DayOf(now));
        }

        /// <summary>
        /// A lift broke down or closed for safety (design §3): every visitor queueing at it or riding it complains.
        /// </summary>
        public void OnLiftStopped(int liftId) =>
            Statistics.Complain(ComplaintKind.LiftStopped, StatPlace.Lift(liftId), Visitors.PeopleAtLift(liftId));

        private static long FloorDiv(long a, long b) => a >= 0 ? a / b : -((-a + b - 1) / b);
    }
}
