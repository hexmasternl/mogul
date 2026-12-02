using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Presentation.Lifts.Tow;
using Mogul.Simulation.Lifts.Tow;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Lifts
{
    /// <summary>
    /// Mogul ▸ Build tow lift prefabs (tow lifts task 4.5): a prefab per exported part in Content/Prefabs/Lifts/Tow,
    /// and the TowLiftPrefabSet with the station prefabs and the pole and carrier meshes per type.
    /// </summary>
    public static class TowLiftPrefabBuilder
    {
        public const string ModelFolder = ModelImport.ModelsFolder + "Lifts/Tow/";
        public const string PrefabFolder = "Assets/Mogul/Content/Prefabs/Lifts/Tow/";
        public const string SetPath = PrefabFolder + "TowLiftPrefabSet.asset";
        public const string CableMaterialPath = ModelImport.MaterialsFolder + "MogulCable.mat";

        /// <summary>Blender kit name per type id (art/blender/lifts/tow/tow_kit.py TYPES).</summary>
        public static readonly (string TypeId, string Kit)[] Types =
        {
            (TowLiftCatalogue.ButtonId, "Button"),
            (TowLiftCatalogue.TBarId, "TBar"),
        };

        public static readonly string[] Parts =
        {
            "BaseStation", "TopStation", "Bullwheel", "PoleFoundation", "PoleMast", "PoleHead",
            "CarrierHead", "CarrierRod", "CarrierEnd", "CarrierEmpty", "CarrierRidden",
        };

        public static string ModelPath(string kit, string part) => $"{ModelFolder}TowLift_{kit}_{part}.fbx";

        public static string PrefabPath(string kit, string part) => $"{PrefabFolder}TowLift_{kit}_{part}.prefab";

        public static string MeshName(string kit, string part, int lod) => $"TowLift_{kit}_{part}_LOD{lod}";

        /// <summary>The LOD mesh of a part from its FBX.</summary>
        public static Mesh LoadMesh(string kit, string part, int lod) =>
            AssetDatabase.LoadAllAssetsAtPath(ModelPath(kit, part)).OfType<Mesh>().FirstOrDefault(m => m.name == MeshName(kit, part, lod));

        /// <summary>The dark cable material on Mogul/Cable (created if missing).</summary>
        public static Material EnsureCableMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(CableMaterialPath);
            if (material != null)
            {
                return material;
            }

            material = new Material(Shader.Find("Mogul/Cable")) { name = "MogulCable" };
            AssetDatabase.CreateAsset(material, CableMaterialPath);
            return material;
        }

        [MenuItem("Mogul/Build tow lift prefabs")]
        public static void Build()
        {
            Directory.CreateDirectory(PrefabFolder);
            var kits = new List<TowLiftPrefabSet.Kit>();
            foreach (var (typeId, kit) in Types)
            {
                var prefabs = new Dictionary<string, GameObject>();
                foreach (var part in Parts)
                {
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(kit, part));
                    if (model == null)
                    {
                        throw new FileNotFoundException("Export the tow lift kit first (art/blender/lifts/tow/build_tow.py).", ModelPath(kit, part));
                    }

                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                    instance.name = $"TowLift_{kit}_{part}";
                    prefabs[part] = PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath(kit, part));
                    Object.DestroyImmediate(instance);
                }

                Mesh[] Lods(string part) => Enumerable.Range(0, TowLiftPrefabSet.LodCount).Select(l => LoadMesh(kit, part, l)).ToArray();
                kits.Add(new TowLiftPrefabSet.Kit
                {
                    TypeId = typeId,
                    BaseStation = prefabs["BaseStation"],
                    TopStation = prefabs["TopStation"],
                    Bullwheel = prefabs["Bullwheel"],
                    PoleFoundation = Lods("PoleFoundation"),
                    PoleMast = Lods("PoleMast"),
                    PoleHead = Lods("PoleHead"),
                    CarrierHead = Lods("CarrierHead"),
                    CarrierRod = Lods("CarrierRod"),
                    CarrierEnd = Lods("CarrierEnd"),
                    CarrierEmpty = Lods("CarrierEmpty"),
                });
            }

            var set = AssetDatabase.LoadAssetAtPath<TowLiftPrefabSet>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<TowLiftPrefabSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }

            set.Kits = kits.ToArray();
            set.Palette = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.PaletteMaterialPath);
            set.Cable = EnsureCableMaterial();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TowLifts] {kits.Count} kits, {kits.Count * Parts.Length} prefabs in {PrefabFolder}");
        }
    }
}
