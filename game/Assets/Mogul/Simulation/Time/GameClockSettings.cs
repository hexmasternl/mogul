using System;

namespace Mogul.Simulation.Time
{
    /// <summary>
    /// The tunable constants of the game calendar and the sun model (game-hud-time-of-day design §1, §3, §5), kept in
    /// one place so playtesting can change them.
    /// </summary>
    public static class GameClockSettings
    {
        /// <summary>The calendar's zero: 1 November 2026, 00:00 standard time.</summary>
        public static readonly DateTime Epoch = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Unspecified);

        /// <summary>Game seconds per simulation second during the game day (one game minute per real second).</summary>
        public const int DayRate = 60;

        /// <summary>Real seconds (at speed 1) a standard-time night of 21:00 → 08:00 takes to fast-forward.</summary>
        public const int NightRealSeconds = 10;

        /// <summary>Local hour the game day starts (the night fast-forward ends).</summary>
        public const int DayStartHour = 8;

        /// <summary>Local hour the game day ends (the night fast-forward starts).</summary>
        public const int DayEndHour = 21;

        /// <summary>A new game starts at 08:00 on the epoch day.</summary>
        public const long NewGameSeconds = DayStartHour * 3600L;

        /// <summary>Length of a standard-time night (s).</summary>
        public const long NightSeconds = (24 - DayEndHour + DayStartHour) * 3600L;

        /// <summary>Game seconds per simulation second during the night: the night passes in <see cref="NightRealSeconds"/>.</summary>
        public const int NightRate = (int)(NightSeconds / NightRealSeconds);

        /// <summary>Reference latitude (degrees north, seasons.md §3).</summary>
        public const double Latitude = 46.0;

        /// <summary>Clock time minus local mean solar time in standard time (min); summer time adds 60.</summary>
        public const int ClockOffsetMinutes = 30;
    }
}
