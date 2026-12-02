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
            model.isReadable = false;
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
        }

        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(NatureFolder) || !root.TryGetComponent<LODGroup>(out var group))
            {
                return;
            }

            var lods = group.GetLODs();
            var heights = lods.Length == RockLodHeights.Length ? RockLodHeights : NatureLodHeights;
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
            AssetDatabase.CreateAsset(material, ImpostorMaterialPath);
            AssetDatabase.SaveAssets();
            return material;
        }

        /// <summary>
        /// Creates the impostor material, re-imports the nature models so they pick it up, and saves one
        /// LODGroup prefab per model in Content/Prefabs/Nature (the terrain uses these as tree prototypes).
        /// </summary>
        [MenuItem("Mogul/Build nature prefabs")]
        public static void BuildNaturePrefabs()
        {
            EnsurePaletteMaterial();
            EnsureImpostorMaterial();
            System.IO.Directory.CreateDirectory(NaturePrefabFolder);
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { NatureFolder.TrimEnd('/') }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.SaveAsPrefabAsset(instance, NaturePrefabFolder + model.name + ".prefab");
                Object.DestroyImmediate(instance);
            }

            AssetDatabase.SaveAssets();
        }
    }
}
