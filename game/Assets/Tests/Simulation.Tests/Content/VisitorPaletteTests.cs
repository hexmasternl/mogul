using System.Collections.Generic;
using System.Linq;
using Mogul.Simulation.Visitors.Appearance;
using NUnit.Framework;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The visitor swatches (assets-visitor-characters task 1.2): the colours added after the food and drink swatches,
    /// the first cell after them still unused, and every index <see cref="VisitorPalettes"/> lists a real swatch.
    /// </summary>
    public sealed class VisitorPaletteTests
    {
        private const string PalettePath = "Assets/Mogul/Content/Textures/MogulPalette.png";
        private const string Unused = "ff00ff";

        // Cells (row * 8 + col, row 0 at the bottom) of art/blender/mogul_blender.py SWATCHES.
        [TestCase(48, "1f2f55", TestName = "VisitorPalette_Navy")]
        [TestCase(49, "f2d81e", TestName = "VisitorPalette_Lemon")]
        [TestCase(50, "1fb5ad", TestName = "VisitorPalette_Turquoise")]
        [TestCase(51, "e8508a", TestName = "VisitorPalette_Pink")]
        [TestCase(52, "8cc63f", TestName = "VisitorPalette_Lime")]
        [TestCase(53, "5f6b2e", TestName = "VisitorPalette_Olive")]
        [TestCase(54, "cdb48a", TestName = "VisitorPalette_Sand")]
        [TestCase(55, "1e78c8", TestName = "VisitorPalette_RentalBlue")]
        [TestCase(56, "f1cfb6", TestName = "VisitorPalette_SkinPale")]
        [TestCase(57, "c08a64", TestName = "VisitorPalette_SkinTan")]
        [TestCase(58, "a2714c", TestName = "VisitorPalette_SkinOlive")]
        [TestCase(59, "7a4a2e", TestName = "VisitorPalette_SkinBrown")]
        [TestCase(60, "4f2f1d", TestName = "VisitorPalette_SkinDark")]
        [TestCase(61, "297f47", TestName = "Palette_CabinGreen")]
        [TestCase(62, "383b40", TestName = "Palette_Graphite")]
        [TestCase(63, "1f2f55", TestName = "Palette_LastCellIsTheSignCellPlate")]
        public void Palette_CellHasColour(int cell, string hex)
        {
            Assert.AreEqual(hex, ReadCells()[cell], $"cell {cell}");
        }

        [Test]
        public void VisitorPalettes_EveryListedIndexIsASwatch()
        {
            var cells = ReadCells();
            foreach (var (name, list) in Lists())
            {
                Assert.IsNotEmpty(list, name);
                foreach (var index in list)
                {
                    Assert.Less(index, VisitorPalettes.FirstUnusedSwatch, $"{name} {index}");
                    Assert.AreNotEqual(Unused, cells[index], $"{name} {index}");
                }
            }
        }

        [Test]
        public void VisitorPalettes_JacketsAreFromTheirPaletteAndNeverWhite()
        {
            var cells = ReadCells();
            foreach (ClothingPalette palette in System.Enum.GetValues(typeof(ClothingPalette)))
            {
                var jackets = VisitorPalettes.Jackets(palette);
                Assert.IsNotEmpty(jackets, palette.ToString());
                foreach (var index in jackets)
                {
                    CollectionAssert.Contains(VisitorPalettes.Clothing(palette).ToArray(), index, $"{palette} {index}");
                    Assert.AreNotEqual(VisitorPalettes.Snow, index, palette.ToString());
                    Assert.AreNotEqual("ffffff", cells[index], $"{palette} {index}");
                }

                // Trousers are picked from the palette excluding the jacket, so every palette needs a second colour.
                Assert.GreaterOrEqual(VisitorPalettes.Clothing(palette).Count, 2, palette.ToString());
            }
        }

        [Test]
        public void VisitorPalettes_SkinAndHairHaveSixDistinctTones()
        {
            Assert.AreEqual(6, VisitorPalettes.SkinTones.Distinct().Count());
            Assert.AreEqual(6, VisitorPalettes.HairColours.Distinct().Count());
        }

        private static IEnumerable<(string, IReadOnlyList<byte>)> Lists()
        {
            foreach (ClothingPalette palette in System.Enum.GetValues(typeof(ClothingPalette)))
            {
                yield return (palette.ToString(), VisitorPalettes.Clothing(palette));
                yield return (palette + " jackets", VisitorPalettes.Jackets(palette));
            }

            yield return ("Neutrals", VisitorPalettes.Neutrals);
            yield return ("Equipment", VisitorPalettes.Equipment);
            yield return ("Skin", VisitorPalettes.SkinTones);
            yield return ("Hair", VisitorPalettes.HairColours);
        }

        private static string[] ReadCells()
        {
            var bytes = System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.dataPath, "..", PalettePath));
            var texture = new Texture2D(2, 2);
            texture.LoadImage(bytes);
            try
            {
                Assert.AreEqual(256, texture.width);
                var cells = new string[VisitorPalettes.SwatchCount];
                for (var cell = 0; cell < cells.Length; cell++)
                {
                    var c = (Color32)texture.GetPixel((cell % 8) * 32 + 16, (cell / 8) * 32 + 16);
                    cells[cell] = $"{c.r:x2}{c.g:x2}{c.b:x2}";
                }

                return cells;
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
