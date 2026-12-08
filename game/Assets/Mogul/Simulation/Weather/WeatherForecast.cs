using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Weather
{
    public enum ForecastConfidence
    {
        High,
        Medium,
        Low,
    }

    /// <summary>One half day of the forecast: morning 08:00–13:00 or afternoon 13:00–21:00.</summary>
    public readonly struct ForecastHalf
    {
        public ForecastHalf(SkyCondition sky, float villageMinC, float villageMaxC, float summitMinC, float summitMaxC, float windKmh, float freshSnowTopCm)
        {
            Sky = sky;
            VillageMinC = villageMinC;
            VillageMaxC = villageMaxC;
            SummitMinC = summitMinC;
            SummitMaxC = summitMaxC;
            WindKmh = windKmh;
            FreshSnowTopCm = freshSnowTopCm;
        }

        public SkyCondition Sky { get; }
        public float VillageMinC { get; }
        public float VillageMaxC { get; }
        public float SummitMinC { get; }
        public float SummitMaxC { get; }

        /// <summary>Mean wind at mid-mountain, km/h.</summary>
        public float WindKmh { get; }
        public float FreshSnowTopCm { get; }
    }

    public readonly struct ForecastDay
    {
        public ForecastDay(DateTime date, ForecastConfidence confidence, ForecastHalf morning, ForecastHalf afternoon)
        {
            Date = date;
            Confidence = confidence;
            Morning = morning;
            Afternoon = afternoon;
        }

        public DateTime Date { get; }
        public ForecastConfidence Confidence { get; }
        public ForecastHalf Morning { get; }
        public ForecastHalf Afternoon { get; }
    }

    /// <summary>
    /// The 3-day forecast (design §6): issued at 08:00 for the next three days by half day, from the true weather plus
    /// seeded error from (weather seed, issue date, target date) that grows with lead time. A function of the seed and
    /// the issue date, so it is never saved and reading it never changes the weather.
    /// </summary>
    public sealed class WeatherForecast
    {
        public const int Days = 3;
        public const int IssueHour = 8;

        private WeatherForecast(DateTime issueDate, ForecastDay[] days)
        {
            IssueDate = issueDate;
            DaysAhead = days;
        }

        public DateTime IssueDate { get; }

        /// <summary>Tomorrow and the two days after.</summary>
        public ForecastDay[] DaysAhead { get; }

        /// <summary>The issue date of the forecast valid at <paramref name="local"/>: today from 08:00, else yesterday.</summary>
        public static DateTime IssueDateAt(DateTime local) => local.Hour >= IssueHour ? local.Date : local.Date.AddDays(-1);

        public static WeatherForecast Issue(WeatherService weather, DateTime issueDate, in WeatherHeights heights)
        {
            var days = new ForecastDay[Days];
            for (var lead = 1; lead <= Days; lead++)
            {
                var target = issueDate.Date.AddDays(lead);
                var seed = WeatherService.Mix(weather.Seed ^ (ulong)issueDate.Date.Ticks ^ ((ulong)target.Ticks * 31UL));
                var tempError = (WeatherService.Hash01(seed, lead, 1) - 0.5f) * 2f * lead;
                var snowFactor = 1f + (WeatherService.Hash01(seed, lead, 2) - 0.5f) * 0.4f * lead;
                var shift = WeatherService.Hash01(seed, lead, 3) < 0.2f * (lead - 1)
                    ? (WeatherService.Hash01(seed, lead, 4) < 0.5f ? -12 : 12)
                    : 0;
                days[lead - 1] = new ForecastDay(target, (ForecastConfidence)(lead - 1),
                    Half(weather, target.AddHours(8 + shift), 5, heights, tempError, snowFactor),
                    Half(weather, target.AddHours(13 + shift), 8, heights, tempError, snowFactor));
            }

            return new WeatherForecast(issueDate.Date, days);
        }

        /// <summary>What actually happened over <paramref name="hours"/> hours from <paramref name="start"/> (no forecast error).</summary>
        public static ForecastHalf Observed(WeatherService weather, DateTime start, int hours, in WeatherHeights heights) =>
            Half(weather, start, hours, heights, 0f, 1f);

        private static ForecastHalf Half(WeatherService weather, DateTime start, int hours, in WeatherHeights heights, float tempError, float snowFactor)
        {
            float vMin = float.MaxValue, vMax = float.MinValue, sMin = float.MaxValue, sMax = float.MinValue, wind = 0f, snow = 0f, cloud = 0f, rain = 0f, snowWater = 0f;
            for (var h = 0; h < hours; h++)
            {
                var at = start.AddHours(h);
                var village = weather.At(at, heights.Village);
                var summit = weather.At(at, heights.Summit);
                vMin = math.min(vMin, village.AirC);
                vMax = math.max(vMax, village.AirC);
                sMin = math.min(sMin, summit.AirC);
                sMax = math.max(sMax, summit.AirC);
                wind += weather.At(at, heights.Mid).WindKmh;
                snow += weather.At(at, heights.Top).SnowCm;
                cloud += village.CloudCover;
                if (village.Type == PrecipitationType.Rain)
                {
                    rain += village.PrecipitationMm;
                }
                else
                {
                    snowWater += village.PrecipitationMm;
                }
            }

            cloud /= hours;
            var sky = snowWater >= 0.5f && snowWater >= rain ? SkyCondition.Snow
                : rain >= 0.5f ? SkyCondition.Rain
                : cloud < 0.3f ? SkyCondition.Sun
                : cloud <= 0.7f ? SkyCondition.PartlyCloudy
                : SkyCondition.Cloudy;
            return new ForecastHalf(sky, vMin + tempError, vMax + tempError, sMin + tempError, sMax + tempError, wind / hours, snow * math.max(0f, snowFactor));
        }
    }
}
