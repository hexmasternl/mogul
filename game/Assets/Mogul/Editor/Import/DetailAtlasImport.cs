using System;
using System.IO;
using Mogul.Presentation.Detail;
using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Import
{
    /// <summary>
    /// Imports the detail atlas baked by <c>art/blender/detail_atlas.py</c> (game-art-detail-foundation design D3):
    /// each 4 x 4 sheet of 512 px cells becomes a 16-slice <see cref="Texture2DArray"/> (tint + smoothness linear,
    /// and a normal map), so every kind wraps and mipmaps on its own; <c>DetailKinds.json</c> becomes the
    /// <see cref="DetailKinds"/> asset.
    /// </summary>
    public sealed class DetailAtlasImport : AssetPostprocessor
    {
        public const string Folder = "Assets/Mogul/Content/Textures/";
        public const string TintPath = Folder + "DetailAtlas.png";
        public const string NormalPath = Folder + "DetailAtlasNormal.png";
        public const string KindsJsonPath = Folder + "DetailKinds.json";
        public const string KindsAssetPath = Folder + "DetailKinds.asset";
        public const int Columns = 4;
        public const int Rows = 4;
        public const int CellSize = 512;

        private void OnPreprocessTexture()
        {
            if ((assetPath == TintPath || assetPath == NormalPath) && assetImporter is TextureImporter importer)
            {
                Configure(importer, assetPath == NormalPath);
            }
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (Array.IndexOf(imported, KindsJsonPath) >= 0)
            {
                EditorApplication.delayCall += () => WriteKinds();
            }
        }

        /// <summary>The import settings of a sheet: a 4 x 4 2D array, linear, repeating, mipmapped.</summary>
        public static void Configure(TextureImporter importer, bool normal)
        {
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2DArray;
            importer.sRGBTexture = false;
            // The tint sheet's A is the alpha cutout of the `needles` slice (game-art-detail-nature D3); mips keep its
            // coverage at the nature material's 0.5 cutoff so distant branch cards do not thin out.
            importer.alphaSource = normal ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.mipMapsPreserveCoverage = !normal;
            importer.alphaTestReferenceValue = 0.5f;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.maxTextureSize = CellSize * Columns;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.flipbookColumns = Columns;
            settings.flipbookRows = Rows;
            importer.SetTextureSettings(settings);
        }

        /// <summary>Writes <c>DetailKinds.asset</c> from <c>DetailKinds.json</c>; returns the asset.</summary>
        public static DetailKinds WriteKinds()
        {
            var json = File.ReadAllText(KindsJsonPath);
            var table = JsonUtility.FromJson<KindsJson>(json);
            var entries = new DetailKinds.Entry[table.kinds.Length];
            for (var i = 0; i < entries.Length; i++)
            {
                var k = table.kinds[i];
                entries[i] = new DetailKinds.Entry
                {
                    Index = k.index,
                    Name = k.name,
                    TileU = k.tileU,
                    TileV = k.tileV,
                    Smoothness = k.smoothness,
                    Metallic = k.metallic,
                };
            }

            var asset = AssetDatabase.LoadAssetAtPath<DetailKinds>(KindsAssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DetailKinds>();
                asset.Entries = entries;
                AssetDatabase.CreateAsset(asset, KindsAssetPath);
            }
            else
            {
                asset.Entries = entries;
                EditorUtility.SetDirty(asset);
            }

            AssetDatabase.SaveAssets();
            return asset;
        }

        /// <summary>Re-imports both sheets with the array settings and regenerates the kind table.</summary>
        [MenuItem("Mogul/Import detail atlas")]
        public static void ImportAll()
        {
            foreach (var path in new[] { TintPath, NormalPath })
            {
                if (AssetImporter.GetAtPath(path) is TextureImporter importer)
                {
                    Configure(importer, path == NormalPath);
                    importer.SaveAndReimport();
                }
            }

            WriteKinds();
        }

        [Serializable]
        private sealed class KindsJson
        {
            public int slices;
            public int cellSize;
            public KindJson[] kinds = Array.Empty<KindJson>();
        }

        [Serializable]
        private sealed class KindJson
        {
            public int index;
            public string name;
            public float tileU;
            public float tileV;
            public float smoothness;
            public float metallic;
        }
    }
}
