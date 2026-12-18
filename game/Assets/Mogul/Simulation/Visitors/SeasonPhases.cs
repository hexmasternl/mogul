using System;

namespace Mogul.Simulation.Visitors
{
    /// <summary>The phases of the ski season (seasons.md §6); <see cref="Off"/> from 1 May to 31 October.</summary>
    public enum SeasonPhase
    {
        Off = 0,
        Early = 1,
        Christmas = 2,
        January = 3,
        FebruaryHolidays = 4,
        Spring = 5,
        Easter = 6,
        Closing = 7,
    }

    /// <summary>
    /// The one place that knows the season phase dates (game-play-lift-pass-types-periods design §2), shared by
    /// <see cref="SeasonDemand"/> (phase → demand) and <see cref="Economy.PricePeriods"/> (phase → price period):
    /// early season 1 November–19 December, Christmas and New Year 20 December–6 January, January 7–31 January, February
    /// holidays 1 February–10 March, Easter Sunday −9 to +8 days, closing 17–30 April, spring every other season date.
    /// </summary>
    public static class SeasonPhases
    {
        public static SeasonPhase Of(DateTime date)
        {
            var d = date.Date;
            if (d.Month >= 5 && d.Month <= 10)
            {
                return SeasonPhase.Off;
            }

            if (d.Month == 11 || (d.Month == 12 && d.Day < 20))
            {
                return SeasonPhase.Early;
            }

            if ((d.Month == 12 && d.Day >= 20) || (d.Month == 1 && d.Day <= 6))
            {
                return SeasonPhase.Christmas;
            }

            if (d.Month == 1)
            {
                return SeasonPhase.January;
            }

            if (d.Month == 2 || (d.Month == 3 && d.Day <= 10))
            {
                return SeasonPhase.FebruaryHolidays;
            }

            var easter = SeasonDemand.EasterSunday(d.Year);
            if (d >= easter.AddDays(-9) && d <= easter.AddDays(8))
            {
                return SeasonPhase.Easter; // wins over the closing weeks of April
            }

            if (d.Month == 4 && d.Day >= 17)
            {
                return SeasonPhase.Closing;
            }

            return SeasonPhase.Spring;
        }
    }
}
