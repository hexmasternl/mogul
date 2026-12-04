using System;

namespace Mogul.Simulation.Time
{
    public sealed partial class GameCalendar : IGameClockView
    {
        [Saving.NotSaved("A cache of today's sun times, recomputed from the date.")]
        private DateTime _sunDate = DateTime.MinValue;

        [Saving.NotSaved("A cache of today's sun times, recomputed from the date.")]
        private SunTimes _sunTimes;

        /// <summary>Today's sun times (cached per local date).</summary>
        public SunTimes Sun
        {
            get
            {
                var date = LocalDateTime.Date;
                if (date != _sunDate)
                {
                    _sunTimes = SunTimes.For(date.Year, date.Month, date.Day);
                    _sunDate = date;
                }

                return _sunTimes;
            }
        }

        /// <summary>The sun's elevation and azimuth now.</summary>
        public SunAngles SunAngles => SunPosition.At(LocalDateTime, IsSummerTime);

        public bool IsSunUp => SunAngles.ElevationDeg > SunTimes.SunriseElevation;

        public double SunriseMinutes => Sun.Sunrise;

        public double SunsetMinutes => Sun.Sunset;
    }
}
