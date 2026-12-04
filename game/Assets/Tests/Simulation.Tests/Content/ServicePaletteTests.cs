using NUnit.Framework;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The palette swatches the service buildings and vehicles rely on (game-play-build-service-buildings task 3.1),
    /// and that the swatches before them kept their colours.
    /// </summary>
    public sealed class ServicePaletteTests
    {
        private const string PalettePath = "Assets/Mogul/Content/Textures/MogulPalette.png";

        // Cells (row * 8 + col, row 0 at the bottom) of art/blender/mogul_blender.py SWATCHES.
        [TestCase(26, "a7a39b", TestName = "Palette_Concrete")]
        [TestCase(27, "2a2a2a", TestName = "Palette_Rubber")]
        [TestCase(36, "c4cbd2", TestName = "Palette_Cladding")]
        [TestCase(37, "d22a1e", TestName = "Palette_SignalRed")]
        [TestCase(38, "f26a12", TestName = "Palette_RescueOrange")]
        [TestCase(39, "22303b", TestName = "Palette_CabGlass")]
        [TestCase(40, "ff00ff", TestName = "Palette_FirstUnusedCellIsMagenta")]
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
