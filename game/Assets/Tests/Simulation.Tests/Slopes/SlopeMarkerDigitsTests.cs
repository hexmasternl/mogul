using System.Linq;
using Mogul.Presentation.Slopes;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mogul.Tests.Slopes
{
    /// <summary>The marker digit atlas and the Mogul/SlopeMarker shader (game-play-slope-snow-markers task 3.1).</summary>
    public sealed class SlopeMarkerDigitsTests
    {
        [TestCase(1, new[] { 1 })]
        [TestCase(12, new[] { 1, 2 })]
        [TestCase(123, new[] { 1, 2, 3 })]
        [TestCase(7, new[] { 7 })]
        [TestCase(1045, new[] { 4, 5 }, Description = "larger numbers show their last three digits (045 → 45)")]
        public void NumbersMapToTheirDigitCells(int number, int[] cells)
        {
            Assert.That(SlopeMarkerDigits.CellsOf(number), Is.EqualTo(cells));
        }

        [TestCase(1)]
        [TestCase(12)]
        [TestCase(123)]
        public void TheFaceShowsEachDigitInItsSlot_LeftToRight(int number)
        {
            var cells = SlopeMarkerDigits.CellsOf(number);
            var count = cells.Length;
            var h = SlopeMarkerDigits.BoxHeight(count);
            var w = SlopeMarkerDigits.DigitWidth(h);
            for (var slot = 0; slot < count; slot++)
            {
                var u = 0.5f - w * count * 0.5f + w * (slot + 0.5f);
                Assert.That(SlopeMarkerDigits.CellAt(number, new float2(u, 0.5f)), Is.EqualTo(cells[slot]), $"slot {slot} of {number}");
            }

            Assert.That(SlopeMarkerDigits.CellAt(number, new float2(0.02f, 0.5f)), Is.EqualTo(-1), "the disc's edge shows no digit");
            Assert.That(SlopeMarkerDigits.CellAt(number, new float2(0.5f, 0.95f)), Is.EqualTo(-1), "above the digits");
        }

        [Test]
        public void TheDigitsFitInsideTheRoundMarker()
        {
            for (var count = 1; count <= SlopeMarkerDigits.MaxDigits; count++)
            {
                var h = SlopeMarkerDigits.BoxHeight(count);
                var half = new float2(SlopeMarkerDigits.DigitWidth(h) * count, h) * 0.5f;
                Assert.That(math.length(half), Is.LessThan(0.5f), $"{count} digits stay inside the disc");
            }
        }

        [Test]
        public void TheAtlasHasTenCells()
        {
            var atlas = SlopeMarkerDigits.Atlas;
            Assert.That(atlas.width, Is.EqualTo(SlopeMarkerDigits.CellWidth * SlopeMarkerDigits.Cells));
            Assert.That(atlas.height, Is.EqualTo(SlopeMarkerDigits.CellHeight));
        }

        [Test]
        public void MarkerShader_IsInstancedAndCompiles()
        {
            var material = Resources.Load<Material>(SlopeMarkerDigits.MaterialResource);
            Assert.IsNotNull(material, "MogulSlopeMarker is in Resources");
            Assert.AreEqual("Mogul/SlopeMarker", material.shader.name);
            Assert.IsTrue(material.enableInstancing, "drawn with RenderMeshInstanced");
            Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader));
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("no graphics device (-nographics): passes cannot be compiled here");
            }

            for (var pass = 0; pass < material.passCount; pass++)
            {
                ShaderUtil.CompilePass(material, pass, true);
            }

            var errors = ShaderUtil.GetShaderMessages(material.shader).Where(m => m.severity == ShaderCompilerMessageSeverity.Error).Select(m => m.message).ToArray();
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }
    }
}
