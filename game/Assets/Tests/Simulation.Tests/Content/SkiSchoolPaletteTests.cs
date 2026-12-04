using NUnit.Framework;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The palette swatches the ski school models rely on (assets-ski-school task 3.4): instructor orange, netting
    /// orange and skin, appended after the service swatches, and the first cell after them still unused.
    /// </summary>
    public sealed class SkiSchoolPaletteTests
    {
        private const string PalettePath = "Assets/Mogul/Content/Textures/MogulPalette.png";

        // Cells (row * 8 + col, row 0 at the bottom) of art/blender/mogul_blender.py SWATCHES.
        [TestCase(38, "f26a12", TestName = "SkiSchoolPalette_RescueOrangeUnchanged")]
        [TestCase(40, "ff8a1c", TestName = "SkiSchoolPalette_InstructorOrange")]
        [TestCase(41, "ff5420", TestName = "SkiSchoolPalette_NettingOrange")]
        [TestCase(42, "d9a483", TestName = "SkiSchoolPalette_Skin")]
        [TestCase(43, "ff00ff", TestName = "Palette_FirstUnusedCellIsMagenta")]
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
