using Mogul.Editor.Import;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The shared nature materials of game-art-detail-nature (tasks 2.2, 2.3, design D2): MogulNatureDetail with the
    /// alpha clip on both faces, MogulRockDetail opaque; both on Mogul/SnowLitDetail with the detail atlas, no standing
    /// snow and instancing, and the shader compiles with the clip keyword.
    /// </summary>
    public sealed class NatureMaterialTests
    {
        [OneTimeSetUp]
        public void Create() => ModelImport.EnsureNatureMaterials();

        [Test]
        public void Shader_CompilesWithTheClipKeyword_AndHasTheNatureProperties()
        {
            var shader = Shader.Find(ModelImport.NatureShaderName);
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader), "Mogul/SnowLitDetail compiles");
            foreach (var property in new[] { "_AlphaClip", "_Cutoff", "_Cull", "_ShrubSinkHeight", "_BaseColor", "_BaseSnow" })
            {
                Assert.That(shader.FindPropertyIndex(property), Is.GreaterThanOrEqualTo(0), property);
            }
        }

        [Test]
        public void NatureMaterial_ClipsAtHalf_OnBothFaces()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.NatureMaterialPath);
            Assert.IsNotNull(material);
            Assert.AreEqual(ModelImport.NatureShaderName, material.shader.name);
            Assert.IsTrue(material.IsKeywordEnabled(ModelImport.AlphaClipKeyword), "alpha clip on");
            Assert.AreEqual(0.5f, material.GetFloat("_Cutoff"), 1e-4f);
            Assert.AreEqual((float)CullMode.Off, material.GetFloat("_Cull"), "both faces");
            AssertShared(material);
        }

        [Test]
        public void RockMaterial_IsOpaque_WithoutTheClip()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ModelImport.RockDetailMaterialPath);
            Assert.IsNotNull(material);
            Assert.IsFalse(material.IsKeywordEnabled(ModelImport.AlphaClipKeyword), "buildings and rocks pay no clip");
            Assert.AreEqual((float)CullMode.Back, material.GetFloat("_Cull"));
            AssertShared(material);
        }

        [Test]
        public void DetailAtlas_CarriesTheNeedleCutout()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(DetailAtlasImport.TintPath);
            Assert.AreEqual(TextureImporterAlphaSource.FromInput, importer.alphaSource, "the tint sheet keeps its alpha");
            Assert.IsTrue(importer.mipMapsPreserveCoverage, "mips keep the cutout's coverage");
        }

        private static void AssertShared(Material material)
        {
            Assert.IsTrue(material.enableInstancing, "instanced");
            Assert.AreEqual(Color.white, material.GetColor("_BaseColor"), "white base colour: the highlight tints through it");
            Assert.AreEqual(0f, material.GetFloat("_BaseSnow"), "no standing snow beyond the modelled caps");
            Assert.IsNotNull(material.GetTexture("_DetailMap"), "detail atlas");
            Assert.IsNotNull(material.GetTexture("_DetailNormalMap"), "detail normal atlas");
        }
    }
}
