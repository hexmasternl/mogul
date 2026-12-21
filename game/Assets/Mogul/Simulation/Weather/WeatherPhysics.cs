using System;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Weather
{
    /// <summary>
    /// The climate table of docs/weather.md §3 and the rules that turn it into weather (game-play-weather design §3):
    /// mid-month interpolation, altitude lapse, the daily temperature cycle, precipitation type and snow ratio, wind
    /// with height, wind chill and visibility. Pure functions.
    /// </summary>
    public static class WeatherPhysics
    {
        public const float VillageAltitude = 1200f;
        public const float LapsePerMetre = 0.006f;

        /// <summary>The hour of the daily high (14:30).</summary>
        public const float HighHour = 14.5f;

        // Mid-month anchors, as days from 1 November of the season (15 Oct … 15 May). October and May are edges
        // beyond the table so that November and April interpolate smoothly.
        private static readonly int[] AnchorDay = { -17, 14, 44, 75, 106, 134, 165, 195 };
        private static readonly float[] High = { 11f, 7f, 2f, 0f, 2f, 7f, 11f, 15f };
        private static readonly float[] Low = { 1f, -2f, -6f, -9f, -8f, -4f, 0f, 4f };
        private static readonly float[] PrecipDays = { 10f, 11f, 12f, 11f, 10f, 11f, 12f, 12f };
        private static readonly float[] DaysInMonth = { 31f, 30f, 31f, 31f, 28f, 31f, 30f, 31f };
        private static readonly float[] Fresh2400 = { 60f, 90f, 120f, 120f, 110f, 120f, 90f, 60f };

        /// <summary>The table's average daily high and low at the village on a season day (0 = 1 November).</summary>
        public static void Climate(float seasonDay, out float high, out float low, out float precipitationChance, out float fresh2400PerMonth)
        {
            var i = 0;
            while (i < AnchorDay.Length - 2 && seasonDay > AnchorDay[i + 1])
            {
                i++;
            }

            var t = math.saturate((seasonDay - AnchorDay[i]) / (AnchorDay[i + 1] - AnchorDay[i]));
            high = math.lerp(High[i], High[i + 1], t);
            low = math.lerp(Low[i], Low[i + 1], t);
            precipitationChance = math.lerp(PrecipDays[i] / DaysInMonth[i], PrecipDays[i + 1] / DaysInMonth[i + 1], t);
            fresh2400PerMonth = math.lerp(Fresh2400[i], Fresh2400[i + 1], t);
        }

        /// <summary>
        /// The table's climate with a map's preset on top (game-play-map-selection design §5): the offset is added to the
        /// high and the low, the factor scales the fresh-snow figure. The precipitation chance is left as it is, so the
        /// pattern sequence of a seed is the same on every map. A neutral preset gives the table's values.
        /// </summary>
        public static void Climate(float seasonDay, in ClimatePreset preset, out float high, out float low, out float precipitationChance,
            out float fresh2400PerMonth)
        {
            Climate(seasonDay, out high, out low, out precipitationChance, out fresh2400PerMonth);
            if (preset.IsNeutral)
            {
                return;
            }

            high += preset.TemperatureOffset;
            low += preset.TemperatureOffset;
            fresh2400PerMonth *= preset.PrecipitationFactor;
        }

        /// <summary>
        /// A map's climate preset with the game's weather harshness on top (game-play-new-game-setup design §2,
        /// game-difficulty "Weather harshness"): the offsets add and the precipitation factors multiply. The preset itself
        /// for Normal harshness, so a Normal game's weather is bit for bit the map's. (The wind factor is applied to the
        /// wind by <see cref="WeatherService"/>.)
        /// </summary>
        public static ClimatePreset WithHarshness(in ClimatePreset preset, in WeatherHarshness harshness)
        {
            if (harshness.TemperatureOffset == 0f && harshness.PrecipitationFactor == 1f)
            {
                return preset;
            }

            return new ClimatePreset(preset.TemperatureOffset + harshness.TemperatureOffset, preset.PrecipitationFactor * harshness.PrecipitationFactor);
        }

        /// <summary>The table row for a month (11 = November … 4 = April): high, low, precipitation days.</summary>
        public static (float High, float Low, float PrecipitationDays) TableRow(int month)
        {
            var index = month >= 10 ? month - 10 : month + 2;
            return (High[index], Low[index], PrecipDays[index]);
        }

        /// <summary>Temperature at <paramref name="altitude"/> from the village value: 0.6 °C colder per 100 m.</summary>
        public static float Lapse(float villageC, float altitude) => villageC - (altitude - VillageAltitude) * LapsePerMetre;

        /// <summary>
        /// The daily cycle (design §3): a cosine from the low half an hour before sunrise to the high at 14:30 and back,
        /// its amplitude scaled down by cloud cover around the day's mean.
        /// </summary>
        public static float DailyTemperature(float low, float high, float cloudCover, float sunriseHour, float hour)
        {
            var mean = (high + low) * 0.5f;
            var half = (high - low) * 0.5f * AmplitudeFactor(cloudCover);
            var tMin = sunriseHour - 0.5f;
            float shape;
            if (hour >= tMin && hour <= HighHour)
            {
                shape = -math.cos(math.PI * (hour - tMin) / (HighHour - tMin));
            }
            else
            {
                var h = hour < tMin ? hour + 24f : hour;
                shape = math.cos(math.PI * (h - HighHour) / (tMin + 24f - HighHour));
            }

            return mean + half * shape;
        }

        /// <summary>Clear days swing wider than average, overcast days much less (1.2 clear, 0.6 overcast).</summary>
        public static float AmplitudeFactor(float cloudCover) => 1.2f - 0.6f * math.saturate(cloudCover);

        /// <summary>The freezing level from the village temperature and the lapse rate.</summary>
        public static float FreezingLevel(float villageC) => VillageAltitude + villageC / LapsePerMetre;

        /// <summary>Snow line = freezing level − 300 m; rain below it, sleet up to 200 m above it, snow higher.</summary>
        public static PrecipitationType TypeAt(float freezingLevel, float altitude)
        {
            var snowLine = freezingLevel - 300f;
            return altitude < snowLine ? PrecipitationType.Rain
                : altitude <= snowLine + 200f ? PrecipitationType.Sleet
                : PrecipitationType.Snow;
        }

        /// <summary>Centimetres of snow per mm of water: 0.7 at 0 °C to 1.5 at −12 °C and colder.</summary>
        public static float SnowRatio(float airC) => 0.7f + 0.8f * math.saturate(-airC / 12f);

        /// <summary>Precipitation grows with height: × 1.0 at the village to × 1.75 at 2,400 m and above.</summary>
        public static float PrecipitationFactor(float altitude) => 1f + 0.75f * math.saturate((altitude - VillageAltitude) / 1200f);

        /// <summary>Wind grows with height: × 1 at the village, × 1.5 at 2,400 m, × 2 at 2,800 m and above.</summary>
        public static float WindFactor(float altitude) =>
            altitude <= 2400f ? 1f + 0.5f * math.saturate((altitude - VillageAltitude) / 1200f) : 1.5f + 0.5f * math.saturate((altitude - 2400f) / 400f);

        /// <summary>Feels-like temperature (standard wind-chill formula, applied at ≤ 10 °C and wind above 4.8 km/h).</summary>
        public static float WindChill(float airC, float windKmh)
        {
            if (airC > 10f || windKmh <= 4.8f)
            {
                return airC;
            }

            var v = math.pow(windKmh, 0.16f);
            return 13.12f + 0.6215f * airC - 11.37f * v + 0.3965f * airC * v;
        }

        public static VisibilityCategory Category(float metres) =>
            metres >= 4000f ? VisibilityCategory.Good
            : metres >= 1000f ? VisibilityCategory.Moderate
            : metres >= 200f ? VisibilityCategory.Poor
            : VisibilityCategory.Whiteout;

        /// <summary>Visibility (m): the worst of clear air, falling snow by intensity, rain and being inside the cloud.</summary>
        public static float Visibility(PrecipitationType type, float mmPerHour, float altitude, float cloudCover, float cloudBase)
        {
            var v = 20000f;
            if (type == PrecipitationType.Rain)
            {
                v = 3000f;
            }
            else if (type != PrecipitationType.None)
            {
                v = mmPerHour < 1f ? 2000f : mmPerHour < 2.5f ? 600f : 150f;
            }

            if (altitude >= cloudBase && cloudCover >= 0.7f)
            {
                v = math.min(v, 100f);
            }

            return v;
        }

        /// <summary>The season (year of its November) and the day in it (0 = 1 November) of a local date.</summary>
        public static (int SeasonYear, int Day) SeasonDay(DateTime local)
        {
            var year = local.Month >= 7 ? local.Year : local.Year - 1;
            return (year, (local.Date - new DateTime(year, 11, 1)).Days);
        }
    }
}
