using System;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.FoodAndDrink
{
    /// <summary>The three kinds of food and drink building (food-and-drink-catalogue spec).</summary>
    public enum VenueKind
    {
        Restaurant,
        Bar,
        Dancing,
    }

    /// <summary>Where a design may stand: valley designs in the valley on a plinth, mountain designs anywhere on poles.</summary>
    public enum VenuePlacementClass
    {
        Valley,
        Mountain,
    }

    /// <summary>
    /// One food and drink design: game rules only, no link to models or prefabs (assets-restaurants-and-bars design §1).
    /// Local frame: origin at the centre of the full footprint, front +Z. The building sits at the back, the terrace
    /// (if any) in front of it at +Z, both centred on the X axis. Seat counts are provisional.
    /// </summary>
    public readonly struct VenueDesign : IEquatable<VenueDesign>
    {
        public VenueDesign(string id, VenueKind kind, VenuePlacementClass placementClass, string name, float2 buildingSize,
            float terraceWidth, float terraceDepth, int indoorPlaces, int terracePlaces)
        {
            Id = id;
            Kind = kind;
            PlacementClass = placementClass;
            Name = name;
            BuildingSize = buildingSize;
            TerraceWidth = terraceWidth;
            TerraceDepth = terraceDepth;
            IndoorPlaces = indoorPlaces;
            TerracePlaces = terracePlaces;
        }

        /// <summary>Stable id, <c>venue.{kind}.{name}</c>; never changes between game versions.</summary>
        public string Id { get; }

        public VenueKind Kind { get; }

        public VenuePlacementClass PlacementClass { get; }

        /// <summary>The player-facing name.</summary>
        public string Name { get; }

        /// <summary>Building width (local X) × depth (local Z) in metres, without roof overhangs.</summary>
        public float2 BuildingSize { get; }

        /// <summary>Terrace width along local X in metres; 0 without a terrace.</summary>
        public float TerraceWidth { get; }

        /// <summary>Terrace depth along local Z in metres; 0 = no terrace.</summary>
        public float TerraceDepth { get; }

        /// <summary>Guests held indoors (provisional; the economy change owns the final values).</summary>
        public int IndoorPlaces { get; }

        /// <summary>Guests held on the terrace; 0 without a terrace (provisional).</summary>
        public int TerracePlaces { get; }

        public bool HasTerrace => TerraceDepth > 0f;

        /// <summary>The night-light rule this design follows (mountain venue, valley dancing or valley venue).</summary>
        public Lighting.NightLightClass LightClass => Lighting.NightLightRules.ClassOf(this);

        /// <summary>Building and terrace together: the wider of the two × the sum of their depths.</summary>
        public float2 FullFootprint => new float2(math.max(BuildingSize.x, TerraceWidth), BuildingSize.y + TerraceDepth);

        /// <summary>Centre of the building rectangle in the local frame.</summary>
        public float2 BuildingCentre => new float2(0f, (BuildingSize.y - FullFootprint.y) * 0.5f);

        /// <summary>Centre of the terrace rectangle in the local frame (in front of the building).</summary>
        public float2 TerraceCentre => new float2(0f, FullFootprint.y * 0.5f - TerraceDepth * 0.5f);

        /// <summary>Terrace width × depth.</summary>
        public float2 TerraceSize => new float2(TerraceWidth, TerraceDepth);

        public bool Equals(VenueDesign other) => Id == other.Id;

        public override bool Equals(object obj) => obj is VenueDesign other && Equals(other);

        public override int GetHashCode() => Id != null ? Id.GetHashCode() : 0;

        public override string ToString() => Id;
    }
}
