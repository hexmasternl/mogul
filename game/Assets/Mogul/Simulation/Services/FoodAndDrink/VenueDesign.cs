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

    /// <summary>
    /// Where a design may stand: valley designs in the valley on a plinth, mountain designs anywhere on poles, slopeside
    /// designs on poles next to a slope that runs to the valley (game-play-food-drink-catalogue-expansion design §1, §6).
    /// </summary>
    public enum VenuePlacementClass
    {
        Valley,
        Mountain,
        Slopeside,
    }

    /// <summary>The build tool tab a design is offered under; legacy designs have <see cref="None"/>.</summary>
    public enum VenueBuildGroup
    {
        None,
        Restaurants,
        BarsAndClubs,
        Mountain,
    }

    /// <summary>A front terrace extends the footprint at the front; a wrap-around terrace is a ring on all four sides.</summary>
    public enum VenueTerraceShape
    {
        None,
        Front,
        WrapAround,
    }

    /// <summary>
    /// One food and drink design: game rules only, no link to models or prefabs (assets-restaurants-and-bars design §1,
    /// game-play-food-drink-catalogue-expansion design §1). Local frame: origin at the centre of the full footprint,
    /// front +Z. With a front terrace the building sits at the back and the terrace in front of it at +Z; with a
    /// wrap-around terrace the building sits in the middle of a ring of <see cref="TerraceRingWidth"/> on every side.
    /// </summary>
    public readonly struct VenueDesign : IEquatable<VenueDesign>
    {
        public VenueDesign(string id, VenueKind kind, VenuePlacementClass placementClass, string name, float2 buildingSize,
            float terraceWidth, float terraceDepth, int indoorPlaces, int terracePlaces)
            : this(id, kind, placementClass, VenueBuildGroup.None, false, name, buildingSize,
                terraceDepth > 0f ? VenueTerraceShape.Front : VenueTerraceShape.None, terraceWidth, terraceDepth, indoorPlaces,
                terracePlaces)
        {
        }

        /// <param name="terraceWidth">Front terrace: its width along X. Wrap-around: the ring width.</param>
        /// <param name="terraceDepth">Front terrace: its depth along Z. Wrap-around: the ring width.</param>
        public VenueDesign(string id, VenueKind kind, VenuePlacementClass placementClass, VenueBuildGroup group, bool legacy,
            string name, float2 buildingSize, VenueTerraceShape terraceShape, float terraceWidth, float terraceDepth,
            int indoorPlaces, int terracePlaces)
        {
            Id = id;
            Kind = kind;
            PlacementClass = placementClass;
            BuildGroup = legacy ? VenueBuildGroup.None : group;
            IsLegacy = legacy;
            Name = name;
            BuildingSize = buildingSize;
            TerraceShape = terraceShape;
            TerraceWidth = terraceShape == VenueTerraceShape.None ? 0f : terraceWidth;
            TerraceDepth = terraceShape == VenueTerraceShape.None ? 0f : terraceDepth;
            IndoorPlaces = indoorPlaces;
            TerracePlaces = terracePlaces;
        }

        /// <summary>Stable id, <c>venue.{kind}.{name}</c>; never changes between game versions.</summary>
        public string Id { get; }

        public VenueKind Kind { get; }

        public VenuePlacementClass PlacementClass { get; }

        /// <summary>The build tool tab; <see cref="VenueBuildGroup.None"/> for legacy designs.</summary>
        public VenueBuildGroup BuildGroup { get; }

        /// <summary>A legacy design stays in the catalogue and in saves but is not offered for building.</summary>
        public bool IsLegacy { get; }

        /// <summary>True for every design the build tool offers.</summary>
        public bool IsBuildable => !IsLegacy;

        /// <summary>The player-facing name.</summary>
        public string Name { get; }

        /// <summary>Building width (local X) × depth (local Z) in metres, without roof overhangs.</summary>
        public float2 BuildingSize { get; }

        public VenueTerraceShape TerraceShape { get; }

        /// <summary>Front terrace: width along local X in metres. Wrap-around: the ring width. 0 without a terrace.</summary>
        public float TerraceWidth { get; }

        /// <summary>Front terrace: depth along local Z in metres. Wrap-around: the ring width. 0 = no terrace.</summary>
        public float TerraceDepth { get; }

        /// <summary>The ring width of a wrap-around terrace; 0 otherwise.</summary>
        public float TerraceRingWidth => TerraceShape == VenueTerraceShape.WrapAround ? TerraceDepth : 0f;

        /// <summary>Guests held indoors; part of the venue's capacity.</summary>
        public int IndoorPlaces { get; }

        /// <summary>Guests held on the terrace; 0 without a terrace.</summary>
        public int TerracePlaces { get; }

        /// <summary>Indoor and terrace places together: the venue's capacity.</summary>
        public int Capacity => IndoorPlaces + TerracePlaces;

        /// <summary>The night-light rule this design follows (mountain venue, valley dancing or valley venue).</summary>
        public Lighting.NightLightClass LightClass => Lighting.NightLightRules.ClassOf(this);

        public bool HasTerrace => TerraceShape != VenueTerraceShape.None && TerraceDepth > 0f;

        /// <summary>
        /// Building and terrace together. Front: the wider of the two × the sum of their depths. Wrap-around: the
        /// building plus twice the ring width in both directions.
        /// </summary>
        public float2 FullFootprint =>
            TerraceShape == VenueTerraceShape.WrapAround
                ? BuildingSize + 2f * TerraceRingWidth
                : new float2(math.max(BuildingSize.x, TerraceWidth), BuildingSize.y + TerraceDepth);

        /// <summary>Centre of the building rectangle in the local frame.</summary>
        public float2 BuildingCentre =>
            TerraceShape == VenueTerraceShape.WrapAround ? float2.zero : new float2(0f, (BuildingSize.y - FullFootprint.y) * 0.5f);

        /// <summary>
        /// Centre of the terrace rectangle in the local frame: in front of the building for a front terrace, the
        /// footprint centre for a wrap-around terrace (whose outer rectangle is the full footprint).
        /// </summary>
        public float2 TerraceCentre =>
            TerraceShape == VenueTerraceShape.WrapAround ? float2.zero : new float2(0f, FullFootprint.y * 0.5f - TerraceDepth * 0.5f);

        /// <summary>Front terrace: width × depth. Wrap-around: the outer rectangle of the ring (the full footprint).</summary>
        public float2 TerraceSize => TerraceShape == VenueTerraceShape.WrapAround ? FullFootprint : new float2(TerraceWidth, TerraceDepth);

        /// <summary>True when the local point (x, z) lies on the terrace deck (inside the footprint, outside the building).</summary>
        public bool IsOnTerrace(float2 local)
        {
            if (!HasTerrace)
            {
                return false;
            }

            var tc = TerraceCentre;
            var th = TerraceSize * 0.5f;
            if (math.abs(local.x - tc.x) > th.x || math.abs(local.y - tc.y) > th.y)
            {
                return false;
            }

            var bc = BuildingCentre;
            var bh = BuildingSize * 0.5f;
            return math.abs(local.x - bc.x) > bh.x || math.abs(local.y - bc.y) > bh.y;
        }

        public bool Equals(VenueDesign other) => Id == other.Id;

        public override bool Equals(object obj) => obj is VenueDesign other && Equals(other);

        public override int GetHashCode() => Id != null ? Id.GetHashCode() : 0;

        public override string ToString() => Id;
    }
}
