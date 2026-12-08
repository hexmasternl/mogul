using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Lifts.Tow
{
    /// <summary>
    /// One tow lift type as data (tow-lift-catalogue): carrier and speed values and the line limits the solver and
    /// build tool use. Lengths in metres along the line between the bullwheel centres, speeds in m/s.
    /// </summary>
    public readonly struct TowLiftType
    {
        public TowLiftType(string id, string displayName, int ridersPerCarrier, float maxSpeed, float nominalSpacing,
            float minLength, float maxLength, float maxGradientDeg, float nominalPoleSpacing, float gauge)
        {
            Id = id;
            DisplayName = displayName;
            RidersPerCarrier = ridersPerCarrier;
            MaxSpeed = maxSpeed;
            NominalSpacing = nominalSpacing;
            MinLength = minLength;
            MaxLength = maxLength;
            MaxGradientDeg = maxGradientDeg;
            NominalPoleSpacing = nominalPoleSpacing;
            Gauge = gauge;
        }

        /// <summary>Stable id, never changed between versions (saves refer to it).</summary>
        public string Id { get; }

        public string DisplayName { get; }

        public int RidersPerCarrier { get; }

        /// <summary>Maximum line speed (m/s); a new lift starts at it.</summary>
        public float MaxSpeed { get; }

        /// <summary>Nominal carrier spacing on the cable (m).</summary>
        public float NominalSpacing { get; }

        public float MinLength { get; }

        public float MaxLength { get; }

        /// <summary>Steepest allowed gradient along the track, over 10 m (degrees).</summary>
        public float MaxGradientDeg { get; }

        public float NominalPoleSpacing { get; }

        /// <summary>Distance between the up and down cable (m); also the bullwheel diameter.</summary>
        public float Gauge { get; }

        public float MinSpeed => TowLiftCatalogue.MinSpeed;

        /// <summary>Tow lifts carry riders up only (gondola-catalogue "Both-way riding").</summary>
        public bool RidesBothWays => false;

        public override string ToString() => Id;
    }

    /// <summary>The two tow lift types (tow-lift-catalogue): Button lift and T-bar.</summary>
    public static class TowLiftCatalogue
    {
        public const string ButtonId = "lift.tow.button";
        public const string TBarId = "lift.tow.tbar";

        /// <summary>Slowest settable line speed (m/s).</summary>
        public const float MinSpeed = Cable.CableDrive.MinSpeed;

        public static readonly TowLiftType Button = new TowLiftType(ButtonId, "Button lift", 1, 2.5f, 14f, 50f, 500f, 30f, 30f, 2.5f);

        public static readonly TowLiftType TBar = new TowLiftType(TBarId, "T-bar", 2, 3.0f, 20f, 300f, 1500f, 30f, 30f, 3.2f);

        private static readonly TowLiftType[] Types = { Button, TBar };

        public static IReadOnlyList<TowLiftType> All => Types;

        public static TowLiftType Get(string id) =>
            TryGet(id, out var type) ? type : throw new ArgumentException($"Unknown tow lift type '{id}'.", nameof(id));

        public static bool TryGet(string id, out TowLiftType type)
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

    /// <summary>Capacity, carrier interval and ride time from a type, a line speed and a carrier spacing.</summary>
    public static class TowLiftFigures
    {
        /// <summary>Seconds between two carriers passing a point.</summary>
        public static float IntervalSeconds(float spacing, float speed) => Cable.CarrierLiftFigures.IntervalSeconds(spacing, speed);

        /// <summary>People per hour: riders per carrier × 3600 / interval.</summary>
        public static float Capacity(in TowLiftType type, float speed, float spacing) =>
            Cable.CarrierLiftFigures.Capacity(type.RidersPerCarrier, speed, spacing);

        /// <summary>Capacity of a type before it is built: nominal spacing at full speed.</summary>
        public static float NominalCapacity(in TowLiftType type) => Capacity(type, type.MaxSpeed, type.NominalSpacing);

        public static float RideTimeSeconds(float length, float speed) => Cable.CarrierLiftFigures.RideTimeSeconds(length, speed);
    }
}
