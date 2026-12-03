using System;
using System.Collections.Generic;
using Mogul.Simulation.Lifts.Cable;

namespace Mogul.Simulation.Lifts.Chair
{
    /// <summary>
    /// One fixed-grip chairlift type as data (chair-lift-catalogue, design §1): seats per chair, line speed, chair
    /// spacing, cable gauge and the line limits for the later line solver. Lengths in metres between the bullwheel
    /// centres, speeds in m/s.
    /// </summary>
    public readonly struct ChairLiftType
    {
        public ChairLiftType(string id, string displayName, int seats, float maxSpeed, float nominalSpacing, float gauge,
            float minLength, float maxLength, float maxGradientDeg, float maxSpan)
        {
            Id = id;
            DisplayName = displayName;
            Seats = seats;
            MaxSpeed = maxSpeed;
            NominalSpacing = nominalSpacing;
            Gauge = gauge;
            MinLength = minLength;
            MaxLength = maxLength;
            MaxGradientDeg = maxGradientDeg;
            MaxSpan = maxSpan;
        }

        /// <summary>Stable id, never changed between versions (saves refer to it).</summary>
        public string Id { get; }

        public string DisplayName { get; }

        /// <summary>Places per chair.</summary>
        public int Seats { get; }

        /// <summary>Maximum line speed (m/s); a new lift starts at it.</summary>
        public float MaxSpeed { get; }

        /// <summary>Nominal chair spacing on the cable (m).</summary>
        public float NominalSpacing { get; }

        /// <summary>Distance between the up and down cable (m); also the bullwheel diameter.</summary>
        public float Gauge { get; }

        public float MinLength { get; }

        public float MaxLength { get; }

        /// <summary>Steepest gradient along the line (degrees).</summary>
        public float MaxGradientDeg { get; }

        /// <summary>Longest span between two supports (m).</summary>
        public float MaxSpan { get; }

        public float MinSpeed => CableDrive.MinSpeed;

        /// <summary>Cable height above the station ground: grip-to-seat 2.7 m leaves the seat 0.5 m above the loading area.</summary>
        public float StationCableHeight => ChairLiftCatalogue.StationCableHeight;

        public override string ToString() => Id;
    }

    /// <summary>The three fixed-grip chairlift types (chair-lift-catalogue): Double, Triple and Quad.</summary>
    public static class ChairLiftCatalogue
    {
        public const string DoubleId = "lift.chair.double";
        public const string TripleId = "lift.chair.triple";
        public const string QuadId = "lift.chair.quad";

        /// <summary>Line speed of every fixed-grip type (m/s).</summary>
        public const float MaxSpeed = 3.2f;

        /// <summary>Cable above the station ground (m), design §3.</summary>
        public const float StationCableHeight = 3.2f;

        /// <summary>From the grip on the cable down to the seat (m), every chair.</summary>
        public const float GripToSeat = 2.7f;

        public static readonly ChairLiftType Double = new ChairLiftType(DoubleId, "Double chairlift", 2, MaxSpeed, 22.4f, 4.0f, 300f, 2000f, 45f, 250f);

        public static readonly ChairLiftType Triple = new ChairLiftType(TripleId, "Triple chairlift", 3, MaxSpeed, 24.0f, 4.6f, 300f, 2000f, 45f, 250f);

        public static readonly ChairLiftType Quad = new ChairLiftType(QuadId, "Quad chairlift", 4, MaxSpeed, 25.6f, 5.2f, 300f, 2000f, 45f, 250f);

        private static readonly ChairLiftType[] Types = { Double, Triple, Quad };

        public static IReadOnlyList<ChairLiftType> All => Types;

        public static ChairLiftType Get(string id) =>
            TryGet(id, out var type) ? type : throw new ArgumentException($"Unknown chairlift type '{id}'.", nameof(id));

        public static bool TryGet(string id, out ChairLiftType type)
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

    /// <summary>Chair interval, capacity and ride time (chair-lift-catalogue) on the shared carrier figures.</summary>
    public static class ChairLiftFigures
    {
        public static float IntervalSeconds(float spacing, float speed) => CarrierLiftFigures.IntervalSeconds(spacing, speed);

        /// <summary>People per hour: seats × 3600 / interval.</summary>
        public static float Capacity(in ChairLiftType type, float speed, float spacing) => CarrierLiftFigures.Capacity(type.Seats, speed, spacing);

        /// <summary>A type's capacity before it is built: nominal spacing at full speed.</summary>
        public static float NominalCapacity(in ChairLiftType type) => Capacity(type, type.MaxSpeed, type.NominalSpacing);

        public static float RideTimeSeconds(float length, float speed) => CarrierLiftFigures.RideTimeSeconds(length, speed);
    }
}
