using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Mogul.Editor.Import
{
    /// <summary>
    /// Import rules for the Blender exports in Content/Models (art/blender/mogul_blender.py): metres at
    /// scale 1, no imported cameras or lights, and the "MogulPalette" material remapped to the shared
    /// palette material. Also keeps the palette texture crisp (point filtered, uncompressed).
    /// </summary>
    public sealed class ModelImport : AssetPostprocessor
    {
        public const string ModelsFolder = "Assets/Mogul/Content/Models/";
        public const string PaletteTexturePath = "Assets/Mogul/Content/Textures/MogulPalette.png";
        public const string PaletteMaterialPath = "Assets/Mogul/Content/Materials/MogulPalette.mat";
        public const string PaletteMaterialName = "MogulPalette";
        public const string ImpostorTexturePath = "Assets/Mogul/Content/Textures/TreeImpostors.png";
        public const string ImpostorMaterialPath = "Assets/Mogul/Content/Materials/MogulImpostor.mat";
        public const string ImpostorMaterialName = "MogulImpostor";
        public const string NatureFolder = ModelsFolder + "Nature/";
        public const string NaturePrefabFolder = "Assets/Mogul/Content/Prefabs/Nature/";
        public const string BuildingsFolder = ModelsFolder + "Buildings/";
        public const string BuildingPrefabFolder = "Assets/Mogul/Content/Prefabs/Buildings/";
        public const string LiftsFolder = ModelsFolder + "Lifts/";
        public const string HotelsFolder = BuildingsFolder + "Hotels/";
        public const string MaterialsFolder = "Assets/Mogul/Content/Materials/";

        /// <summary>Roof materials on Mogul/SnowLit, by Blender material name, with their base colour (palette).</summary>
        public static readonly (string Name, string Hex)[] RoofMaterials =
        {
            ("MogulRoofSlate", "3d4a57"),
            ("MogulRoofTimber", "5e3b1e"),
        };

        /// <summary>Standing snow on shack roofs at the start (SnowCoverage.ShackBaseSnow).</summary>
        public const float RoofBaseSnow = 0.5f;

        /// <summary>Buildings: LOD0 up close, LOD1 until culled (an 8 m hut at about 2.5 km).</summary>
        public static readonly float[] BuildingLodHeights = { 0.06f, 0.002f };

        /// <summary>Lift stations and parts: LOD0 up close, LOD1 until culled (a 7 m station at about 2 km).</summary>
        public static readonly float[] LiftLodHeights = { 0.05f, 0.002f };

        public static string RoofMaterialPath(string name) => MaterialsFolder + name + ".mat";

        /// <summary>The see-through chair cover material (detachable chairlifts), by Blender material name.</summary>
        public const string CoverMaterialName = "MogulCoverGlass";

        public const string CoverMaterialPath = MaterialsFolder + CoverMaterialName + ".mat";

        /// <summary>Smoked orange, partly see-through (sRGB, alpha).</summary>
        public static readonly Color CoverColour = new Color(0.78f, 0.36f, 0.1f, 0.42f);

        /// <summary>
        /// Screen-relative heights where each LOD hands over: full model up close, LOD1 in the middle
        /// distance, the crossed-quad impostor far away (a 15 m tree is about 0.02 of the screen at 400 m).
        /// </summary>
        public static readonly float[] NatureLodHeights = { 0.15f, 0.025f, 0.002f };

        /// <summary>
        /// Rocks have no impostor: LOD0 up close, then LOD1 until it is culled (a 2 m boulder at about 850 m).
        /// </summary>
        public static readonly float[] RockLodHeights = { 0.05f, 0.002f };

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ModelsFolder) || assetImporter is not ModelImporter model)
            {
                return;
            }

            model.globalScale = 1f;
            model.useFileScale = true;
            model.bakeAxisConversion = true;
            model.importCameras = false;
            model.importLights = false;
            model.importAnimation = false;
            model.importBlendShapes = false;
            // The lift view merges pole meshes and the hotel assembler merges kit pieces at run time.
            model.isReadable = assetPath.StartsWith(LiftsFolder) || assetPath.StartsWith(HotelsFolder);
            model.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            model.materialLocation = ModelImporterMaterialLocation.InPrefab;

            var palette = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
            if (palette != null)
            {
                model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), PaletteMaterialName), palette);
            }

            var impostor = AssetDatabase.LoadAssetAtPath<Material>(ImpostorMaterialPath);
            if (impostor != null)
            {
                model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), ImpostorMaterialName), impostor);
            }

            foreach (var (name, _) in RoofMaterials)
            {
                var roof = AssetDatabase.LoadAssetAtPath<Material>(RoofMaterialPath(name));
                if (roof != null)
                {
                    model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), roof);
                }
            }

            var cover = AssetDatabase.LoadAssetAtPath<Material>(CoverMaterialPath);
            if (cover != null)
            {
                model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), CoverMaterialName), cover);
            }

            // Apartment and hotel roofs import as the shared Moderate roof material; the building views swap the
            // level at run time.
            var buildingRoof = AssetDatabase.LoadAssetAtPath<Material>(
                Buildings.BuildingContent.RoofMaterialPath(Simulation.Snow.BuildingSnowLevel.Moderate));
            if (buildingRoof != null)
            {
                model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), Buildings.ApartmentContent.BlenderRoofMaterial), buildingRoof);
                model.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), Buildings.BuildingContent.BlenderRoofMaterial), buildingRoof);
            }
        }

        private void OnPostprocessModel(GameObject root)
        {
            var nature = assetPath.StartsWith(NatureFolder);
            var lifts = assetPath.StartsWith(LiftsFolder);
            if (!(nature || lifts || assetPath.StartsWith(BuildingsFolder)) || !root.TryGetComponent<LODGroup>(out var group))
            {
                return;
            }

            var lods = group.GetLODs();
            var heights = lifts ? LiftLodHeights : !nature ? BuildingLodHeights : lods.Length == RockLodHeights.Length ? RockLodHeights : NatureLodHeights;
            for (var i = 0; i < lods.Length && i < heights.Length; i++)
            {
                lods[i].screenRelativeTransitionHeight = heights[i];
            }

            group.SetLODs(lods);
        }

        private void OnPreprocessTexture()
        {
            if (assetPath == ImpostorTexturePath && assetImporter is TextureImporter atlas)
            {
                atlas.textureType = TextureImporterType.Default;
                atlas.sRGBTexture = true;
                atlas.alphaIsTransparency = true;
                atlas.mipmapEnabled = true;
                atlas.wrapMode = TextureWrapMode.Clamp;
                atlas.filterMode = FilterMode.Bilinear;
                return;
            }

            if (assetPath != PaletteTexturePath || assetImporter is not TextureImporter texture)
            {
                return;
            }

            texture.textureType = TextureImporterType.Default;
            texture.sRGBTexture = true;
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.mipmapEnabled = true;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
        }

        /// <summary>Creates the shared palette material (URP Lit over the palette) if it is missing.</summary>
        [MenuItem("Mogul/Create palette material")]
        public static Material EnsurePaletteMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(PaletteMaterialPath);
            if (existing != null)
            {
                return existing;
            }

            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = PaletteMaterialName };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteTexturePath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.1f);
            material.enableInstancing = true; // terrain trees batch only with instancing (task 9.1)
            AssetDatabase.CreateAsset(material, PaletteMaterialPath);
            AssetDatabase.SaveAssets();
            return material;
        }

        /// <summary>Creates the tree impostor material (URP Unlit, alpha-clipped, both faces) if it is missing.</summary>
        public static Material EnsureImpostorMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(ImpostorMaterialPath);
            if (existing != null)
            {
                return existing;
            }

            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = ImpostorMaterialName };
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ImpostorTexturePath));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", 0.5f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetFloat("_Cull", 0f);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, ImpostorMaterialPath);
            AssetDatabase.SaveAssets();
            return material;
        }

        /// <summary>
        /// Creates the chair cover material if it is missing: URP Lit, transparent (alpha blended, no depth write),
        /// both faces, low smoothness, no shadow caster pass, so the covers tint the view without casting shadows.
        /// </summary>
        public static Material EnsureCoverMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(CoverMaterialPath);
            if (existing != null)
            {
                return existing;
            }

            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = CoverMaterialName };
            material.SetColor("_BaseColor", CoverColour);
            material.SetFloat("_Smoothness", 0.25f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.enableInstancing = true;
            AssetDatabase.CreateAsset(material, CoverMaterialPath);
            AssetDatabase.SaveAssets();
            return material;
        }

        /// <summary>Creates the SnowLit roof materials (base colour, standing snow 0.5) if they are missing.</summary>
        public static void EnsureRoofMaterials()
        {
            foreach (var (name, hex) in RoofMaterials)
            {
                if (AssetDatabase.LoadAssetAtPath<Material>(RoofMaterialPath(name)) != null)
                {
                    continue;
                }

                ColorUtility.TryParseHtmlString("#" + hex, out var colour);
                var material = new Material(Shader.Find("Mogul/SnowLit")) { name = name };
                material.SetColor("_BaseColor", colour);
                material.SetFloat("_BaseSnow", RoofBaseSnow);
                material.enableInstancing = true;
                AssetDatabase.CreateAsset(material, RoofMaterialPath(name));
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Creates the shared materials, re-imports the nature and building models so they pick them up, and
        /// saves one LODGroup prefab per model in Content/Prefabs/{Nature,Buildings}. Trees and rocks are the
        /// terrain's tree prototypes; the shacks are placed as prefab instances.
        /// </summary>
        [MenuItem("Mogul/Build model prefabs")]
        public static void BuildModelPrefabs()
        {
            EnsurePaletteMaterial();
            EnsureImpostorMaterial();
            EnsureRoofMaterials();
            EnsureCoverMaterial();
            BuildPrefabs(NatureFolder, NaturePrefabFolder);
            BuildPrefabs(BuildingsFolder, BuildingPrefabFolder);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Kept for the earlier batch command line; builds every model prefab.</summary>
        public static void BuildNaturePrefabs() => BuildModelPrefabs();

        private static void BuildPrefabs(string modelFolder, string prefabFolder)
        {
            System.IO.Directory.CreateDirectory(prefabFolder);
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { modelFolder.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Substring(modelFolder.Length).Contains("/"))
                {
                    continue; // subfolders (Apartments, Lifts, ...) have their own prefab builders
                }

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.SaveAsPrefabAsset(instance, prefabFolder + model.name + ".prefab");
                Object.DestroyImmediate(instance);
            }
        }
    }
}
