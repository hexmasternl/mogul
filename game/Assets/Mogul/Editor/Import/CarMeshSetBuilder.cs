using System.IO;
using System.Linq;
using Mogul.Presentation.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Import
{
    /// <summary>
    /// Fills <see cref="CarMeshSet"/> (game-art-detail-cars-buses task 5.1) from the FBX files of
    /// art/blender/vehicles/build_road_vehicles.py in Content/Models/Vehicles: per model the body and light-lens meshes
    /// of every level, and the shared palette detail material. Menu <b>Mogul ▸ Content ▸ Build Car Mesh Set</b>, or
    /// <c>-executeMethod Mogul.Editor.Import.CarMeshSetBuilder.Build</c>.
    /// </summary>
    public static class CarMeshSetBuilder
    {
        public const string ModelFolder = ModelImport.ModelsFolder + "Vehicles/";
        public const string AssetPath = "Assets/Mogul/Content/Resources/" + CarMeshSet.ResourcePath + ".asset";

        [MenuItem("Mogul/Content/Build Car Mesh Set")]
        public static void Build()
        {
            var set = AssetDatabase.LoadAssetAtPath<CarMeshSet>(AssetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<CarMeshSet>();
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPath)!);
                AssetDatabase.CreateAsset(set, AssetPath);
            }

            set.Hatchback = Model("Vehicle_Car_Hatchback", 3);
            set.Estate = Model("Vehicle_Car_Estate", 3);
            set.Van = Model("Vehicle_Car_Van", 3);
            set.RoofBox = Model("Vehicle_CarRoofBox", 2);
            set.SkiRack = Model("Vehicle_CarSkiRack", 2);
            set.Bus = Model("Vehicle_ShuttleBus", 3);
            set.Detail = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.DetailMaterialPath);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CarMeshSet] built: complete {set.IsComplete}");
        }

        public static CarMeshSet.Model Model(string name, int levels)
        {
            var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelFolder + name + ".fbx").OfType<Mesh>().ToArray();
            Mesh Find(string suffix) => meshes.FirstOrDefault(m => m.name == name + suffix);
            var model = new CarMeshSet.Model { Body = new Mesh[levels], Lamps = new Mesh[0] };
            for (var lod = 0; lod < levels; lod++)
            {
                model.Body[lod] = Find("_LOD" + lod);
            }

            if (Find("_Lamps_LOD0") != null)
            {
                model.Lamps = Enumerable.Range(0, levels).Select(lod => Find("_Lamps_LOD" + lod)).ToArray();
            }

            return model;
        }
    }
}
