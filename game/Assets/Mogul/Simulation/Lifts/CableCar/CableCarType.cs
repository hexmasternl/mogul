using System;
using System.Collections.Generic;

namespace Mogul.Simulation.Lifts.CableCar
{
    /// <summary>
    /// One cable car (aerial tramway) type as data (cable-car-catalogue, cable car design §1): the cabin size; every
    /// other value is shared by the three types and lives in <see cref="CableCarCatalogue"/>. Lengths in metres along
    /// the cabin path, speeds in m/s, times in seconds.
    /// </summary>
    public readonly struct CableCarType
    {
        public CableCarType(string id, string displayName, int cabinSize)
        {
            Id = id;
            DisplayName = displayName;
            CabinSize = cabinSize;
        }

        /// <summary>Stable id, never changed between versions (saves, prices and research refer to it).</summary>
        public string Id { get; }

        public string DisplayName { get; }

        /// <summary>People per cabin.</summary>
        public int CabinSize { get; }

        /// <summary>Maximum line speed (m/s); a new cable car starts at it.</summary>
        public float MaxSpeed => CableCarCatalogue.MaxSpeed;

        /// <summary>Lowest line speed the setting allows (m/s).</summary>
        public float MinSpeed => CableCarCatalogue.MinSpeed;

        /// <summary>Acceleration and deceleration at the start and end of each trip (m/s²).</summary>
        public float Acceleration => CableCarCatalogue.Acceleration;

        /// <summary>Time the cabins stand in the stations with the doors open (s).</summary>
        public float DwellSeconds => CableCarCatalogue.DwellSeconds;

        /// <summary>Shortest line between the station platforms (m).</summary>
        public float MinLength => CableCarCatalogue.MinLength;

        /// <summary>Longest line between the station platforms (m).</summary>
        public float MaxLength => CableCarCatalogue.MaxLength;

        /// <summary>Steepest gradient along the cabin path (degrees).</summary>
        public float MaxGradientDeg => CableCarCatalogue.MaxGradientDeg;

        public int MinTowers => CableCarCatalogue.MinTowers;

        public int MaxTowers => CableCarCatalogue.MaxTowers;

        /// <summary>Longest span between two supports (m).</summary>
        public float MaxSpan => CableCarCatalogue.MaxSpan;

        /// <summary>Tower heights, ground to saddle (m), in <see cref="TowerHeightStep"/> steps.</summary>
        public int MinTowerHeight => CableCarCatalogue.MinTowerHeight;

        public int MaxTowerHeight => CableCarCatalogue.MaxTowerHeight;

        public int TowerHeightStep => CableCarCatalogue.TowerHeightStep;

        /// <summary>Rider comfort (0–100).</summary>
        public float Comfort => CableCarCatalogue.Comfort;

        /// <summary>Weather a rider feels in the closed cabin (0–1; 1 in the open).</summary>
        public float Exposure => CableCarCatalogue.Exposure;

        /// <summary>Wind speed above which the lift should close (km/h); stored only, a later weather change applies it.</summary>
        public float WindLimitKmh => CableCarCatalogue.WindLimitKmh;

        /// <summary>Cable cars carry riders up only for now (riding down comes with pedestrians).</summary>
        public bool RidesUpOnly => true;

        public bool RidesBothWays => false;

        /// <summary>The research node that unlocks this type; the same for all three sizes.</summary>
        public string ResearchId => CableCarCatalogue.ResearchId;

        public override string ToString() => Id;
    }

    /// <summary>The three cable car types (cable-car-catalogue): Cable car 80, 100 and 150, and their shared values.</summary>
    public static class CableCarCatalogue
    {
        public const string CableCar80Id = "lift.cablecar.80";
        public const string CableCar100Id = "lift.cablecar.100";
        public const string CableCar150Id = "lift.cablecar.150";

        /// <summary>The research tree's Cable car node (still planned there); all three sizes hang off it.</summary>
        public const string ResearchId = "research.lifts.cable-car";

        public const float MaxSpeed = 12.0f;
        public const float MinSpeed = 2.0f;
        public const float Acceleration = 0.5f;

        /// <summary>Deceleration when the cable car is stopped on the line (m/s²).</summary>
        public const float StopDeceleration = 1.0f;

        public const float DwellSeconds = 120f;
        public const float MinLength = 1000f;
        public const float MaxLength = 3500f;
        public const float MaxGradientDeg = 60f;
        public const int MinTowers = 0;
        public const int MaxTowers = 3;
        public const float MaxSpan = 2500f;
        public const int MinTowerHeight = 15;
        public const int MaxTowerHeight = 60;
        public const int TowerHeightStep = 5;
        public const float Comfort = 85f;
        public const float Exposure = 0.1f;
        public const float WindLimitKmh = 80f;

        public static readonly CableCarType CableCar80 = new CableCarType(CableCar80Id, "Cable car 80", 80);

        public static readonly CableCarType CableCar100 = new CableCarType(CableCar100Id, "Cable car 100", 100);

        public static readonly CableCarType CableCar150 = new CableCarType(CableCar150Id, "Cable car 150", 150);

        private static readonly CableCarType[] Types = { CableCar80, CableCar100, CableCar150 };

        public static IReadOnlyList<CableCarType> All => Types;

        public static CableCarType Get(string id) =>
            TryGet(id, out var type) ? type : throw new ArgumentException($"Unknown cable car type '{id}'.", nameof(id));

        public static bool TryGet(string id, out CableCarType type)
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

        public static bool IsCableCar(string id) => TryGet(id, out _);

        /// <summary>Every tower height a cable car tower may have, lowest first (15, 20, … 60 m).</summary>
        public static IEnumerable<int> TowerHeights()
        {
            for (var h = MinTowerHeight; h <= MaxTowerHeight; h += TowerHeightStep)
            {
                yield return h;
            }
        }
    }
}
