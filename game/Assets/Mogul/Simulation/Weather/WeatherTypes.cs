namespace Mogul.Simulation.Weather
{
    /// <summary>The MVP weather patterns (docs/weather.md §4; game-play-weather design §2).</summary>
    public enum WeatherPattern
    {
        HighPressure,
        FrontApproaching,
        FrontalSnow,
        ShowersAfterFront,
    }

    public enum PrecipitationType
    {
        None,
        Rain,
        Sleet,
        Snow,
    }

    /// <summary>Visibility categories (docs/weather.md §5): Good ≥ 4 km, Moderate ≥ 1 km, Poor ≥ 200 m, Whiteout below.</summary>
    public enum VisibilityCategory
    {
        Good,
        Moderate,
        Poor,
        Whiteout,
    }

    /// <summary>The sky the pill and panel show (design §7); every icon has a text label.</summary>
    public enum SkyCondition
    {
        Sun,
        PartlyCloudy,
        Cloudy,
        Fog,
        Snow,
        Rain,
    }

    /// <summary>
    /// The named heights the HUD and panel read (design §4). The base map's reference mountain (docs/weather.md §2):
    /// village 1,200 m, mid-mountain 1,800 m, the ski area's top 2,400 m and the summit 2,800 m.
    /// </summary>
    public readonly struct WeatherHeights
    {
        public WeatherHeights(float village, float mid, float top, float summit)
        {
            Village = village;
            Mid = mid;
            Top = top;
            Summit = summit;
        }

        public static WeatherHeights BaseMap => new WeatherHeights(1200f, 1800f, 2400f, 2800f);

        public float Village { get; }
        public float Mid { get; }
        public float Top { get; }
        public float Summit { get; }
    }

    /// <summary>The weather at one hour and height (design §3). Computed, never stored.</summary>
    public readonly struct WeatherSample
    {
        public WeatherSample(WeatherPattern pattern, float airC, float feelsLikeC, float windKmh, float gustKmh, float windDirectionDeg,
            float cloudCover, float cloudBaseM, float precipitationMm, PrecipitationType type, float snowCm, float visibilityM)
        {
            Pattern = pattern;
            AirC = airC;
            FeelsLikeC = feelsLikeC;
            WindKmh = windKmh;
            GustKmh = gustKmh;
            WindDirectionDeg = windDirectionDeg;
            CloudCover = cloudCover;
            CloudBaseM = cloudBaseM;
            PrecipitationMm = precipitationMm;
            Type = type;
            SnowCm = snowCm;
            VisibilityM = visibilityM;
        }

        public WeatherPattern Pattern { get; }
        public float AirC { get; }
        public float FeelsLikeC { get; }

        /// <summary>Mean wind, km/h.</summary>
        public float WindKmh { get; }
        public float GustKmh { get; }

        /// <summary>Where the wind comes from, degrees clockwise from north.</summary>
        public float WindDirectionDeg { get; }

        /// <summary>0 (clear) to 1 (overcast).</summary>
        public float CloudCover { get; }
        public float CloudBaseM { get; }

        /// <summary>Water falling this hour, mm.</summary>
        public float PrecipitationMm { get; }
        public PrecipitationType Type { get; }

        /// <summary>Fresh snow this hour, cm (0 for rain).</summary>
        public float SnowCm { get; }
        public float VisibilityM { get; }
        public VisibilityCategory Visibility => WeatherPhysics.Category(VisibilityM);

        /// <summary>The sky shown for this sample (design §7).</summary>
        public SkyCondition Sky =>
            Type == PrecipitationType.Snow || Type == PrecipitationType.Sleet ? SkyCondition.Snow
            : Type == PrecipitationType.Rain ? SkyCondition.Rain
            : Visibility == VisibilityCategory.Whiteout ? SkyCondition.Fog
            : CloudCover < 0.3f ? SkyCondition.Sun
            : CloudCover <= 0.7f ? SkyCondition.PartlyCloudy
            : SkyCondition.Cloudy;
    }
}
