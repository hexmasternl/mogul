using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;

namespace Mogul.Simulation.Lifts.Detachable
{
    /// <summary>
    /// One detachable chairlift type as data (detachable-lift-catalogue, design §1): seats per chair, line and station
    /// speed, chair spacing on the cable, cable gauge, the line limits for the later line solver, and the comfort and
    /// weather exposure of its riders with and without covers. Lengths in metres between the bullwheel centres,
    /// speeds in m/s.
    /// </summary>
    public readonly struct DetachableLiftType
    {
        public DetachableLiftType(string id, string displayName, int seats, float nominalSpacing, float gauge)
        {
            Id = id;
            DisplayName = displayName;
            Seats = seats;
            NominalSpacing = nominalSpacing;
            Gauge = gauge;
        }

        /// <summary>Stable id, never changed between versions (saves refer to it).</summary>
        public string Id { get; }

        public string DisplayName { get; }

        /// <summary>Places per chair.</summary>
        public int Seats { get; }

        /// <summary>Maximum line speed (m/s); a new lift starts at it.</summary>
        public float MaxSpeed => DetachableLiftCatalogue.MaxSpeed;

        /// <summary>Lowest line speed the setting allows (m/s).</summary>
        public float MinSpeed => DetachableLiftCatalogue.MinSpeed;

        /// <summary>Chairs in the slow zones and turnarounds move at this share of the line speed.</summary>
        public float StationSpeedFactor => DetachableLiftCatalogue.StationSpeedFactor;

        /// <summary>Nominal chair spacing on the cable (m).</summary>
        public float NominalSpacing { get; }

        /// <summary>Distance between the up and down cable (m); also the bullwheel diameter.</summary>
        public float Gauge { get; }

        public float MinLength => DetachableLiftCatalogue.MinLength;

        public float MaxLength => DetachableLiftCatalogue.MaxLength;

        /// <summary>Steepest gradient along the line (degrees).</summary>
        public float MaxGradientDeg => DetachableLiftCatalogue.MaxGradientDeg;

        /// <summary>Longest span between two supports (m).</summary>
        public float MaxSpan => DetachableLiftCatalogue.MaxSpan;

        /// <summary>Rider comfort (0–100) without covers.</summary>
        public float ComfortOpen => DetachableLiftCatalogue.ComfortOpen;

        /// <summary>Rider comfort (0–100) with covers fitted.</summary>
        public float ComfortCovered => DetachableLiftCatalogue.ComfortCovered;

        /// <summary>Weather a rider feels under a closed cover (0–1; 1 in the open).</summary>
        public float CoveredExposure => DetachableLiftCatalogue.CoveredExposure;

        public override string ToString() => Id;
    }

    /// <summary>The three detachable chairlift types (detachable-lift-catalogue): Quad, Six and Eight.</summary>
    public static class DetachableLiftCatalogue
    {
        public const string QuadId = "lift.detachable.quad";
        public const string SixId = "lift.detachable.six";
        public const string EightId = "lift.detachable.eight";

        public const float MaxSpeed = 5.0f;
        public const float MinSpeed = 1.0f;
        public const float StationSpeedFactor = 0.2f;
        public const float MinLength = 800f;
        public const float MaxLength = 3000f;
        public const float MaxGradientDeg = 45f;
        public const float MaxSpan = 300f;
        public const float ComfortOpen = 60f;
        public const float ComfortCovered = 80f;
        public const float CoveredExposure = 0.3f;

        /// <summary>Tower heights, ground to cable (m).</summary>
        public const int MinTowerHeight = 6;
        public const int MaxTowerHeight = 25;

        /// <summary>Cable and slow-zone rail above the terminal ground (m): seat 0.5 m above the loading zone.</summary>
        public const float StationCableHeight = 3.4f;

        /// <summary>From the grip down to the seat (m), every chair.</summary>
        public const float GripToSeat = 2.9f;

        public static readonly DetachableLiftType Quad = new DetachableLiftType(QuadId, "Detachable Quad", 4, 30f, 5.6f);

        public static readonly DetachableLiftType Six = new DetachableLiftType(SixId, "Detachable Six", 6, 36f, 6.2f);

        public static readonly DetachableLiftType Eight = new DetachableLiftType(EightId, "Detachable Eight", 8, 40f, 6.8f);

        private static readonly DetachableLiftType[] Types = { Quad, Six, Eight };

        public static IReadOnlyList<DetachableLiftType> All => Types;

        public static DetachableLiftType Get(string id) =>
            TryGet(id, out var type) ? type : throw new ArgumentException($"Unknown detachable chairlift type '{id}'.", nameof(id));

        public static bool TryGet(string id, out DetachableLiftType type)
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
    }

    /// <summary>Chair interval and capacity (detachable-lift-catalogue) on the shared carrier figures.</summary>
    public static class DetachableLiftFigures
    {
        public static float IntervalSeconds(float spacing, float speed) => CarrierLiftFigures.IntervalSeconds(spacing, speed);

        /// <summary>People per hour: seats × 3600 / interval, the interval being the spacing on the cable over the line speed.</summary>
        public static float Capacity(in DetachableLiftType type, float speed, float spacing) => CarrierLiftFigures.Capacity(type.Seats, speed, spacing);

        /// <summary>A type's capacity before it is built: nominal spacing at full speed.</summary>
        public static float NominalCapacity(in DetachableLiftType type) => Capacity(type, type.MaxSpeed, type.NominalSpacing);
    }
}
