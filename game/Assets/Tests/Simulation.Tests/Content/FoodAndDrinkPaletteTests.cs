using NUnit.Framework;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The palette swatches the food and drink models rely on (assets-restaurants-and-bars task 3.1): lit warm white,
    /// magenta and cyan, parasol red and deck timber, appended after the ski school swatches, and the first cell after
    /// them still unused.
    /// </summary>
    public sealed class FoodAndDrinkPaletteTests
    {
        private const string PalettePath = "Assets/Mogul/Content/Textures/MogulPalette.png";

        // Cells (row * 8 + col, row 0 at the bottom) of art/blender/mogul_blender.py SWATCHES.
        [TestCase(42, "d9a483", TestName = "FoodAndDrinkPalette_SkinUnchanged")]
        [TestCase(43, "fff1cc", TestName = "FoodAndDrinkPalette_LitWarm")]
        [TestCase(44, "ff3cc8", TestName = "FoodAndDrinkPalette_LitMagenta")]
        [TestCase(45, "3ce6ff", TestName = "FoodAndDrinkPalette_LitCyan")]
        [TestCase(46, "c4282e", TestName = "FoodAndDrinkPalette_ParasolRed")]
        [TestCase(47, "a37a52", TestName = "FoodAndDrinkPalette_DeckTimber")]
        [TestCase(48, "ff00ff", TestName = "Palette_FirstUnusedCellIsMagenta")]
        public void Palette_CellHasColour(int cell, string hex)
        {
            var bytes = System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.dataPath, "..", PalettePath));
            var texture = new Texture2D(2, 2);
            texture.LoadImage(bytes);
            try
            {
                Assert.AreEqual(256, texture.width);
                var c = (Color32)texture.GetPixel((cell % 8) * 32 + 16, (cell / 8) * 32 + 16);
                Assert.AreEqual(hex, $"{c.r:x2}{c.g:x2}{c.b:x2}", $"cell {cell}");
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
