using System;
using Mogul.Simulation.Infrastructure;
using UnityEngine;

namespace Mogul.Presentation.Infrastructure
{
    /// <summary>
    /// The visitor cars, their roof loads and the shuttle bus (game-art-detail-cars-buses task 5.1): the meshes of the
    /// Blender models in Content/Models/Vehicles (art/blender/vehicles/build_road_vehicles.py) per level of detail, the
    /// light lenses of each level as their own mesh, and the shared palette detail material they are all drawn with.
    /// Filled by CarMeshSetBuilder; loaded from Resources, so the presenter needs no scene wiring.
    /// </summary>
    [CreateAssetMenu(menuName = "Mogul/Car mesh set", fileName = "CarMeshSet")]
    public sealed class CarMeshSet : ScriptableObject
    {
        public const string ResourcePath = "CarMeshSet";

        [Serializable]
        public struct Model
        {
            /// <summary>The body per level (LOD0, LOD1 and, except roof loads, LOD2).</summary>
            public Mesh[] Body;

            /// <summary>The light lenses per level (head, tail and the bus's destination board); none on roof loads.</summary>
            public Mesh[] Lamps;

            public int Levels => Body?.Length ?? 0;

            public Mesh Of(int lod) => Levels == 0 ? null : Body[Mathf.Clamp(lod, 0, Levels - 1)];

            public Mesh LampsOf(int lod) => Lamps == null || Lamps.Length == 0 ? null : Lamps[Mathf.Clamp(lod, 0, Lamps.Length - 1)];

            public bool IsComplete
            {
                get
                {
                    if (Levels == 0)
                    {
                        return false;
                    }

                    foreach (var mesh in Body)
                    {
                        if (mesh == null)
                        {
                            return false;
                        }
                    }

                    return true;
                }
            }
        }

        public Model Hatchback;
        public Model Estate;
        public Model Van;
        public Model RoofBox;
        public Model SkiRack;
        public Model Bus;

        /// <summary>The shared palette detail material (MogulPaletteDetail, instancing on).</summary>
        public Material Detail;

        private static CarMeshSet _loaded;

        /// <summary>The set under Resources, or null when it has not been built.</summary>
        public static CarMeshSet Load() => _loaded != null ? _loaded : _loaded = Resources.Load<CarMeshSet>(ResourcePath);

        public Model Car(CarModel model) => model switch
        {
            CarModel.Hatchback => Hatchback,
            CarModel.Estate => Estate,
            _ => Van,
        };

        public Model Load(RoofLoad load) => load == RoofLoad.Box ? RoofBox : SkiRack;

        public bool IsComplete => Hatchback.IsComplete && Estate.IsComplete && Van.IsComplete && RoofBox.IsComplete && SkiRack.IsComplete
                                  && Bus.IsComplete && Detail != null;
    }
}
