using System;
using Mogul.Simulation.Weather;

namespace Mogul.Simulation.Terrain
{
    /// <summary>
    /// The regional climate of a map (game-play-map-selection design §5): laid on top of the climate table, which stays
    /// given at 1,200 m with the lapse rate for other heights. The offset is added to every temperature; the factor scales
    /// the precipitation amounts and the fresh-snow figure. <see cref="Neutral"/> changes nothing.
    /// </summary>
    [Serializable]
    public struct ClimatePreset : IEquatable<ClimatePreset>
    {
        /// <summary>Added to the climate table's highs and lows (°C).</summary>
        public float TemperatureOffset;

        /// <summary>Scales the precipitation amounts (1 = the table's).</summary>
        public float PrecipitationFactor;

        public ClimatePreset(float temperatureOffset, float precipitationFactor)
        {
            TemperatureOffset = temperatureOffset;
            PrecipitationFactor = precipitationFactor;
        }

        /// <summary>The base map's climate: 0 °C and × 1.</summary>
        public static ClimatePreset Neutral => new ClimatePreset(0f, 1f);

        /// <summary>Whether this preset changes nothing.</summary>
        public bool IsNeutral => TemperatureOffset == 0f && PrecipitationFactor == 1f;

        public bool Equals(ClimatePreset other) => TemperatureOffset.Equals(other.TemperatureOffset) && PrecipitationFactor.Equals(other.PrecipitationFactor);

        public override bool Equals(object obj) => obj is ClimatePreset other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(TemperatureOffset, PrecipitationFactor);

        public override string ToString() => $"{TemperatureOffset:+0.0;-0.0;0} °C, × {PrecipitationFactor:0.00}";
    }

    /// <summary>
    /// The altitude profile of one map (game-play-map-selection design §1, §2): its valley floor, treeline, summit band,
    /// summit, the range its height field is stored over, its weather heights and its climate preset. A game owns the
    /// profile of the map it was started on (<c>GameSession.Profile</c>); every altitude rule reads it from there or
    /// takes it as an argument. World Y is metres above the map's valley floor, so the valley stays at Y = 0 on every map.
    /// Fields are public for Unity serialization (map settings and the catalogue carry a profile); treat a profile as a value.
    /// </summary>
    [Serializable]
    public sealed class MapProfile
    {
        /// <summary>Altitude of the valley floor (m above sea level), the world's Y = 0.</summary>
        public float ValleyFloor;

        /// <summary>Highest altitude a tree may stand at.</summary>
        public float Treeline;

        /// <summary>
        /// Lowest altitude of the summit band (summit-stations): a lift whose top station exit stands at or above it is a
        /// summit lift.
        /// </summary>
        public float SummitBand;

        /// <summary>Altitude of the summit.</summary>
        public float Summit;

        /// <summary>Lowest altitude the stored height field can hold.</summary>
        public float StoredMin;

        /// <summary>Highest altitude the stored height field can hold.</summary>
        public float StoredMax;

        /// <summary>The weather's named heights (Village, Mid, Top, Summit) in metres.</summary>
        public float WeatherVillage;
        public float WeatherMid;
        public float WeatherTop;
        public float WeatherSummit;

        /// <summary>The map's regional climate on top of the climate table.</summary>
        public ClimatePreset Climate = ClimatePreset.Neutral;

        public MapProfile()
        {
        }

        public MapProfile(float valleyFloor, float treeline, float summitBand, float summit, float storedMin, float storedMax,
            WeatherHeights weatherHeights, ClimatePreset climate)
        {
            ValleyFloor = valleyFloor;
            Treeline = treeline;
            SummitBand = summitBand;
            Summit = summit;
            StoredMin = storedMin;
            StoredMax = storedMax;
            WeatherVillage = weatherHeights.Village;
            WeatherMid = weatherHeights.Mid;
            WeatherTop = weatherHeights.Top;
            WeatherSummit = weatherHeights.Summit;
            Climate = climate;
        }

        /// <summary>
        /// The base map's profile: valley 1,200 m, treeline 2,200 m, summit band 2,600 m, summit 2,800 m, stored over
        /// 1,150–2,850 m, weather heights 1,200 / 1,800 / 2,400 / 2,800 m and a neutral climate. A new instance every
        /// time, so no caller can change another's.
        /// </summary>
        public static MapProfile Base => new MapProfile(1200f, 2200f, 2600f, 2800f, 1150f, 2850f,
            new WeatherHeights(1200f, 1800f, 2400f, 2800f), ClimatePreset.Neutral);

        /// <summary>The weather's named heights of this map.</summary>
        public WeatherHeights WeatherHeights => new WeatherHeights(WeatherVillage, WeatherMid, WeatherTop, WeatherSummit);

        /// <summary>The height a stored 16-bit field spans: <see cref="StoredMax"/> − <see cref="StoredMin"/>.</summary>
        public float StoredRange => StoredMax - StoredMin;

        /// <summary>The rise from the valley floor to the summit.</summary>
        public float Rise => Summit - ValleyFloor;

        /// <summary>Altitude (m above sea level) of world height <paramref name="worldY"/>.</summary>
        public float FromWorldY(float worldY) => worldY + ValleyFloor;

        /// <summary>World height of <paramref name="altitude"/>: metres above this map's valley floor.</summary>
        public float ToWorldY(float altitude) => altitude - ValleyFloor;

        /// <summary>A copy that no change to this profile reaches.</summary>
        public MapProfile Clone() => (MapProfile)MemberwiseClone();

        /// <summary>Whether <paramref name="other"/> holds the same numbers.</summary>
        public bool SameAs(MapProfile other) =>
            other != null && ValleyFloor == other.ValleyFloor && Treeline == other.Treeline && SummitBand == other.SummitBand
            && Summit == other.Summit && StoredMin == other.StoredMin && StoredMax == other.StoredMax
            && WeatherVillage == other.WeatherVillage && WeatherMid == other.WeatherMid && WeatherTop == other.WeatherTop
            && WeatherSummit == other.WeatherSummit && Climate.Equals(other.Climate);

        public override string ToString() =>
            $"valley {ValleyFloor:0} m, treeline {Treeline:0} m, summit band {SummitBand:0} m, summit {Summit:0} m, stored {StoredMin:0}–{StoredMax:0} m, climate {Climate}";
    }
}
