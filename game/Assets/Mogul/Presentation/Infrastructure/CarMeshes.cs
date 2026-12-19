using Mogul.Simulation.Infrastructure;
using Unity.Mathematics;
using UnityEngine;

namespace Mogul.Presentation.Infrastructure
{
    /// <summary>What a car carries on its roof (game-art-detail-cars-buses design D7).</summary>
    public enum RoofLoad
    {
        None = 0,
        Box = 1,
        Rack = 2,
    }

    /// <summary>
    /// The car and bus meshes (game-art-detail-cars-buses tasks 5.1, 5.4, design D7, D9): the imported models of
    /// <see cref="CarMeshSet"/> per <see cref="CarModel"/> and level of detail (origin on the ground at the centre of
    /// the footprint, facing +Z), the sizes the game relies on, the roof load of a car and the level chosen by distance.
    /// </summary>
    public static class CarMeshes
    {
        /// <summary>Levels of detail of cars and buses (roof loads have two).</summary>
        public const int Levels = 3;

        /// <summary>LOD1 from this camera distance (m, design D9).</summary>
        public const float Lod1From = 80f;

        /// <summary>LOD2 from this camera distance (m; design D9 said 250 m, moved closer by the 6.3 measurement).</summary>
        public const float Lod2From = 200f;

        /// <summary>A car at a level's edge keeps its level until it is this much past it (m), so it does not flicker.</summary>
        public const float Hysteresis = 5f;

        /// <summary>The body of <paramref name="model"/> at <paramref name="lod"/>, or null when the set is not built.</summary>
        public static Mesh Of(CarModel model, int lod = 0) => CarMeshSet.Load()?.Car(model).Of(lod);

        /// <summary>The light lenses of <paramref name="model"/> at <paramref name="lod"/>.</summary>
        public static Mesh LampsOf(CarModel model, int lod = 0) => CarMeshSet.Load()?.Car(model).LampsOf(lod);

        /// <summary>Length, width and roof height of <paramref name="model"/> in metres (x width, y height, z length).</summary>
        public static Vector3 SizeOf(CarModel model) => model switch
        {
            CarModel.Hatchback => new Vector3(1.75f, 1.5f, 3.9f),
            CarModel.Estate => new Vector3(1.8f, 1.5f, 4.7f),
            _ => new Vector3(2.0f, 2.4f, 5.4f),
        };

        /// <summary>The shuttle bus's width, roof height (with the air-conditioning hood) and length (m).</summary>
        public static readonly Vector3 BusSize = new Vector3(2.5f, 3.2f, 12f);

        /// <summary>Where a roof load stands: the top of the roof (m over the car's origin).</summary>
        public static float RoofHeightOf(CarModel model) => SizeOf(model).y;

        /// <summary>
        /// The roof load of a car from its id (design D7: <c>hash(id) mod 10</c>: 0-4 none, 5-7 a roof box, 8-9 a ski
        /// rack; a Van carries a box or nothing). Stable for a car over its stay and across saves, and never saved.
        /// </summary>
        public static RoofLoad RoofLoadOf(int carId, CarModel model)
        {
            var draw = math.hash(new int2(carId, 0x4f0f)) % 10u;
            if (draw < 5u)
            {
                return RoofLoad.None;
            }

            if (draw < 8u)
            {
                return RoofLoad.Box;
            }

            return model == CarModel.Van ? RoofLoad.None : RoofLoad.Rack;
        }

        /// <summary>The level for a camera <paramref name="distance"/>, keeping <paramref name="current"/> within the hysteresis.</summary>
        public static int LodFor(float distance, int current = -1)
        {
            var lod = distance < Lod1From ? 0 : distance < Lod2From ? 1 : 2;
            if (current < 0 || current == lod)
            {
                return lod;
            }

            // Only switch once the distance is past the edge between the two levels by the hysteresis.
            var edge = math.min(current, lod) == 0 ? Lod1From : Lod2From;
            return math.abs(distance - edge) < Hysteresis && math.abs(current - lod) == 1 ? current : lod;
        }
    }
}
