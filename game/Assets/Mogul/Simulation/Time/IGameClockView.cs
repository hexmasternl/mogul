using System;

namespace Mogul.Simulation.Time
{
    /// <summary>
    /// Read-only view of the game calendar for presentation and UI (game-hud-time-of-day design §2, §7). All values
    /// are local wall-clock values (summer time applied).
    /// </summary>
    public interface IGameClockView
    {
        /// <summary>Whole game seconds since 1 November 2026, 00:00 standard time.</summary>
        long GameSeconds { get; }

        DateTime LocalDateTime { get; }
        int Year { get; }
        int Month { get; }
        int Day { get; }
        int Hour { get; }
        int Minute { get; }
        DayOfWeek Weekday { get; }

        /// <summary>Day of the year, 1 = 1 January.</summary>
        int DayOfYear { get; }

        bool IsSummerTime { get; }

        /// <summary>True from 21:00 to 08:00, while the night fast-forward runs.</summary>
        bool IsNight { get; }

        /// <summary>Whether the sun's centre is above −0.833° (between sunrise and sunset) now.</summary>
        bool IsSunUp { get; }

        /// <summary>Today's sunrise, minutes past local midnight.</summary>
        double SunriseMinutes { get; }

        /// <summary>Today's sunset, minutes past local midnight.</summary>
        double SunsetMinutes { get; }
    }
}
