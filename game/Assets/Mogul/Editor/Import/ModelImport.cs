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
        }

        private void OnPreprocessTexture()
        {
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
    }
}
