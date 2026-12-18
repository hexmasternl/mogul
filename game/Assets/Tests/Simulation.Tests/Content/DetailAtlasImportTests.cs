using Mogul.Editor.Import;
using Mogul.Presentation.Detail;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>The detail atlas imports as two 16-slice texture arrays plus the kind table (game-art-detail-foundation 2.2).</summary>
    public sealed class DetailAtlasImportTests
    {
        [TestCase(DetailAtlasImport.TintPath, false)]
        [TestCase(DetailAtlasImport.NormalPath, true)]
        public void Sheet_IsA16SliceMipmappedArray(string path, bool normal)
        {
            var array = AssetDatabase.LoadAssetAtPath<Texture2DArray>(path);
            Assert.IsNotNull(array, $"{path} imports as a Texture2DArray");
            Assert.AreEqual(DetailKinds.SliceCount, array.depth, "slices");
            Assert.AreEqual(DetailAtlasImport.CellSize, array.width, "width");
            Assert.AreEqual(DetailAtlasImport.CellSize, array.height, "height");
            Assert.AreEqual(10, array.mipmapCount, "a full mip chain down to 1 x 1");
            Assert.AreEqual(TextureWrapMode.Repeat, array.wrapMode, "each slice wraps on its own");

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.IsFalse(importer.sRGBTexture, "linear");
            Assert.AreEqual(normal ? TextureImporterType.NormalMap : TextureImporterType.Default, importer.textureType);
        }

        [Test]
        public void KindTable_HoldsTheSixteenKindsWithWholeTileSizes()
        {
            var kinds = AssetDatabase.LoadAssetAtPath<DetailKinds>(DetailAtlasImport.KindsAssetPath);
            Assert.IsNotNull(kinds, DetailAtlasImport.KindsAssetPath);
            Assert.AreEqual(DetailKinds.SliceCount, kinds.Entries.Length);
            string[] names = { "plain", "planks_h", "planks_v", "louvre", "plaster", "shingle", "logends", "metal", "glass", "snow", "fabric" };
            for (var i = 0; i < names.Length; i++)
            {
                Assert.AreEqual(i, kinds.Entries[i].Index);
                Assert.AreEqual(names[i], kinds.Entries[i].Name);
            }

            // Whole pattern periods per slice: 12 boards of 16 cm, 10 boards of 20 cm, 8 shingle rows of 26 cm.
            Assert.AreEqual(1.92f, kinds.Get(1).TileV, 1e-4f);
            Assert.AreEqual(2.0f, kinds.Get(2).TileU, 1e-4f);
            Assert.AreEqual(2.08f, kinds.Get(5).TileV, 1e-4f);
            Assert.AreEqual("plain", kinds.Get(99).Name, "an unknown kind falls back to plain");
            var sizes = kinds.TileSizes();
            Assert.AreEqual(DetailKinds.SliceCount, sizes.Length);
            Assert.AreEqual(1f / 1.92f, sizes[1].w, 1e-4f);
        }
    }
}
