using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.Retail
{
    /// <summary>What a retail building does: rent out gear before skiing, or sell things after it.</summary>
    public enum RetailKind
    {
        Rental,
        Shop,
    }

    /// <summary>
    /// One retail design (game-play-ski-rental-and-shop design §1). The footprint includes the forecourt and entrance,
    /// which lie toward +Z (the front); the entrance is on the front edge.
    /// </summary>
    public readonly struct RetailDesign : IEquatable<RetailDesign>
    {
        public RetailDesign(string id, RetailKind kind, string name, float2 footprintM, bool valleyOnly, int servicePerHour, int capacity)
        {
            Id = id;
            Kind = kind;
            Name = name;
            FootprintM = footprintM;
            ValleyOnly = valleyOnly;
            ServicePerHour = servicePerHour;
            Capacity = capacity;
        }

        /// <summary>Stable id, e.g. <c>retail.ski-rental</c>; never changes between game versions.</summary>
        public string Id { get; }

        public RetailKind Kind { get; }

        /// <summary>The player-facing name.</summary>
        public string Name { get; }

        /// <summary>Width along X × depth along Z in metres, forecourt included (toward +Z).</summary>
        public float2 FootprintM { get; }

        /// <summary>True when the building may only stand in the valley; otherwise anywhere on the map.</summary>
        public bool ValleyOnly { get; }

        /// <summary>Visitors a rental serves per game hour; 0 for shops.</summary>
        public int ServicePerHour { get; }

        /// <summary>Shoppers a shop holds at once; 0 for rentals.</summary>
        public int Capacity { get; }

        /// <summary>The entrance in the building frame: the middle of the front edge.</summary>
        public float2 Entrance => new float2(0f, FootprintM.y * 0.5f);

        public bool Equals(RetailDesign other) => Id == other.Id;

        public override bool Equals(object obj) => obj is RetailDesign other && Equals(other);

        public override int GetHashCode() => Id != null ? Id.GetHashCode() : 0;

        public override string ToString() => Id;
    }

    /// <summary>The 4 retail designs, in catalogue order (retail-catalogue spec). Rates and capacities are provisional.</summary>
    public static class RetailCatalogue
    {
        public const string SkiRentalId = "retail.ski-rental";
        public const string SlopeSideRentalId = "retail.slope-side-rental";
        public const string SportsShopId = "retail.sports-shop";
        public const string SlopeSideShopId = "retail.slope-side-shop";

        private static readonly RetailDesign[] Designs =
        {
            new RetailDesign(SkiRentalId, RetailKind.Rental, "Ski rental", new float2(16f, 12f), true, 90, 0),
            new RetailDesign(SlopeSideRentalId, RetailKind.Rental, "Slope-side rental", new float2(10f, 8f), false, 45, 0),
            new RetailDesign(SportsShopId, RetailKind.Shop, "Sports shop", new float2(14f, 10f), true, 0, 20),
            new RetailDesign(SlopeSideShopId, RetailKind.Shop, "Slope-side shop", new float2(8f, 6f), false, 0, 8),
        };

        private static readonly Dictionary<string, RetailDesign> ById = Index();

        /// <summary>Every design, in catalogue order: Ski rental, Slope-side rental, Sports shop, Slope-side shop.</summary>
        public static IReadOnlyList<RetailDesign> All => Designs;

        public static RetailDesign Get(string id) =>
            TryGet(id, out var design) ? design : throw new KeyNotFoundException($"No retail design '{id}'.");

        public static bool TryGet(string id, out RetailDesign design)
        {
            if (id != null && ById.TryGetValue(id, out design))
            {
                return true;
            }

            design = default;
            return false;
        }

        private static Dictionary<string, RetailDesign> Index()
        {
            var map = new Dictionary<string, RetailDesign>();
            foreach (var d in Designs)
            {
                map.Add(d.Id, d);
            }

            return map;
        }
    }
}
