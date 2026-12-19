using UnityEditor;
using UnityEngine;

namespace Mogul.Editor.Import
{
    /// <summary>
    /// Import settings of the interior sheet behind lit windows (game-art-detail-night-look design D2), written by
    /// art/blender/interior_atlas.py: 512 × 512, 4 × 2 cells, linear (the shader multiplies it with the window colour),
    /// clamped and mipmapped. The shader caps the mip level at 4 (8 × 16 texels a cell), so cells don't bleed.
    /// </summary>
    public sealed class InteriorAtlasImport : AssetPostprocessor
    {
        public const string AtlasPath = "Assets/Mogul/Content/Textures/InteriorAtlas.png";

        private void OnPreprocessTexture()
        {
            if (assetPath == AtlasPath && assetImporter is TextureImporter importer)
            {
                Configure(importer);
            }
        }

        public static void Configure(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = false;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 512;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.isReadable = false;
        }
    }
}
