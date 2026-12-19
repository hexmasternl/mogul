using System.Collections.Generic;
using System.Linq;
using Mogul.Editor.Buildings;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Mogul.Tests.Content
{
    /// <summary>
    /// The palette swatches the ski school models rely on (assets-ski-school task 3.4): instructor orange, netting
    /// orange and skin, appended after the service swatches; and the faceless garden (game-art-detail-ski-school 6.1,
    /// design 7): no board or figure shows a small dark (eye, nose) or skin patch in its upper third.
    /// </summary>
    public sealed class SkiSchoolPaletteTests
    {
        private const string PalettePath = "Assets/Mogul/Content/Textures/MogulPalette.png";

        /// <summary>Face colours: the "rubber" and "tyre" blacks (eyes, nose, mouth) and the "skin" swatch.</summary>
        private static readonly string[] FaceColours = { "2a2a2a", "1a1a1a", "d9a483" };

        private static Texture2D LoadPalette()
        {
            var bytes = System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.dataPath, "..", PalettePath));
            var texture = new Texture2D(2, 2);
            texture.LoadImage(bytes);
            return texture;
        }

        private static string Hex(Color32 c) => $"{c.r:x2}{c.g:x2}{c.b:x2}";

        // Cells (row * 8 + col, row 0 at the bottom) of art/blender/mogul_blender.py SWATCHES.
        [TestCase(38, "f26a12", TestName = "SkiSchoolPalette_RescueOrangeUnchanged")]
        [TestCase(40, "ff8a1c", TestName = "SkiSchoolPalette_InstructorOrange")]
        [TestCase(41, "ff5420", TestName = "SkiSchoolPalette_NettingOrange")]
        [TestCase(42, "d9a483", TestName = "SkiSchoolPalette_Skin")]
        public void Palette_CellHasColour(int cell, string hex)
        {
            var texture = LoadPalette();
            try
            {
                Assert.AreEqual(256, texture.width);
                var c = (Color32)texture.GetPixel((cell % 8) * 32 + 16, (cell / 8) * 32 + 16);
                Assert.AreEqual(hex, Hex(c), $"cell {cell}");
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static IEnumerable<string> GardenPieces()
        {
            var garden = AssetDatabase.LoadAssetAtPath<GameObject>(SkiSchoolPrefabBuilder.PrefabPath(SkiSchoolPrefabBuilder.Garden));
            return garden == null
                ? new[] { "missing garden prefab" }
                : new[] { "Boards", "Figures" }.SelectMany(g => garden.transform.Find(g).GetComponentsInChildren<MeshFilter>(true))
                    .Where(f => f.name.EndsWith("_LOD0")).Select(f => f.name).OrderBy(n => n).ToArray();
        }

        /// <summary>
        /// No faces (ski-school-models "No faces in the ski garden"): no triangle in the upper third of a board or
        /// figure has a face colour (dark eyes and nose, skin). The snowman's buttons sit lower and its hat is graphite.
        /// </summary>
        [TestCaseSource(nameof(GardenPieces))]
        public void GardenBoardOrFigure_HasNoFace(string piece)
        {
            var garden = AssetDatabase.LoadAssetAtPath<GameObject>(SkiSchoolPrefabBuilder.PrefabPath(SkiSchoolPrefabBuilder.Garden));
            Assert.IsNotNull(garden, "garden prefab");
            var filter = garden.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == piece);
            var mesh = filter.sharedMesh;
            var texture = LoadPalette();
            try
            {
                var v = mesh.vertices;
                var uv = mesh.uv;
                var tris = mesh.triangles;
                var top = mesh.bounds.max.y;
                var third = mesh.bounds.min.y + (top - mesh.bounds.min.y) * 2f / 3f;
                var faces = new List<string>();
                for (var t = 0; t < tris.Length; t += 3)
                {
                    var centre = (v[tris[t]] + v[tris[t + 1]] + v[tris[t + 2]]) / 3f;
                    if (centre.y < third)
                    {
                        continue;
                    }

                    var c = (Color32)texture.GetPixelBilinear(uv[tris[t]].x, uv[tris[t]].y);
                    var hex = Hex(c);
                    if (FaceColours.Contains(hex))
                    {
                        faces.Add($"{hex} at {centre}");
                    }
                }

                Assert.IsEmpty(faces, $"{piece}: face-coloured parts in its upper third");
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
