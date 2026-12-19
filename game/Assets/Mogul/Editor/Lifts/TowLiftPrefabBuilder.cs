using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mogul.Editor.Import;
using Mogul.Presentation.Lifts;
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
        public const string GhostMaterialPath = ModelImport.MaterialsFolder + "MogulGhost.mat";
        public const string GhostInvalidMaterialPath = ModelImport.MaterialsFolder + "MogulGhostInvalid.mat";
        public const string MarkerMaterialPath = ModelImport.MaterialsFolder + "MogulMarker.mat";

        /// <summary>The design system's invalid colour (UI/Tokens/mogul-tokens.uss --color-invalid), at the ghost opacity.</summary>
        public static readonly Color InvalidColour = new Color(0xc4 / 255f, 0x2b / 255f, 0x1c / 255f, 1f);

        /// <summary>Preview opacity (design §7: 60%).</summary>
        public const float GhostAlpha = 0.6f;

        /// <summary>URP Lit over the palette, transparent at <see cref="GhostAlpha"/>, tinted by <paramref name="tint"/>.</summary>
        public static Material EnsureGhostMaterial(string path, string name, Color tint)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ModelImport.PaletteTexturePath));
            material.SetColor("_BaseColor", new Color(tint.r, tint.g, tint.b, GhostAlpha));
            material.SetFloat("_Smoothness", 0.1f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>URP Unlit marker; each ring or warning sign sets its own colour.</summary>
        public static Material EnsureMarkerMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MarkerMaterialPath);
            if (material != null)
            {
                return material;
            }

            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "MogulMarker" };
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Cull", 0f);
            AssetDatabase.CreateAsset(material, MarkerMaterialPath);
            return material;
        }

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

        /// <summary>The name part of a station's Heavy snow objects (TowLift_{Kit}_{Station}_SnowCap_LOD0/1).</summary>
        public const string SnowCapMarker = "_SnowCap_";

        /// <summary>The name part of the base station's sign number mesh (TowLift_{Kit}_BaseStation_Sign_LOD0).</summary>
        public const string SignMarker = "_Sign_";

        /// <summary>
        /// The buildings' snow-level switch on a station (design D6): the hut roof follows the detail roof level and
        /// the Heavy cap objects are active only at Heavy (off at the start of a game, Moderate).
        /// </summary>
        internal static void AddSnowSwitch(GameObject station)
        {
            var renderers = station.GetComponentsInChildren<Renderer>(true);
            var caps = renderers.Where(r => r.name.Contains(SnowCapMarker)).ToArray();
            foreach (var cap in caps)
            {
                cap.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var bodies = renderers.Where(r => !r.name.Contains(SnowCapMarker) && !r.name.Contains(SignMarker)).ToArray();
            var view = station.AddComponent<LiftStationSnowView>();
            view.Configure(Buildings.BuildingContent.LoadRoofMaterials(true), bodies, caps.Select(c => c.gameObject).ToArray());
            view.SetSnowLevel(Simulation.Snow.BuildingSnowLevel.Moderate);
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
                    if (part is "BaseStation" or "TopStation")
                    {
                        AddSnowSwitch(instance);
                    }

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
            // The detailed models (game-art-detail-tow-lifts 4.1) carry the Detail UV and the AO colour: the merged
            // poles and the instanced carriers draw with the shared detail material.
            set.Palette = ModelImport.EnsurePaletteDetailMaterial();
            set.Cable = EnsureCableMaterial();
            set.Ghost = EnsureGhostMaterial(GhostMaterialPath, "MogulGhost", Color.white);
            set.GhostInvalid = EnsureGhostMaterial(GhostInvalidMaterialPath, "MogulGhostInvalid", InvalidColour);
            set.Marker = EnsureMarkerMaterial();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TowLifts] {kits.Count} kits, {kits.Count * Parts.Length} prefabs in {PrefabFolder}");
        }
    }
}
