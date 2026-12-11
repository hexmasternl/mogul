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
        public ResortStatistics Statistics => _statistics ??= new ResortStatistics(Calendar.LocalDateTime.Date);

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
    }
}
