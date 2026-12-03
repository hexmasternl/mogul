using Mogul.Editor.Import;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>Blender export conventions: a 1 m test cube imports at 1 m with the shared palette applied.</summary>
    public sealed class ModelImportTests
    {
        private const string TestCube = ModelImport.ModelsFolder + "Test/PaletteCube.fbx";

        [Test]
        public void PaletteTexture_IsCrispAndUncompressed()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(ModelImport.PaletteTexturePath);
            Assert.IsNotNull(importer);
            Assert.AreEqual(FilterMode.Point, importer.filterMode);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelImport.PaletteTexturePath);
            Assert.AreEqual(256, texture.width);
            Assert.AreEqual(256, texture.height);
        }

        [Test]
        public void TestCube_ImportsAtOneMetre_WithThePalette()
        {
            AssetDatabase.ImportAsset(TestCube, ImportAssetOptions.ForceUpdate);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TestCube);
            Assert.IsNotNull(prefab, TestCube);

            var renderer = prefab.GetComponentInChildren<MeshRenderer>();
            var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            var size = Vector3.Scale(mesh.bounds.size, renderer.transform.lossyScale);
            Assert.AreEqual(1f, size.x, 0.001f, "width");
            Assert.AreEqual(1f, size.y, 0.001f, "height (Y up)");
            Assert.AreEqual(1f, size.z, 0.001f, "depth");

            // Stands on its pivot: the bottom face is at y = 0.
            var bottom = renderer.transform.TransformPoint(mesh.bounds.min).y - prefab.transform.position.y;
            Assert.AreEqual(0f, bottom, 0.001f);

            var palette = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.PaletteMaterialPath);
            Assert.AreSame(palette, renderer.sharedMaterial, "the palette material is shared, not a copy");
            Assert.AreSame(AssetDatabase.LoadAssetAtPath<Texture2D>(ModelImport.PaletteTexturePath), palette.GetTexture("_BaseMap"));
        }
    }
}
