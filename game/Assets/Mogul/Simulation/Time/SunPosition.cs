using System;

namespace Mogul.Simulation.Time
{
    /// <summary>The sun's place in the sky: elevation above the horizon and azimuth clockwise from north (degrees).</summary>
    public readonly struct SunAngles
    {
        public SunAngles(double elevationDeg, double azimuthDeg)
        {
            ElevationDeg = elevationDeg;
            AzimuthDeg = azimuthDeg;
        }

        public double ElevationDeg { get; }
        public double AzimuthDeg { get; }
    }

    /// <summary>
    /// The NOAA general solar position approximation (game-hud-time-of-day design §5, seasons.md §3). The game clock
    /// is local mean solar time plus <see cref="GameClockSettings.ClockOffsetMinutes"/> (plus 60 more in summer time),
    /// so the longitude folds into the offset and only the latitude is needed. Pure and deterministic.
    /// </summary>
    public static class SunPosition
    {
        private const double Deg = Math.PI / 180.0;

        /// <summary>
        /// Sun angles on day <paramref name="dayOfYear"/> (1 = 1 January) of <paramref name="year"/> at
        /// <paramref name="clockMinutes"/> past local midnight, for a clock <paramref name="clockOffsetMinutes"/> ahead
        /// of local mean solar time, at <paramref name="latitudeDeg"/>.
        /// </summary>
        public static SunAngles Compute(int year, int dayOfYear, double clockMinutes, int clockOffsetMinutes, double latitudeDeg)
        {
            var solarMinutes = clockMinutes - clockOffsetMinutes;
            var daysInYear = DateTime.IsLeapYear(year) ? 366.0 : 365.0;
            var gamma = 2.0 * Math.PI / daysInYear * (dayOfYear - 1 + (solarMinutes / 60.0 - 12.0) / 24.0);

            var eqTime = EquationOfTime(gamma);
            var decl = Declination(gamma);

            var trueSolar = solarMinutes + eqTime;
            var hourAngle = (trueSolar / 4.0 - 180.0) * Deg;
            var lat = latitudeDeg * Deg;

            var cosZenith = Math.Sin(lat) * Math.Sin(decl) + Math.Cos(lat) * Math.Cos(decl) * Math.Cos(hourAngle);
            cosZenith = Math.Max(-1.0, Math.Min(1.0, cosZenith));
            var elevation = 90.0 - Math.Acos(cosZenith) / Deg;

            var azimuth = Math.Atan2(Math.Sin(hourAngle), Math.Cos(hourAngle) * Math.Sin(lat) - Math.Tan(decl) * Math.Cos(lat)) / Deg + 180.0;
            azimuth %= 360.0;
            if (azimuth < 0)
            {
                azimuth += 360.0;
            }

            return new SunAngles(elevation, azimuth);
        }

        /// <summary>Sun angles at the game's latitude and clock convention for a local wall-clock moment.</summary>
        public static SunAngles At(DateTime local, bool summerTime) =>
            Compute(local.Year, local.DayOfYear, local.TimeOfDay.TotalMinutes, Offset(summerTime), GameClockSettings.Latitude);

        /// <summary>Sun angles at a (fractional) game time, e.g. one interpolated between simulation steps.</summary>
        public static SunAngles At(double gameSeconds) =>
            At(GameCalendar.LocalDateTimeAt(gameSeconds), GameCalendar.IsSummerTimeAt((long)Math.Floor(gameSeconds)));

        /// <summary>The clock offset from local mean solar time (min): +30, or +90 in summer time.</summary>
        public static int Offset(bool summerTime) => GameClockSettings.ClockOffsetMinutes + (summerTime ? 60 : 0);

        /// <summary>Equation of time (min) for fractional year <paramref name="gamma"/> (rad).</summary>
        public static double EquationOfTime(double gamma) =>
            229.18 * (0.000075 + 0.001868 * Math.Cos(gamma) - 0.032077 * Math.Sin(gamma)
                      - 0.014615 * Math.Cos(2 * gamma) - 0.040849 * Math.Sin(2 * gamma));

        /// <summary>Solar declination (rad) for fractional year <paramref name="gamma"/> (rad).</summary>
        public static double Declination(double gamma) =>
            0.006918 - 0.399912 * Math.Cos(gamma) + 0.070257 * Math.Sin(gamma)
            - 0.006758 * Math.Cos(2 * gamma) + 0.000907 * Math.Sin(2 * gamma)
            - 0.002697 * Math.Cos(3 * gamma) + 0.00148 * Math.Sin(3 * gamma);
    }
}
