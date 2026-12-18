using Mogul.Simulation.Buildings;
using Mogul.Simulation.Structures;

namespace Mogul.Simulation.Demolition
{
    /// <summary>A building or parking lot moved (game-play-demolish-move-structures design §6, §8): its old and new footprint and floor.</summary>
    public readonly struct StructureMove
    {
        public StructureMove(StructureRef structure, BuildingFootprint from, BuildingFootprint to, float floorFrom, float floorTo)
        {
            Structure = structure;
            From = from;
            To = to;
            FloorFrom = floorFrom;
            FloorTo = floorTo;
        }

        public StructureRef Structure { get; }

        public BuildingFootprint From { get; }

        public BuildingFootprint To { get; }

        public float FloorFrom { get; }

        public float FloorTo { get; }
    }
}
