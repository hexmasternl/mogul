using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.Amenities
{
    /// <summary>What a guest amenity does (game-play-guest-amenities design §1).</summary>
    public enum AmenityKind
    {
        /// <summary>Sells lift passes; serves <see cref="AmenityDesign.Capacity"/> visitors per game hour.</summary>
        PassOffice,

        /// <summary>Rents out lockers; holds <see cref="AmenityDesign.Capacity"/> lockers.</summary>
        Lockers,

        /// <summary>A toilet block; <see cref="AmenityDesign.Capacity"/> visitors at once.</summary>
        Toilets,
    }

    /// <summary>
    /// One amenity design (amenity-catalogue spec). The footprint includes the entrance, which lies on the front edge
    /// (toward +Z), like the retail designs. Every amenity may stand anywhere on the map.
    /// </summary>
    public readonly struct AmenityDesign : IEquatable<AmenityDesign>
    {
        public AmenityDesign(string id, AmenityKind kind, string name, float2 footprintM, int capacity)
        {
            Id = id;
            Kind = kind;
            Name = name;
            FootprintM = footprintM;
            Capacity = capacity;
        }

        /// <summary>Stable id, e.g. <c>amenity.pass-office</c>; never changes between game versions.</summary>
        public string Id { get; }

        public AmenityKind Kind { get; }

        /// <summary>The player-facing name.</summary>
        public string Name { get; }

        /// <summary>Width along X × depth along Z in metres.</summary>
        public float2 FootprintM { get; }

        /// <summary>Pass office: sales per game hour; locker room: lockers; toilet block: places at once.</summary>
        public int Capacity { get; }

        /// <summary>Amenities stand anywhere on the map (not valley-only).</summary>
        public bool ValleyOnly => false;

        /// <summary>The entrance in the building frame: the middle of the front edge.</summary>
        public float2 Entrance => new float2(0f, FootprintM.y * 0.5f);

        public bool Equals(AmenityDesign other) => Id == other.Id;

        public override bool Equals(object obj) => obj is AmenityDesign other && Equals(other);

        public override int GetHashCode() => Id != null ? Id.GetHashCode() : 0;

        public override string ToString() => Id;
    }

    /// <summary>The 3 amenity designs, in catalogue order (amenity-catalogue spec). Sizes and capacities are provisional.</summary>
    public static class AmenityCatalogue
    {
        public const string PassOfficeId = "amenity.pass-office";
        public const string LockersId = "amenity.lockers";
        public const string ToiletsId = "amenity.toilets";

        private static readonly AmenityDesign[] Designs =
        {
            new AmenityDesign(PassOfficeId, AmenityKind.PassOffice, "Lift pass office", new float2(10f, 8f), 120),
            new AmenityDesign(LockersId, AmenityKind.Lockers, "Locker room", new float2(8f, 6f), 80),
            new AmenityDesign(ToiletsId, AmenityKind.Toilets, "Toilet block", new float2(6f, 4f), 6),
        };

        private static readonly Dictionary<string, AmenityDesign> ById = Index();

        /// <summary>Every design, in catalogue order: Lift pass office, Locker room, Toilet block.</summary>
        public static IReadOnlyList<AmenityDesign> All => Designs;

        public static AmenityDesign Get(string id) =>
            TryGet(id, out var design) ? design : throw new KeyNotFoundException($"No amenity design '{id}'.");

        public static AmenityDesign Of(AmenityKind kind) => Designs[(int)kind];

        public static bool TryGet(string id, out AmenityDesign design)
        {
            if (id != null && ById.TryGetValue(id, out design))
            {
                return true;
            }

            design = default;
            return false;
        }

        private static Dictionary<string, AmenityDesign> Index()
        {
            var map = new Dictionary<string, AmenityDesign>();
            foreach (var d in Designs)
            {
                map.Add(d.Id, d);
            }

            return map;
        }
    }
}
