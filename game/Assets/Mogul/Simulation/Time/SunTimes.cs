using System;

namespace Mogul.Simulation.Time
{
    /// <summary>
    /// A day's sun times on the game clock, in minutes past local midnight (game-hud-time-of-day design §5,
    /// seasons.md §3): civil dawn and dusk at −6°, sunrise and sunset at −0.833° (the sun's centre, with refraction),
    /// found by bisection either side of solar noon.
    /// </summary>
    public readonly struct SunTimes
    {
        public const double SunriseElevation = -0.833;
        public const double CivilTwilightElevation = -6.0;

        private const int BisectionSteps = 40;

        public SunTimes(double civilDawn, double sunrise, double solarNoon, double sunset, double civilDusk, double noonElevation)
        {
            CivilDawn = civilDawn;
            Sunrise = sunrise;
            SolarNoon = solarNoon;
            Sunset = sunset;
            CivilDusk = civilDusk;
            NoonElevationDeg = noonElevation;
        }

        public double CivilDawn { get; }
        public double Sunrise { get; }
        public double SolarNoon { get; }
        public double Sunset { get; }
        public double CivilDusk { get; }
        public double NoonElevationDeg { get; }

        /// <summary>Daylight from sunrise to sunset (min).</summary>
        public double DayLength => Sunset - Sunrise;

        /// <summary>The sun times on a local date, at the game's latitude and clock convention (summer time as on that date).</summary>
        public static SunTimes For(int year, int month, int day) =>
            For(year, month, day, GameClockSettings.Latitude, SunPosition.Offset(GameCalendar.IsSummerTimeOn(year, month, day)));

        public static SunTimes For(int year, int month, int day, double latitudeDeg, int clockOffsetMinutes)
        {
            var dayOfYear = new DateTime(year, month, day).DayOfYear;
            double Elevation(double minutes) => SunPosition.Compute(year, dayOfYear, minutes, clockOffsetMinutes, latitudeDeg).ElevationDeg;

            var noon = SolarNoonMinutes(year, dayOfYear, clockOffsetMinutes);
            var noonElevation = Elevation(noon);
            return new SunTimes(
                Crossing(Elevation, 0, noon, CivilTwilightElevation, rising: true),
                Crossing(Elevation, 0, noon, SunriseElevation, rising: true),
                noon,
                Crossing(Elevation, noon, 24 * 60, SunriseElevation, rising: false),
                Crossing(Elevation, noon, 24 * 60, CivilTwilightElevation, rising: false),
                noonElevation);
        }

        /// <summary>Clock minute of solar noon (true solar time 12:00), refined once for the equation of time's drift.</summary>
        private static double SolarNoonMinutes(int year, int dayOfYear, int clockOffsetMinutes)
        {
            var daysInYear = DateTime.IsLeapYear(year) ? 366.0 : 365.0;
            var noon = 720.0 + clockOffsetMinutes;
            for (var i = 0; i < 2; i++)
            {
                var gamma = 2.0 * Math.PI / daysInYear * (dayOfYear - 1 + ((noon - clockOffsetMinutes) / 60.0 - 12.0) / 24.0);
                noon = 720.0 + clockOffsetMinutes - SunPosition.EquationOfTime(gamma);
            }

            return noon;
        }

        /// <summary>
        /// The minute in [<paramref name="from"/>, <paramref name="to"/>] where the elevation crosses
        /// <paramref name="target"/>; the nearer end when it never does (polar day or night).
        /// </summary>
        private static double Crossing(Func<double, double> elevation, double from, double to, double target, bool rising)
        {
            double lo = from, hi = to;
            var below = rising ? elevation(lo) : elevation(hi);
            var above = rising ? elevation(hi) : elevation(lo);
            if (below >= target)
            {
                return rising ? lo : hi;
            }

            if (above < target)
            {
                return rising ? hi : lo;
            }

            for (var i = 0; i < BisectionSteps; i++)
            {
                var mid = 0.5 * (lo + hi);
                var isAbove = elevation(mid) >= target;
                if (isAbove == rising)
                {
                    hi = mid;
                }
                else
                {
                    lo = mid;
                }
            }

            return 0.5 * (lo + hi);
        }
    }
}
