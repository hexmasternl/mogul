using System;
using Mogul.Simulation.Time;

namespace Mogul.Simulation.Visitors
{
    /// <summary>
    /// The new-resort boost (game-play-first-season-demand design §2, visitor-arrivals spec): during the first season of
    /// the game (1 November 2026 to 30 April 2027) stay-guest candidates and day visitors are multiplied by a factor that
    /// starts at <see cref="VisitorTuning.NewResortBoostStart"/> (3.0) and falls linearly to 1.0 on 30 April 2027; from the
    /// second season on it is 1.0. A pure function of the game day, so nothing extra is saved. The price check does not
    /// use it.
    /// </summary>
    public static class NewResortDemand
    {
        /// <summary>The local day index (<see cref="VisitorSystem.DayOf"/>) of 30 April 2027, the first season's last day.</summary>
        public static readonly long FirstSeasonLastDay =
            (long)(new DateTime(GameClockSettings.Epoch.Year + 1, 4, 30) - GameClockSettings.Epoch.Date).TotalDays;

        public static float Factor(long gameDay, VisitorTuning tuning = null)
        {
            var start = tuning?.NewResortBoostStart ?? 3f;
            if (gameDay < 0 || gameDay > FirstSeasonLastDay)
            {
                return 1f;
            }

            return start - (start - 1f) * gameDay / FirstSeasonLastDay;
        }
    }
}
