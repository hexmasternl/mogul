using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace Mogul.Simulation.Services.SkiSchool
{
    /// <summary>The two ski school items (ski-school-catalogue spec).</summary>
    public enum SkiSchoolItemKind
    {
        SkiGarden,
        SkiSchool,
    }

    /// <summary>One ski school item: game rules only, no link to models or prefabs.</summary>
    public readonly struct SkiSchoolItem : IEquatable<SkiSchoolItem>
    {
        public SkiSchoolItem(string id, SkiSchoolItemKind kind, string name, float2 footprintM, int storeys)
        {
            Id = id;
            Kind = kind;
            Name = name;
            FootprintM = footprintM;
            Storeys = storeys;
        }

        /// <summary>Stable id, e.g. <c>service.ski-garden</c>; never changes between game versions.</summary>
        public string Id { get; }

        public SkiSchoolItemKind Kind { get; }

        /// <summary>The player-facing name.</summary>
        public string Name { get; }

        /// <summary>Width along the local X × length along the local Z in metres (the garden's long axis, uphill, is +Z).</summary>
        public float2 FootprintM { get; }

        /// <summary>Storeys of the building; 0 for the garden.</summary>
        public int Storeys { get; }

        public bool Equals(SkiSchoolItem other) => Id == other.Id;

        public override bool Equals(object obj) => obj is SkiSchoolItem other && Equals(other);

        public override int GetHashCode() => Id != null ? Id.GetHashCode() : 0;

        public override string ToString() => Id;
    }

    /// <summary>
    /// The ski garden and the ski school (assets-ski-school design §1). Every number the placement, the instructors,
    /// the views and the docs use is a constant here, so they all pin the same values.
    /// </summary>
    public static class SkiSchoolCatalogue
    {
        public const string SkiGardenId = "service.ski-garden";
        public const string SkiSchoolId = "service.ski-school";

        // Ski garden: 40 m long (local +Z, uphill) × 20 m wide (local X).
        public const float GardenLengthM = 40f;
        public const float GardenWidthM = 20f;

        /// <summary>The conveyor (magic carpet) runs along the local −X side inside the netting.</summary>
        public const float ConveyorLengthM = 30f;

        public const float ConveyorWidthM = 1f;

        /// <summary>Distance from the garden's bottom (−Z) edge to the conveyor's bottom end.</summary>
        public const float ConveyorStartFromBottomM = 5f;

        /// <summary>Clearance between the netting on the −X side and the conveyor's edge.</summary>
        public const float ConveyorSideClearanceM = 1f;

        public const int GardenBoards = 5;

        /// <summary>Steepest ground gradient (rise over run) anywhere under the garden: 30 %, about 16.7°.</summary>
        public const float GardenMaxGradient = 0.30f;

        // Ski school: a two-storey building of 16 × 10 m.
        public const float SchoolWidthM = 16f;
        public const float SchoolDepthM = 10f;
        public const int SchoolStoreys = 2;
        public const int InstructorsAtStart = 3;
        public const int MinInstructors = 3;
        public const int MaxInstructors = 10;
        public const float SchoolMaxSteepnessDegrees = 10f;
        public const float SchoolMaxReliefM = 2f;

        public static readonly SkiSchoolItem GardenItem =
            new SkiSchoolItem(SkiGardenId, SkiSchoolItemKind.SkiGarden, "Ski garden", new float2(GardenWidthM, GardenLengthM), 0);

        public static readonly SkiSchoolItem SchoolItem =
            new SkiSchoolItem(SkiSchoolId, SkiSchoolItemKind.SkiSchool, "Ski school", new float2(SchoolWidthM, SchoolDepthM), SchoolStoreys);

        private static readonly SkiSchoolItem[] Items = { GardenItem, SchoolItem };

        /// <summary>Both items, in catalogue order: Ski garden, Ski school.</summary>
        public static IReadOnlyList<SkiSchoolItem> All => Items;

        /// <summary>The conveyor's centre line in the garden frame: from its bottom end (−Z) to its top end.</summary>
        public static float2 ConveyorBottomLocal =>
            new float2(-GardenWidthM * 0.5f + ConveyorSideClearanceM + ConveyorWidthM * 0.5f, -GardenLengthM * 0.5f + ConveyorStartFromBottomM);

        public static float2 ConveyorTopLocal => ConveyorBottomLocal + new float2(0f, ConveyorLengthM);

        public static SkiSchoolItem Get(string id) =>
            TryGet(id, out var item) ? item : throw new KeyNotFoundException($"No ski school item '{id}'.");

        public static bool TryGet(string id, out SkiSchoolItem item)
        {
            foreach (var i in Items)
            {
                if (i.Id == id)
                {
                    item = i;
                    return true;
                }
            }

            item = default;
            return false;
        }
    }
}
