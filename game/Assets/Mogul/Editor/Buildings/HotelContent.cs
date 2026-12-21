using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Presentation.Buildings.Hotels;
using Mogul.Simulation.Accommodation.Hotels;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Buildings
{
    /// <summary>
    /// Hotel content (design §3, task 5.5): the FBX kit exports in Models/Buildings/Hotels and the
    /// <see cref="HotelKitSet"/> asset that maps variant × module × piece × LOD to their meshes.
    /// </summary>
    public static class HotelContent
    {
        public const string ModelsFolder = "Assets/Mogul/Content/Models/Buildings/Hotels/";
        public const string PrefabsFolder = "Assets/Mogul/Content/Prefabs/Buildings/Hotels/";
        public const string KitSetPath = PrefabsFolder + "HotelKitSet.asset";

        public static string ModelPath(HotelVariant variant, HotelKitModule module) => $"{ModelsFolder}Hotel_{variant}_{module}.fbx";

        public static string PieceName(HotelVariant variant, HotelKitModule module, HotelPiece piece, int lod) =>
            $"Hotel_{variant}_{module}_{piece}_{lod}";

        /// <summary>Builds the kit set in batch mode: <c>-executeMethod Mogul.Editor.Buildings.HotelContent.BuildKitSetBatch</c>.</summary>
        public static void BuildKitSetBatch()
        {
            AssetDatabase.Refresh();
            BuildKitSet();
        }

        [MenuItem("Mogul/Hotels/Build kit set")]
        public static HotelKitSet BuildKitSet()
        {
            BuildingContent.EnsureRoofMaterials();
            BuildingContent.EnsureRoofDetailMaterials();
            var set = AssetDatabase.LoadAssetAtPath<HotelKitSet>(KitSetPath);
            if (set == null)
            {
                System.IO.Directory.CreateDirectory(PrefabsFolder);
                set = ScriptableObject.CreateInstance<HotelKitSet>();
                AssetDatabase.CreateAsset(set, KitSetPath);
            }

            var entries = new List<HotelKitSet.Entry>();
            foreach (HotelVariant variant in System.Enum.GetValues(typeof(HotelVariant)))
            {
                foreach (HotelKitModule module in System.Enum.GetValues(typeof(HotelKitModule)))
                {
                    var path = ModelPath(variant, module);
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (model == null)
                    {
                        throw new System.InvalidOperationException("Missing hotel model " + path);
                    }

                    for (var lod = 0; lod < HotelKitSet.Lods; lod++)
                    {
                        foreach (var piece in HotelKitSet.PiecesAt(lod))
                        {
                            var name = PieceName(variant, module, piece, lod);
                            var renderer = model.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == name);
                            if (renderer == null)
                            {
                                throw new System.InvalidOperationException($"{path} has no {name}");
                            }

                            entries.Add(new HotelKitSet.Entry
                            {
                                Variant = variant,
                                Module = module,
                                Piece = piece,
                                Lod = lod,
                                Mesh = renderer.GetComponent<MeshFilter>().sharedMesh,
                                RoofSubmeshes = renderer.sharedMaterials.Select(m => m != null && m.name.StartsWith("BuildingRoof")).ToArray(),
                            });
                        }
                    }
                }
            }

            set.Entries = entries.ToArray();
            // Converted kit (game-art-detail-hotels D6): the detail palette and the detail roof levels.
            set.Palette = ModelImport.EnsurePaletteDetailMaterial();
            set.RoofMaterials = BuildingContent.LoadRoofMaterials(true);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hotels] Kit set with {entries.Count} meshes at {KitSetPath}");
            return set;
        }
    }
}
