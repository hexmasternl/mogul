using Mogul.Editor.Buildings;
using Mogul.Simulation.Snow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>The four apartment roof materials (apartment task 3.4) and the palette swatches they rely on.</summary>
    public sealed class ApartmentRoofMaterialTests
    {
        [TestCase(ApartmentSnowLevel.None, 0f)]
        [TestCase(ApartmentSnowLevel.Light, 0.35f)]
        [TestCase(ApartmentSnowLevel.Moderate, 1f)]
        [TestCase(ApartmentSnowLevel.Heavy, 1f)]
        public void RoofMaterial_IsFixedWithCoverage(ApartmentSnowLevel level, float coverage)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(ApartmentContent.RoofMaterialPath(level));
            Assert.IsNotNull(material, level.ToString());
            Assert.AreEqual("Mogul/SnowLit", material.shader.name);
            Assert.IsTrue(material.IsKeywordEnabled(ApartmentContent.FixedKeyword), "FIXED snow mode");
            Assert.AreEqual(coverage, material.GetFloat("_FixedCoverage"), 1e-5f);
            Assert.IsTrue(material.enableInstancing);
        }

        [Test]
        public void Palette_HasTheApartmentSwatches()
        {
            // Cells 18..21 of the 8 × 8 atlas (art/blender/mogul_blender.py): plaster, stone, glass, timber-light.
            var path = "Assets/Mogul/Content/Textures/MogulPalette.png";
            var bytes = System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.dataPath, "..", path));
            var texture = new Texture2D(2, 2);
            texture.LoadImage(bytes);
            Assert.AreEqual(256, texture.width);
            string[] expected = { "e6dcc8", "8f8780", "5d7a8f", "b07a4a" };
            for (var i = 0; i < expected.Length; i++)
            {
                var cell = 18 + i;
                var c = (Color32)texture.GetPixel((cell % 8) * 32 + 16, (cell / 8) * 32 + 16);
                Assert.AreEqual(expected[i], $"{c.r:x2}{c.g:x2}{c.b:x2}", $"cell {cell}");
            }

            Object.DestroyImmediate(texture);
        }
    }
}
