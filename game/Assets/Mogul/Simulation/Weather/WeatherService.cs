using System;
using Mogul.Simulation.Terrain;
using Unity.Mathematics;

namespace Mogul.Simulation.Weather
{
    /// <summary>
    /// The weather as a pure function of the weather seed, date, hour and altitude (game-play-weather design §1–§3):
    /// weather seed → season seed → day seed; each season's pattern sequence is walked once from 1 November and cached,
    /// hourly variation is a hash of the day seed and hour, so any hour can be asked in any order and asking never
    /// changes anything.
    /// </summary>
    public sealed class WeatherService
    {
        /// <summary>The seed of saves from before the weather service ("weat").</summary>
        public const ulong LegacySeed = 0x77656174UL;

        /// <summary>Days in a season's sequence (1 November to the end of May and a little more).</summary>
        public const int SeasonDays = 220;

        private Season _season;
        private Season _previous;

        public WeatherService(ulong seed) : this(seed, ClimatePreset.Neutral)
        {
        }

        /// <summary>A map's weather: the table with the map's climate preset on top (game-play-map-selection design §5).</summary>
        public WeatherService(ulong seed, ClimatePreset climate) : this(seed, climate, WeatherHarshness.Normal)
        {
        }

        /// <summary>
        /// A map's weather with the game's weather harshness on top (game-play-new-game-setup design §2): the harshness's
        /// temperature offset and precipitation factor stack on the climate preset, its wind factor scales every wind.
        /// Normal harshness gives exactly the map's weather.
        /// </summary>
        public WeatherService(ulong seed, ClimatePreset climate, WeatherHarshness harshness)
        {
            Seed = seed;
            Climate = climate;
            Harshness = harshness;
            _effective = WeatherPhysics.WithHarshness(climate, harshness);
        }

        private readonly ClimatePreset _effective;

        /// <summary>The game's weather harshness; Normal changes nothing.</summary>
        public WeatherHarshness Harshness { get; }

        public ulong Seed { get; }

        /// <summary>The map's climate preset; neutral on the base map, which gives the table's weather.</summary>
        public ClimatePreset Climate { get; }

        /// <summary>A random seed for a new game.</summary>
        public static ulong NewSeed()
        {
            var bytes = Guid.NewGuid().ToByteArray();
            return BitConverter.ToUInt64(bytes, 0) ^ BitConverter.ToUInt64(bytes, 8);
        }

        /// <summary>The weather at the local hour of <paramref name="local"/> (minutes ignored) and <paramref name="altitude"/>.</summary>
        public WeatherSample At(DateTime local, float altitude)
        {
            var (year, day) = WeatherPhysics.SeasonDay(local);
            return At(year, day, local.Hour, altitude);
        }

        /// <summary>The pattern of a local date's day.</summary>
        public WeatherPattern PatternOn(DateTime local)
        {
            var (year, day) = WeatherPhysics.SeasonDay(local);
            return DayOf(year, day).Pattern;
        }

        public WeatherSample At(int seasonYear, int day, int hour, float altitude)
        {
            var d = DayOf(seasonYear, day);
            var r1 = Hash01(d.Seed, hour, 1);
            var r2 = Hash01(d.Seed, hour, 2);
            var r3 = Hash01(d.Seed, hour, 3);
            var frac = hour / 23f;

            float cloud, cloudBase, wind;
            switch (d.Pattern)
            {
                case WeatherPattern.FrontApproaching:
                    cloud = math.lerp(0.3f, 0.95f, frac);
                    cloudBase = math.lerp(3200f, 2000f, frac);
                    wind = math.lerp(8f, 24f, frac);
                    break;
                case WeatherPattern.FrontalSnow:
                    cloud = 0.95f;
                    cloudBase = 1500f + 400f * d.Noise;
                    wind = 22f;
                    break;
                case WeatherPattern.ShowersAfterFront:
                    cloud = 0.5f + 0.3f * d.Noise + (r1 - 0.5f) * 0.3f;
                    cloudBase = 1900f + 400f * d.Noise;
                    wind = 15f;
                    break;
                default:
                    cloud = 0.05f + 0.2f * d.Noise + (r1 - 0.5f) * 0.1f;
                    cloudBase = 3500f;
                    wind = 8f;
                    break;
            }

            var mm = HourWater(d, hour, r2);
            if (mm > 0f)
            {
                cloud = math.max(cloud, 0.85f);
            }

            cloud = math.saturate(cloud);
            var village = WeatherPhysics.DailyTemperature(d.Low, d.High, cloud, d.SunriseHour, hour) + (r3 - 0.5f) * 0.6f;
            var air = WeatherPhysics.Lapse(village, altitude);
            var precipitation = mm * WeatherPhysics.PrecipitationFactor(altitude);
            var type = precipitation > 0f ? WeatherPhysics.TypeAt(WeatherPhysics.FreezingLevel(village), altitude) : PrecipitationType.None;
            var snow = type == PrecipitationType.Snow ? precipitation * WeatherPhysics.SnowRatio(air)
                : type == PrecipitationType.Sleet ? precipitation * WeatherPhysics.SnowRatio(air) * 0.5f
                : 0f;
            var windHere = wind * d.WindScale * (0.85f + 0.3f * r1) * WeatherPhysics.WindFactor(altitude);
            if (Harshness.WindFactor != 1f)
            {
                windHere *= Harshness.WindFactor; // the game's weather harshness (game-play-new-game-setup design §2)
            }

            var gust = windHere * (1.3f + 0.5f * r2);
            var direction = math.fmod(d.WindDirection + (r3 - 0.5f) * 40f + 360f, 360f);
            var visibility = WeatherPhysics.Visibility(type, precipitation, altitude, cloud, cloudBase);
            return new WeatherSample(d.Pattern, air, WeatherPhysics.WindChill(air, windHere), windHere, gust, direction, cloud, cloudBase,
                precipitation, type, snow, visibility);
        }

        /// <summary>Village water this hour (mm): frontal snow all day, an approaching front in the evening, showers in a few hours.</summary>
        private static float HourWater(in DayWeather d, int hour, float r)
        {
            if (d.WaterMm <= 0f)
            {
                return 0f;
            }

            return d.Pattern switch
            {
                WeatherPattern.FrontalSnow => d.WaterMm * (0.3f + 1.4f * r) / 24f,
                WeatherPattern.FrontApproaching => hour >= 15 ? d.WaterMm * (0.3f + 1.4f * r) / 9f : 0f,
                WeatherPattern.ShowersAfterFront => IsShowerHour(d.Seed, hour) ? d.WaterMm * (0.3f + 1.4f * r) / ShowerHours(d.Seed) : 0f,
                _ => 0f,
            };
        }

        private static bool IsShowerHour(ulong seed, int hour) => Hash01(seed, hour, 4) < 0.3f || (hour == 13 && ShowerCount(seed) == 0);

        private static int ShowerCount(ulong seed)
        {
            var n = 0;
            for (var h = 0; h < 24; h++)
            {
                n += Hash01(seed, h, 4) < 0.3f ? 1 : 0;
            }

            return n;
        }

        private static float ShowerHours(ulong seed) => math.max(1, ShowerCount(seed));

        private DayWeather DayOf(int seasonYear, int day)
        {
            if (_season == null || _season.Year != seasonYear)
            {
                if (_previous != null && _previous.Year == seasonYear)
                {
                    (_season, _previous) = (_previous, _season);
                }
                else
                {
                    _previous = _season;
                    _season = new Season(seasonYear, Mix(Seed ^ (ulong)seasonYear * 0x9E3779B97F4A7C15UL), _effective);
                }
            }

            return _season.Day(math.clamp(day, 0, SeasonDays - 1));
        }

        /// <summary>One season: its pattern sequence and the days computed so far.</summary>
        private sealed class Season
        {
            private readonly WeatherPattern[] _patterns = new WeatherPattern[SeasonDays];
            private readonly DayWeather[] _days = new DayWeather[SeasonDays];
            private readonly bool[] _done = new bool[SeasonDays];

            private readonly ClimatePreset _climate;

            public Season(int year, ulong seed, ClimatePreset climate)
            {
                Year = year;
                SeasonSeed = seed;
                _climate = climate;
                var rng = new SplitMix(seed);
                var pattern = WeatherPattern.HighPressure;
                var i = 0;
                while (i < SeasonDays)
                {
                    var length = pattern switch
                    {
                        WeatherPattern.HighPressure => 2 + (int)(rng.Next01() * 6f),
                        WeatherPattern.FrontApproaching => 1,
                        _ => 1 + (int)(rng.Next01() * 2f),
                    };
                    for (var k = 0; k < length && i < SeasonDays; k++, i++)
                    {
                        _patterns[i] = pattern;
                    }

                    pattern = Next(pattern, i, ref rng);
                }
            }

            public int Year { get; }

            public ulong SeasonSeed { get; }

            public WeatherPattern PatternAt(int day) => _patterns[day];

            /// <summary>
            /// The month-weighted transitions: high pressure → front approaching → frontal snow → showers; after the
            /// showers either high pressure returns or, more often in the snowy months, the next front arrives.
            /// </summary>
            private static WeatherPattern Next(WeatherPattern current, int day, ref SplitMix rng)
            {
                switch (current)
                {
                    case WeatherPattern.HighPressure:
                        return WeatherPattern.FrontApproaching;
                    case WeatherPattern.FrontApproaching:
                        return WeatherPattern.FrontalSnow;
                    case WeatherPattern.FrontalSnow:
                        return WeatherPattern.ShowersAfterFront;
                    default:
                        WeatherPhysics.Climate(day, out _, out _, out var chance, out _);
                        var nextFront = math.clamp((chance - 0.33f) * 4f + 0.2f, 0.1f, 0.5f);
                        return rng.Next01() < nextFront ? WeatherPattern.FrontApproaching : WeatherPattern.HighPressure;
                }
            }

            public DayWeather Day(int index)
            {
                if (!_done[index])
                {
                    _days[index] = Build(index);
                    _done[index] = true;
                }

                return _days[index];
            }

            private DayWeather Build(int day)
            {
                var seed = Mix(SeasonSeed + (ulong)(day + 1) * 0xD1B54A32D192ED03UL);
                var pattern = day < 0 ? WeatherPattern.HighPressure : _patterns[day];
                WeatherPhysics.Climate(day, _climate, out var high, out var low, out _, out var fresh2400);
                var offset = pattern switch
                {
                    WeatherPattern.HighPressure => 0.5f,
                    WeatherPattern.FrontApproaching => 1.5f,
                    WeatherPattern.FrontalSnow => -0.5f,
                    _ => -2f,
                };
                offset += (Hash01(seed, 99, 5) - 0.5f) * 3f;
                var wetChance = pattern switch
                {
                    WeatherPattern.FrontalSnow => 1f,
                    WeatherPattern.FrontApproaching => 0.35f,
                    WeatherPattern.ShowersAfterFront => 0.5f,
                    _ => 0f,
                };
                var water = 0f;
                if (Hash01(seed, 99, 6) < wetChance)
                {
                    // The table's mean, so the preset's factor alone scales the water.
                    var mean = (high + low) * 0.5f - _climate.TemperatureOffset;
                    var perDay = fresh2400 / (11f * 1.75f * WeatherPhysics.SnowRatio(mean - 7.2f));
                    var factor = pattern switch
                    {
                        WeatherPattern.FrontalSnow => 1.25f,
                        WeatherPattern.FrontApproaching => 0.5f,
                        _ => 0.6f,
                    };
                    water = perDay * factor * (0.5f + Hash01(seed, 99, 7));
                }

                var date = new DateTime(Year, 11, 1).AddDays(day);
                var sunrise = (float)(Mogul.Simulation.Time.SunTimes.For(date.Year, date.Month, date.Day).Sunrise / 60.0);
                var direction = pattern switch
                {
                    WeatherPattern.FrontApproaching => 225f,
                    WeatherPattern.FrontalSnow => 250f,
                    WeatherPattern.ShowersAfterFront => 315f,
                    _ => 0f,
                };
                return new DayWeather
                {
                    Seed = seed,
                    Pattern = pattern,
                    High = high + offset,
                    Low = low + offset,
                    WaterMm = water,
                    Noise = Hash01(seed, 99, 8),
                    WindScale = 0.7f + 0.6f * Hash01(seed, 99, 9),
                    WindDirection = direction + (Hash01(seed, 99, 10) - 0.5f) * 60f,
                    SunriseHour = sunrise,
                };
            }
        }

        private struct DayWeather
        {
            public ulong Seed;
            public WeatherPattern Pattern;
            public float High;
            public float Low;
            public float WaterMm;
            public float Noise;
            public float WindScale;
            public float WindDirection;
            public float SunriseHour;
        }

        /// <summary>A uniform value in [0, 1) from a seed, an index and a salt.</summary>
        internal static float Hash01(ulong seed, int index, int salt) =>
            (Mix(seed ^ ((ulong)(uint)index * 0x9E3779B97F4A7C15UL) ^ ((ulong)(uint)salt << 40)) >> 40) / (float)(1UL << 24);

        internal static ulong Mix(ulong z)
        {
            z += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        private struct SplitMix
        {
            private ulong _state;

            public SplitMix(ulong seed) => _state = seed;

            public float Next01()
            {
                _state += 0x9E3779B97F4A7C15UL;
                return (Mix(_state) >> 40) / (float)(1UL << 24);
            }
        }
    }
}
