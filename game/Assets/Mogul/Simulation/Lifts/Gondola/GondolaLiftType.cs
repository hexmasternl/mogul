using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;

namespace Mogul.Simulation.Lifts.Gondola
{
    /// <summary>
    /// One gondola type as data (gondola-catalogue, gondola design §1): seats per cabin, line and station speed, cabin
    /// spacing on the cable, cable gauge, the line and section limits, comfort, weather exposure, wind limit, both-way
    /// riding and the research item that unlocks it. Lengths in metres between the bullwheel centres, speeds in m/s.
    /// </summary>
    public readonly struct GondolaLiftType
    {
        public GondolaLiftType(string id, string displayName, int seats, float nominalSpacing, float gauge)
        {
            Id = id;
            DisplayName = displayName;
            Seats = seats;
            NominalSpacing = nominalSpacing;
            Gauge = gauge;
        }

        /// <summary>Stable id, never changed between versions (saves and prices refer to it).</summary>
        public string Id { get; }

        public string DisplayName { get; }

        /// <summary>Places per cabin.</summary>
        public int Seats { get; }

        /// <summary>Maximum line speed (m/s); a new lift starts at it.</summary>
        public float MaxSpeed => GondolaLiftCatalogue.MaxSpeed;

        /// <summary>Lowest line speed the setting allows (m/s).</summary>
        public float MinSpeed => GondolaLiftCatalogue.MinSpeed;

        /// <summary>Cabins in the station slow zones and turnarounds move at this share of the line speed (1/20).</summary>
        public float StationSpeedFactor => GondolaLiftCatalogue.StationSpeedFactor;

        /// <summary>Nominal cabin spacing on the cable (m).</summary>
        public float NominalSpacing { get; }

        /// <summary>Distance between the up and down cable (m); also the bullwheel diameter.</summary>
        public float Gauge { get; }

        /// <summary>Shortest total line, bullwheel centre to bullwheel centre (m).</summary>
        public float MinLength => GondolaLiftCatalogue.MinLength;

        /// <summary>Longest total line (m).</summary>
        public float MaxLength => GondolaLiftCatalogue.MaxLength;

        /// <summary>Shortest section between two stations (m).</summary>
        public float MinSectionLength => GondolaLiftCatalogue.MinSectionLength;

        /// <summary>Longest section between two stations (m).</summary>
        public float MaxSectionLength => GondolaLiftCatalogue.MaxSectionLength;

        /// <summary>Most mid-stations a line may have.</summary>
        public int MaxMidStations => GondolaLiftCatalogue.MaxMidStations;

        /// <summary>Steepest gradient along the line (degrees).</summary>
        public float MaxGradientDeg => GondolaLiftCatalogue.MaxGradientDeg;

        /// <summary>Longest span between two supports (m).</summary>
        public float MaxSpan => GondolaLiftCatalogue.MaxSpan;

        /// <summary>Rider comfort (0–100).</summary>
        public float Comfort => GondolaLiftCatalogue.Comfort;

        /// <summary>Weather a rider feels in the closed cabin (0–1; 1 in the open).</summary>
        public float Exposure => GondolaLiftCatalogue.Exposure;

        /// <summary>Wind speed above which the lift should close (km/h); stored only, the weather change applies it.</summary>
        public float WindLimitKmh => GondolaLiftCatalogue.WindLimitKmh;

        /// <summary>Gondolas carry riders up and down.</summary>
        public bool RidesBothWays => true;

        /// <summary>The research item that unlocks this type.</summary>
        public string ResearchId => GondolaLiftCatalogue.ResearchId;

        public override string ToString() => Id;
    }

    /// <summary>The two gondola types (gondola-catalogue): Gondola 8 and Gondola 10.</summary>
    public static class GondolaLiftCatalogue
    {
        public const string Gondola8Id = "lift.gondola.8";
        public const string Gondola10Id = "lift.gondola.10";

        /// <summary>The research tree's gondola node; both types hang off it.</summary>
        public const string ResearchId = "research.lifts.gondola";

        public const float MaxSpeed = 6.0f;
        public const float MinSpeed = 1.0f;
        public const float StationSpeedFactor = 1f / 20f;
        public const float MinLength = 1000f;
        public const float MaxLength = 5000f;
        public const float MinSectionLength = 300f;
        public const float MaxSectionLength = 3500f;
        public const int MaxMidStations = 1;
        public const float MaxGradientDeg = 45f;
        public const float MaxSpan = 400f;
        public const float Comfort = 90f;
        public const float Exposure = 0.1f;
        public const float WindLimitKmh = 80f;

        /// <summary>Tower heights, ground to cable (m), in 1 m steps.</summary>
        public const int MinTowerHeight = 8;
        public const int MaxTowerHeight = 40;

        /// <summary>Cable and station rail above the station ground (m).</summary>
        public const float StationCableHeight = 4.6f;

        /// <summary>From the grip down to the cabin floor (m); the floor is 1.0 m above the station ground, level with the platform.</summary>
        public const float GripToFloor = 3.6f;

        /// <summary>Height of the cabin floor above the station ground, which is the platform height (m).</summary>
        public const float PlatformHeight = StationCableHeight - GripToFloor;

        /// <summary>Least height of a cabin floor above the ground outside the stations (m).</summary>
        public const float FloorClearance = 2f;

        public static readonly GondolaLiftType Gondola8 = new GondolaLiftType(Gondola8Id, "Gondola 8", 8, 72f, 6.4f);

        public static readonly GondolaLiftType Gondola10 = new GondolaLiftType(Gondola10Id, "Gondola 10", 10, 72f, 7.0f);

        private static readonly GondolaLiftType[] Types = { Gondola8, Gondola10 };

        public static IReadOnlyList<GondolaLiftType> All => Types;

        public static GondolaLiftType Get(string id) =>
            TryGet(id, out var type) ? type : throw new ArgumentException($"Unknown gondola type '{id}'.", nameof(id));

        public static bool TryGet(string id, out GondolaLiftType type)
        {
            foreach (var t in Types)
            {
                if (t.Id == id)
                {
                    type = t;
                    return true;
                }
            }

            type = default;
            return false;
        }

        public static bool IsGondola(string id) => TryGet(id, out _);

        /// <summary>
        /// The section lengths of a line of <paramref name="totalLength"/> (m between the bullwheel centres) with a
        /// mid-station at <paramref name="midAlong"/> or none (NaN): one section, or base–mid and mid–top.
        /// </summary>
        public static float[] SectionLengths(float totalLength, float midAlong) =>
            float.IsNaN(midAlong) ? new[] { totalLength } : new[] { midAlong, totalLength - midAlong };

        /// <summary>Whether the total and every section length are within the type's limits (gondola-catalogue "Line and section limits").</summary>
        public static bool LengthsWithinLimits(in GondolaLiftType type, float totalLength, float midAlong)
        {
            if (totalLength < type.MinLength || totalLength > type.MaxLength)
            {
                return false;
            }

            foreach (var section in SectionLengths(totalLength, midAlong))
            {
                if (section < type.MinSectionLength || section > type.MaxSectionLength)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>Cabin interval, capacity and station speed (gondola-catalogue) on the shared carrier figures.</summary>
    public static class GondolaLiftFigures
    {
        public static float IntervalSeconds(float spacing, float speed) => CarrierLiftFigures.IntervalSeconds(spacing, speed);

        /// <summary>People per hour in each direction: seats × 3600 / interval, the interval being the spacing on the cable over the line speed.</summary>
        public static float Capacity(in GondolaLiftType type, float speed, float spacing) => CarrierLiftFigures.Capacity(type.Seats, speed, spacing);

        /// <summary>A type's capacity before it is built: nominal spacing at full speed.</summary>
        public static float NominalCapacity(in GondolaLiftType type) => Capacity(type, type.MaxSpeed, type.NominalSpacing);

        /// <summary>The speed of a detached cabin in the stations: one twentieth of the line speed.</summary>
        public static float StationSpeed(in GondolaLiftType type, float lineSpeed) => lineSpeed * type.StationSpeedFactor;
    }
}
